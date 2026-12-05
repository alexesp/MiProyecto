// Espacio de nombres de las entidades del dominio
namespace MiProyecto.Domain.Entities;

// Entidad que representa a un usuario del sistema
public class Usuario
{
    // Identificador único; Guid evita ids predecibles (1, 2, 3...) en una API pública
    public Guid Id { get; set; } = Guid.NewGuid();

    // Nombre visible del usuario
    public string Nombre { get; set; } = string.Empty;

    // Email, usado como nombre de acceso; siempre se guarda en minúsculas
    public string Email { get; set; } = string.Empty;

    // Hash BCrypt de la contraseña; NUNCA se guarda la contraseña en texto plano
    public string PasswordHash { get; set; } = string.Empty;

    // Fecha de creación en UTC
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
}