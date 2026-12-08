// Importa el contenedor de inyección de dependencias
using Microsoft.Extensions.DependencyInjection;
// Importa los contratos
using MiProyecto.Application.Interfaces;
// Importa las implementaciones de servicios
using MiProyecto.Application.Services;

// Espacio de nombres de la capa Application
namespace MiProyecto.Application;

// Clase estática para agrupar métodos de extensión
public static class DependencyInjection
{
    // Permite escribir builder.Services.AddApplication() en Program.cs
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Registra el servicio de autenticación: una instancia por petición HTTP
        services.AddScoped<IAuthService, AuthService>();
        // Registra el servicio de categorías: una instancia por petición HTTP
        services.AddScoped<ICategoriaService, CategoriaService>();
        // Registra el servicio de gastos: una instancia por petición HTTP
        services.AddScoped<IGastoService, GastoService>();
        // Registra el servicio de resumen: una instancia por petición HTTP
        services.AddScoped<IResumenService, ResumenService>();
        // Devuelve services para encadenar llamadas
        return services;
    }
}
