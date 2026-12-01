using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaWeb2.Data;
using TiendaWeb2.Models;

namespace TiendaWeb2.Controllers;

[ApiController]
[Authorize]
[Route("api/ventas")]
public class VentasController(TiendaDb db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Lista()
    {
        int miId = int.Parse(User.FindFirstValue("sub")!);
        bool gestion = User.IsInRole("Administrador") || User.IsInRole("Empleado");
        var consulta = db.Ventas.AsNoTracking();
        if (!gestion) consulta = consulta.Where(x => x.ClienteId == miId);
        var ventas = await consulta.Include(x => x.Detalles).OrderByDescending(x => x.Id).ToListAsync();
        return Ok(ventas.Select(x => new { x.Id, x.ClienteId, x.FechaUtc, x.TotalCentavos,
            Detalles = x.Detalles.Select(d => new { d.ProductoId, d.NombreProducto,
                d.Cantidad, d.PrecioCentavos, d.SubtotalCentavos }) }));
    }

    [HttpPost]
    public async Task<IActionResult> Crear(NuevaVentaDto datos)
    {
        if (datos.Items == null || datos.Items.Count == 0 || datos.Items.Count > 30)
            return BadRequest(new { mensaje = "Agrega entre 1 y 30 productos." });
        if (datos.Items.Any(x => x is null || x.ProductoId <= 0 || x.Cantidad < 1 || x.Cantidad > 30))
            return BadRequest(new { mensaje = "Cantidad o producto inválido." });
        if (datos.Items.Select(x => x.ProductoId).Distinct().Count() != datos.Items.Count)
            return BadRequest(new { mensaje = "No repitas un producto en la venta." });

        int miId = int.Parse(User.FindFirstValue("sub")!);
        bool gestion = User.IsInRole("Administrador") || User.IsInRole("Empleado");
        int clienteId = gestion ? datos.ClienteId ?? 0 : miId;
        if (!gestion && datos.ClienteId.HasValue && datos.ClienteId != miId)
            return StatusCode(403, new { mensaje = "Solo puedes comprar para tu propia cuenta." });
        if (clienteId <= 0 || !await db.Usuarios.AnyAsync(x => x.Id == clienteId && x.Rol == "Cliente" && x.Activo))
            return BadRequest(new { mensaje = "Selecciona un cliente válido." });

        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var ids = datos.Items.Select(x => x.ProductoId).ToArray();
            var productos = await db.Productos.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
            var venta = new Venta { ClienteId = clienteId };
            long total = 0;
            foreach (var item in datos.Items)
            {
                if (!productos.TryGetValue(item.ProductoId, out var producto) || !producto.Disponible)
                    return BadRequest(new { mensaje = "Un producto ya no está disponible." });
                if (producto.Existencia < item.Cantidad)
                    return Conflict(new { mensaje = "No hay existencia suficiente de " + producto.Nombre });
                long subtotal = (long)producto.PrecioCentavos * item.Cantidad;
                total += subtotal;
                if (total > int.MaxValue) return BadRequest(new { mensaje = "Venta demasiado grande." });
                producto.Existencia -= item.Cantidad;
                venta.Detalles.Add(new DetalleVenta { ProductoId = producto.Id,
                    NombreProducto = producto.Nombre, Cantidad = item.Cantidad,
                    PrecioCentavos = producto.PrecioCentavos, SubtotalCentavos = (int)subtotal });
            }
            venta.TotalCentavos = (int)total;
            db.Ventas.Add(venta);
            await db.SaveChangesAsync();
            await transaccion.CommitAsync();
            return Ok(new { venta.Id, venta.TotalCentavos, mensaje = "Venta registrada correctamente." });
        }
        catch (DbUpdateException)
        {
            return Conflict(new { mensaje = "La venta no pudo completarse. Intenta nuevamente." });
        }
    }
}
