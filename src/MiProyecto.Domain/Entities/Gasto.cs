// Espacio de nombres de las entidades del dominio
namespace MiProyecto.Domain.Entities;

// Entidad que representa un gasto registrado por un usuario
public class Gasto
{
    // Identificador único; Guid evita ids predecibles en una API pública
    public Guid Id { get; set; } = Guid.NewGuid();

    // Importe del gasto; decimal es el tipo correcto para dinero
    public decimal Importe { get; set; }

    // Fecha en la que se hizo el gasto (solo día, sin hora ni zona horaria)
    public DateOnly Fecha { get; set; }

    // Descripción libre del gasto (puede quedar vacía)
    public string Descripcion { get; set; } = string.Empty;

    // Categoría del gasto; es opcional: null significa "sin categoría"
    public Guid? CategoriaId { get; set; }

    // Id del usuario dueño del gasto (clave foránea hacia usuarios)
    public Guid UsuarioId { get; set; }

    // Fecha de creación del registro en UTC
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
}
