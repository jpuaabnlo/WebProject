using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TiendaWeb2.Data;
using TiendaWeb2.Models;
using TiendaWeb2.Services;

namespace TiendaWeb2.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(TiendaDb db, Tokens tokens) : ControllerBase
{
    [HttpPost("registro")]
    [EnableRateLimiting("acceso")]
    public async Task<IActionResult> Registro(RegistroDto datos)
    {
        string correo = datos.Correo.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(datos.Nombre) || await db.Usuarios.AnyAsync(u => u.Correo == correo))
            return BadRequest(new { mensaje = "Datos inválidos o correo ya registrado." });
        var (hash, salt) = Claves.Crear(datos.Clave);
        db.Usuarios.Add(new Usuario { Nombre = datos.Nombre.Trim(), Correo = correo,
            ClaveHash = hash, ClaveSalt = salt, Rol = "Cliente" });
        await db.SaveChangesAsync();
        return Ok(new { mensaje = "Cuenta creada. Ahora inicia sesión." });
    }

    [HttpPost("login")]
    [EnableRateLimiting("acceso")]
    public async Task<IActionResult> Login(LoginDto datos)
    {
        // Serializa los intentos para no perder fallos simultáneos.
        await using var transaccion = await db.Database.BeginTransactionAsync();
        string correo = datos.Correo.Trim().ToLowerInvariant();
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Correo == correo);
        if (usuario == null || !usuario.Activo)
            return Unauthorized(new { mensaje = "Credenciales incorrectas." });
        if (usuario.BloqueadoHastaUtc > DateTime.UtcNow)
            return StatusCode(429, new { mensaje = "Cuenta bloqueada temporalmente. Intenta en 15 minutos." });
        if (!Claves.Verificar(datos.Clave, usuario.ClaveHash, usuario.ClaveSalt))
        {
            usuario.IntentosFallidos++;
            if (usuario.IntentosFallidos >= 3)
            {
                usuario.BloqueadoHastaUtc = DateTime.UtcNow.AddMinutes(15);
                usuario.IntentosFallidos = 0;
            }
            await db.SaveChangesAsync();
            await transaccion.CommitAsync();
            if (usuario.BloqueadoHastaUtc > DateTime.UtcNow)
                return StatusCode(429, new { mensaje = "Tres intentos fallidos. Cuenta bloqueada 15 minutos." });
            return Unauthorized(new { mensaje = "Credenciales incorrectas." });
        }
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHastaUtc = null;
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();
        string token = tokens.Generar(usuario);
        // La cookie permite comprobar el acceso directo a páginas.
        Response.Cookies.Append("tienda_pagina", token, new CookieOptions {
            HttpOnly = true, Secure = Request.IsHttps, SameSite = SameSiteMode.Strict,
            Path = "/", MaxAge = TimeSpan.FromHours(2)
        });
        return Ok(new { token, usuario = Ver(usuario) });
    }

    [HttpPost("salir")]
    public IActionResult Salir()
    {
        Response.Cookies.Delete("tienda_pagina", new CookieOptions {
            Path = "/", HttpOnly = true, Secure = Request.IsHttps, SameSite = SameSiteMode.Strict
        });
        return Ok(new { mensaje = "Sesión cerrada en este navegador." });
    }

    [HttpGet("yo")]
    [Authorize]
    public async Task<IActionResult> Yo()
    {
        int id = int.Parse(User.FindFirstValue("sub")!);
        var usuario = await db.Usuarios.FindAsync(id);
        return Ok(Ver(usuario!));
    }

    [HttpGet("usuarios")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Usuarios() => Ok(await db.Usuarios.AsNoTracking()
        .OrderBy(u => u.Id).Select(u => new { u.Id, u.Nombre, u.Correo, u.Rol, u.Activo })
        .ToListAsync());

    [HttpPost("empleados")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Empleado(PersonalDto datos)
    {
        string correo = datos.Correo.Trim().ToLowerInvariant();
        if (await db.Usuarios.AnyAsync(u => u.Correo == correo))
            return Conflict(new { mensaje = "El correo ya está registrado." });
        var (hash, salt) = Claves.Crear(datos.Clave);
        var usuario = new Usuario { Nombre = datos.Nombre.Trim(), Correo = correo,
            ClaveHash = hash, ClaveSalt = salt, Rol = datos.Rol };
        db.Usuarios.Add(usuario);
        db.Empleados.Add(new Empleado { Usuario = usuario });
        await db.SaveChangesAsync();
        return Ok(Ver(usuario));
    }

    [HttpPut("usuarios/{id:int}/estado")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Estado(int id, EstadoDto datos)
    {
        int yo = int.Parse(User.FindFirstValue("sub")!);
        if (id == yo) return BadRequest(new { mensaje = "No puedes desactivar tu propia cuenta." });
        var usuario = await db.Usuarios.FindAsync(id);
        if (usuario == null) return NotFound(new { mensaje = "Usuario no encontrado." });
        usuario.Activo = datos.Activo;
        await db.SaveChangesAsync();
        return Ok(new { mensaje = "Estado actualizado." });
    }

    private static object Ver(Usuario u) => new { u.Id, u.Nombre, u.Correo, u.Rol, u.Activo };
}
