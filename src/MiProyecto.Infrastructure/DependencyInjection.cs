// Importa EF Core
using Microsoft.EntityFrameworkCore;
// Importa la configuración
using Microsoft.Extensions.Configuration;
// Importa el contenedor de inyección de dependencias
using Microsoft.Extensions.DependencyInjection;
// Importa los contratos
using MiProyecto.Application.Interfaces;
// Importa el DbContext
using MiProyecto.Infrastructure.Persistence;
// Importa los repositorios
using MiProyecto.Infrastructure.Repositories;
// Importa las clases de seguridad
using MiProyecto.Infrastructure.Security;

// Espacio de nombres de la capa Infrastructure
namespace MiProyecto.Infrastructure;

// Clase estática para agrupar métodos de extensión
public static class DependencyInjection
{
    // Permite escribir builder.Services.AddInfrastructure(...) en Program.cs
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        // Lee la cadena de conexión "Postgres" desde appsettings
        var connectionString = configuration.GetConnectionString("Postgres");

        // Registra la fábrica de DbContext con PostgreSQL (recomendado en Blazor Server)
        services.AddDbContextFactory<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        // Enlaza la sección "Jwt" de la configuración con la clase JwtOptions
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.Seccion));

        // Hasher sin estado: una sola instancia para toda la aplicación
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        // Generador de tokens sin estado: una sola instancia
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        // Repositorio de usuarios: una instancia por petición HTTP
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        // Repositorio de categorías: una instancia por petición HTTP
        services.AddScoped<ICategoriaRepository, CategoriaRepository>();
        // Repositorio de gastos: una instancia por petición HTTP
        services.AddScoped<IGastoRepository, GastoRepository>();
        // Repositorio de resúmenes: una instancia por petición HTTP
        services.AddScoped<IResumenRepository, ResumenRepository>();

        // Devuelve services para encadenar llamadas
        return services;
    }
}
