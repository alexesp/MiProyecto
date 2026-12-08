// Importa EF Core
using Microsoft.EntityFrameworkCore;
// Importa el constructor de metadatos
using Microsoft.EntityFrameworkCore.Metadata.Builders;
// Importa las entidades Gasto, Categoria y Usuario
using MiProyecto.Domain.Entities;

// Espacio de nombres de las configuraciones
namespace MiProyecto.Infrastructure.Persistence.Configurations;

// Define cómo se guarda Gasto en PostgreSQL
public class GastoConfiguration : IEntityTypeConfiguration<Gasto>
{
    // Método donde se definen las reglas de la tabla
    public void Configure(EntityTypeBuilder<Gasto> builder)
    {
        // Nombre de la tabla en minúsculas (convención habitual en PostgreSQL)
        builder.ToTable("gastos");
        // Clave primaria
        builder.HasKey(g => g.Id);
        // El id lo genera el código (Guid.NewGuid), no la base de datos
        builder.Property(g => g.Id).ValueGeneratedNever();
        // Importe con 18 dígitos en total y 2 decimales
        builder.Property(g => g.Importe).HasPrecision(18, 2);
        // Descripción obligatoria (puede ser texto vacío), máximo 200 caracteres
        builder.Property(g => g.Descripcion).IsRequired().HasMaxLength(200);
        // Índice por usuario y fecha: acelera el listado y los filtros por rango de fechas
        builder.HasIndex(g => new { g.UsuarioId, g.Fecha });
        // Clave foránea hacia el usuario; si se borra el usuario, se borran sus gastos
        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(g => g.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
        // Clave foránea hacia la categoría; si se borra la categoría, el gasto se conserva sin categoría
        builder.HasOne<Categoria>()
            .WithMany()
            .HasForeignKey(g => g.CategoriaId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
