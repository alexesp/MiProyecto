// Espacio de nombres de las entidades del dominio
namespace MiProyecto.Domain.Entities;

// Entidad que representa una categoría de gastos (por ejemplo: Comida, Transporte, Ocio)
public class Categoria
{
    // Identificador único; Guid evita ids predecibles (1, 2, 3...) en una API pública
    public Guid Id { get; set; } = Guid.NewGuid();

    // Nombre visible de la categoría
    public string Nombre { get; set; } = string.Empty;

    // Icono de la categoría: puede ser un emoji o el nombre de un icono (por ejemplo "tag")
    public string Icono { get; set; } = string.Empty;

    // Id del usuario dueño de la categoría (clave foránea hacia usuarios)
    public Guid UsuarioId { get; set; }

    // Fecha de creación en UTC
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
}
