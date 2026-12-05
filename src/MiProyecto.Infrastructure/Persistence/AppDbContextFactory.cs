// Importa EF Core
using Microsoft.EntityFrameworkCore;
// Importa la fábrica de tiempo de diseño
using Microsoft.EntityFrameworkCore.Design;

// Espacio de nombres de la capa Infrastructure
namespace MiProyecto.Infrastructure.Persistence;

// Fábrica que usa SOLO "dotnet ef" para crear el DbContext al generar migraciones
// No afecta a la aplicación en ejecución
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    // Método que invoca dotnet ef; "args" son los argumentos de la herramienta
    public AppDbContext CreateDbContext(string[] args)
    {
        // Lee la cadena de conexión de una variable de entorno (si existe)
        // El doble guion bajo equivale a ":" en la configuración (ConnectionStrings:Postgres)
        var conexion = Environment.GetEnvironmentVariable("ConnectionStrings__Postgres")
            // Si no existe, usa la cadena local de desarrollo (debe coincidir con tu .env)
            ?? "Host=localhost;Port=5432;Database=miproyecto;Username=postgres;Password=CambiaEstaClave123";

        // Crea el constructor de opciones del DbContext
        var opciones = new DbContextOptionsBuilder<AppDbContext>()
            // Indica que se usa PostgreSQL con esa cadena de conexión
            .UseNpgsql(conexion)
            // Construye las opciones
            .Options;

        // Devuelve el DbContext listo para generar la migración
        return new AppDbContext(opciones);
    }
}
