// Importa EF Core, necesario para DbContext y DbSet
using Microsoft.EntityFrameworkCore;
// Importa las entidades de la capa Domain
using MiProyecto.Domain.Entities;

// Espacio de nombres de la capa Infrastructure
namespace MiProyecto.Infrastructure.Persistence;

// El DbContext es el puente entre tus clases C# y las tablas de PostgreSQL
// El constructor primario recibe las opciones (cadena de conexión, proveedor) por inyección
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Tabla "productos": cada DbSet equivale a una tabla
    public DbSet<Producto> Productos => Set<Producto>();

    // Tabla "usuarios"
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    // Tabla "categorias"
    public DbSet<Categoria> Categorias => Set<Categoria>();

    // Tabla "gastos"
    public DbSet<Gasto> Gastos => Set<Gasto>();

    // Se ejecuta al construir el modelo; aquí se aplican las configuraciones de tablas
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Busca y aplica todas las clases IEntityTypeConfiguration de este proyecto
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
