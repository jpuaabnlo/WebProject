using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaWeb2.Data;
using TiendaWeb2.Models;

namespace TiendaWeb2.Controllers;

[ApiController]
[Route("api/clientes")]
[Authorize(Roles = "Administrador,Empleado")]
public class ClientesController(TiendaDb db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Lista() => Ok(await db.Usuarios.AsNoTracking()
        .Where(x => x.Rol == "Cliente")
        .OrderBy(x => x.Id)
        .Select(x => new { x.Id, x.Nombre, x.Correo, x.Activo, x.CreadoUtc })
        .ToListAsync());

    [HttpPut("{id:int}/estado")]
    public async Task<IActionResult> Estado(int id, EstadoDto datos)
    {
        var cliente = await db.Usuarios.FirstOrDefaultAsync(x => x.Id == id && x.Rol == "Cliente");
        if (cliente == null) return NotFound(new { mensaje = "Cliente no encontrado." });
        cliente.Activo = datos.Activo;
        await db.SaveChangesAsync();
        return Ok(new { mensaje = "Estado del cliente actualizado." });
    }
}
