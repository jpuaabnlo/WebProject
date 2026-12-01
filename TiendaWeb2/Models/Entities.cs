using System.ComponentModel.DataAnnotations;

namespace TiendaWeb2.Models;

public class Usuario
{
    public int Id { get; set; }
    [MaxLength(90)] public string Nombre { get; set; } = "";
    [MaxLength(160)] public string Correo { get; set; } = "";
    public string ClaveHash { get; set; } = "";
    public string ClaveSalt { get; set; } = "";
    [MaxLength(20)] public string Rol { get; set; } = "Cliente";
    public bool Activo { get; set; } = true;
    public int IntentosFallidos { get; set; }
    public DateTime? BloqueadoHastaUtc { get; set; }
    public DateTime CreadoUtc { get; set; } = DateTime.UtcNow;
}

public class Producto
{
    public int Id { get; set; }
    [MaxLength(30)] public string Codigo { get; set; } = "";
    [MaxLength(120)] public string Nombre { get; set; } = "";
    [MaxLength(500)] public string Descripcion { get; set; } = "";
    public int PrecioCentavos { get; set; }
    public int Existencia { get; set; }
    public bool Disponible { get; set; } = true;
}

public class Venta
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public Usuario Cliente { get; set; } = null!;
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;
    public int TotalCentavos { get; set; }
    public List<DetalleVenta> Detalles { get; set; } = new();
}

public class DetalleVenta
{
    public int Id { get; set; }
    public int VentaId { get; set; }
    public int ProductoId { get; set; }
    [MaxLength(120)] public string NombreProducto { get; set; } = "";
    public int Cantidad { get; set; }
    public int PrecioCentavos { get; set; }
    public int SubtotalCentavos { get; set; }
}

public class Empleado
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    public DateTime AltaUtc { get; set; } = DateTime.UtcNow;
}
