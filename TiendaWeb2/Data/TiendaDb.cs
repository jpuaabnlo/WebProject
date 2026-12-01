using Microsoft.EntityFrameworkCore;
using TiendaWeb2.Models;

namespace TiendaWeb2.Data;

public class TiendaDb(DbContextOptions<TiendaDb> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Empleado> Empleados => Set<Empleado>();
    public DbSet<Venta> Ventas => Set<Venta>();
    public DbSet<DetalleVenta> Detalles => Set<DetalleVenta>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Usuario>().HasIndex(x => x.Correo).IsUnique();
        model.Entity<Producto>().HasIndex(x => x.Codigo).IsUnique();
        model.Entity<Empleado>().HasIndex(x => x.UsuarioId).IsUnique();
        model.Entity<Empleado>().HasOne(x => x.Usuario).WithMany()
            .HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Venta>().HasOne(x => x.Cliente).WithMany().HasForeignKey(x => x.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<DetalleVenta>().HasOne<Venta>().WithMany(x => x.Detalles)
            .HasForeignKey(x => x.VentaId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<DetalleVenta>().HasOne<Producto>().WithMany()
            .HasForeignKey(x => x.ProductoId).OnDelete(DeleteBehavior.Restrict);
    }
}
