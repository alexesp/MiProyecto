// Espacio de nombres de las entidades del dominio
namespace MiProyecto.Domain.Entities;

// Entidad que representa un producto
public class Producto
{
    // Clave primaria; EF Core detecta "Id" automáticamente
    public int Id { get; set; }

    // Nombre del producto; "= string.Empty" evita valores nulos
    public string Nombre { get; set; } = string.Empty;

    // Precio; "decimal" es el tipo correcto para dinero
    public decimal Precio { get; set; }

    // Fecha de creación en UTC (PostgreSQL exige UTC en columnas timestamptz)
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
}
