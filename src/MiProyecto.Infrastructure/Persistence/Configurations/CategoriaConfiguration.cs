// Importa EF Core
using Microsoft.EntityFrameworkCore;
// Importa el constructor de metadatos
using Microsoft.EntityFrameworkCore.Metadata.Builders;
// Importa las entidades Categoria y Usuario
using MiProyecto.Domain.Entities;

// Espacio de nombres de las configuraciones
namespace MiProyecto.Infrastructure.Persistence.Configurations;

// Define cómo se guarda Categoria en PostgreSQL
public class CategoriaConfiguration : IEntityTypeConfiguration<Categoria>
{
    // Método donde se definen las reglas de la tabla
    public void Configure(EntityTypeBuilder<Categoria> builder)
    {
        // Nombre de la tabla en minúsculas (convención habitual en PostgreSQL)
        builder.ToTable("categorias");
        // Clave primaria
        builder.HasKey(c => c.Id);
        // El id lo genera el código (Guid.NewGuid), no la base de datos
        builder.Property(c => c.Id).ValueGeneratedNever();
        // Nombre obligatorio, máximo 50 caracteres
        builder.Property(c => c.Nombre).IsRequired().HasMaxLength(50);
        // Icono obligatorio, máximo 50 caracteres
        builder.Property(c => c.Icono).IsRequired().HasMaxLength(50);
        // Índice único: un usuario no puede repetir el nombre, aunque falle la validación del código
        builder.HasIndex(c => new { c.UsuarioId, c.Nombre }).IsUnique();
        // Clave foránea: cada categoría pertenece a un usuario
        // Cascade: si se borra el usuario, se borran también sus categorías
        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(c => c.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
