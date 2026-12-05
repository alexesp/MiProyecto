// Espacio de nombres de seguridad
namespace MiProyecto.Infrastructure.Security;

// Opciones de JWT, leídas de la sección "Jwt" de la configuración
public class JwtOptions
{
    // Nombre de la sección en appsettings
    public const string Seccion = "Jwt";

    // Clave secreta para firmar tokens (mínimo 32 caracteres); va en user-secrets, no en Git
    public string Key { get; set; } = string.Empty;

    // Quién emite el token (el nombre de tu API)
    public string Issuer { get; set; } = string.Empty;

    // Para quién es el token (los clientes de tu API)
    public string Audience { get; set; } = string.Empty;

    // Minutos de vida del token
    public int ExpiraMinutos { get; set; } = 60;
}