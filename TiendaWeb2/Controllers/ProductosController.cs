using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using TiendaWeb2.Data;
using TiendaWeb2.Models;

namespace TiendaWeb2.Controllers;

[ApiController]
[Route("api/productos")]
public class ProductosController(TiendaDb db) : ControllerBase
{
    // El catálogo público no publica los productos descontinuados.
    [HttpGet]
    public async Task<IActionResult> Catalogo([FromQuery] string? buscar, [FromQuery] int pagina = 1, [FromQuery] int tamano = 12)
    {
        if (pagina < 1 || tamano < 1 || tamano > 30 || (long)(pagina - 1) * tamano > int.MaxValue)
            return BadRequest(new { mensaje = "Paginación inválida." });
        var consulta = db.Productos.AsNoTracking().Where(p => p.Disponible);
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            string texto = buscar.Trim();
            if (texto.Length > 80) return BadRequest(new { mensaje = "Búsqueda demasiado larga." });
            consulta = consulta.Where(p => p.Nombre.Contains(texto) || p.Codigo.Contains(texto));
        }
        int total = await consulta.CountAsync();
        var datos = await consulta.OrderBy(p => p.Id).Skip((pagina - 1) * tamano).Take(tamano)
            .Select(p => new { p.Id, p.Codigo, p.Nombre, p.Descripcion, p.PrecioCentavos, p.Existencia })
            .ToListAsync();
        return Ok(new { pagina, tamano, total, hayMas = (long)pagina * tamano < total, productos = datos });
    }

    [HttpGet("gestion")]
    [Authorize(Roles = "Administrador,Empleado")]
    public async Task<IActionResult> Gestion() => Ok(await db.Productos.AsNoTracking().OrderBy(p => p.Id).ToListAsync());

    [HttpPost]
    [Authorize(Roles = "Administrador,Empleado")]
    public async Task<IActionResult> Crear(ProductoDto datos)
    {
        string codigo = datos.Codigo.Trim().ToUpperInvariant();
        if (await db.Productos.AnyAsync(p => p.Codigo == codigo))
            return Conflict(new { mensaje = "El código ya existe." });
        var producto = new Producto { Codigo = codigo, Nombre = datos.Nombre.Trim(),
            Descripcion = datos.Descripcion?.Trim() ?? "", PrecioCentavos = datos.PrecioCentavos,
            Existencia = datos.Existencia, Disponible = datos.Disponible };
        db.Productos.Add(producto);
        await db.SaveChangesAsync();
        return Ok(producto);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Administrador,Empleado")]
    public async Task<IActionResult> Editar(int id, ProductoDto datos)
    {
        var producto = await db.Productos.FindAsync(id);
        if (producto == null) return NotFound(new { mensaje = "Producto no encontrado." });
        string codigo = datos.Codigo.Trim().ToUpperInvariant();
        if (await db.Productos.AnyAsync(p => p.Codigo == codigo && p.Id != id))
            return Conflict(new { mensaje = "El código ya existe." });
        producto.Codigo = codigo;
        producto.Nombre = datos.Nombre.Trim();
        producto.Descripcion = datos.Descripcion?.Trim() ?? "";
        producto.PrecioCentavos = datos.PrecioCentavos;
        producto.Existencia = datos.Existencia;
        producto.Disponible = datos.Disponible;
        await db.SaveChangesAsync();
        return Ok(producto);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var producto = await db.Productos.FindAsync(id);
        if (producto == null) return NotFound(new { mensaje = "Producto no encontrado." });
        if (await db.Detalles.AnyAsync(x => x.ProductoId == id))
            return Conflict(new { mensaje = "Producto vendido: desactívalo en lugar de eliminarlo." });
        db.Productos.Remove(producto);
        await db.SaveChangesAsync();
        return Ok(new { mensaje = "Producto eliminado." });
    }

    // Para comunicar otra API con x-api-key, no para exponer la clave en JavaScript.
    [HttpGet("integracion")]
    public async Task<IActionResult> Integracion()
    {
        string? real = Environment.GetEnvironmentVariable("INTEGRATION_API_KEY");
        string recibida = Request.Headers["x-api-key"].ToString();
        if (string.IsNullOrWhiteSpace(real) || string.IsNullOrWhiteSpace(recibida))
            return Unauthorized(new { mensaje = "Se necesita una API Key válida." });
        byte[] a = SHA256.HashData(Encoding.UTF8.GetBytes(real));
        byte[] b = SHA256.HashData(Encoding.UTF8.GetBytes(recibida));
        if (!CryptographicOperations.FixedTimeEquals(a, b))
            return Unauthorized(new { mensaje = "API Key incorrecta." });
        return Ok(await db.Productos.AsNoTracking().Where(p => p.Disponible)
            .Select(p => new { p.Codigo, p.Nombre, p.Existencia }).ToListAsync());
    }
}
