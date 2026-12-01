using System.ComponentModel.DataAnnotations;
using TiendaWeb2.Services;

namespace TiendaWeb2.Models;

public record RegistroDto(
    [Required, TextoPlano(2), StringLength(90, MinimumLength = 2)] string Nombre,
    [Required, EmailAddress, StringLength(160)] string Correo,
    [Required, StringLength(72, MinimumLength = 8)] string Clave);

public record PersonalDto(
    [Required, TextoPlano(2), StringLength(90)] string Nombre,
    [Required, EmailAddress, StringLength(160)] string Correo,
    [Required, StringLength(72, MinimumLength = 8)] string Clave,
    [Required, RegularExpression("^(Empleado|Administrador)$")] string Rol = "Empleado");

public record LoginDto([Required, StringLength(160)] string Correo,
    [Required, StringLength(72)] string Clave);

public record ProductoDto(
    [Required, RegularExpression("^[a-zA-Z0-9_-]{2,30}$")] string Codigo,
    [Required, TextoPlano(2), StringLength(120, MinimumLength = 2)] string Nombre,
    [TextoPlano, StringLength(500)] string? Descripcion,
    [Range(1, 100000000)] int PrecioCentavos,
    [Range(0, 1000000)] int Existencia,
    bool Disponible);

public record EstadoDto(bool Activo);
public record ItemVentaDto(int ProductoId, int Cantidad);
public record NuevaVentaDto(int? ClienteId, List<ItemVentaDto>? Items);
