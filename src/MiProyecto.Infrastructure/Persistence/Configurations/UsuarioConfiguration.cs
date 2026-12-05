// Importa EF Core
using Microsoft.EntityFrameworkCore;
// Importa el constructor de metadatos
using Microsoft.EntityFrameworkCore.Metadata.Builders;
// Importa la entidad Usuario
using MiProyecto.Domain.Entities;

// Espacio de nombres de las configuraciones
namespace MiProyecto.Infrastructure.Persistence.Configurations;

// Define cómo se guarda Usuario en PostgreSQL
public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    // Método donde se definen las reglas de la tabla
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        // Nombre de la tabla
        builder.ToTable("usuarios");
        // Clave primaria
        builder.HasKey(u => u.Id);
        // El id lo genera el código (Guid.NewGuid), no la base de datos
        builder.Property(u => u.Id).ValueGeneratedNever();
        // Nombre obligatorio, máximo 100 caracteres
        builder.Property(u => u.Nombre).IsRequired().HasMaxLength(100);
        // Email obligatorio, máximo 254 caracteres (límite estándar)
        builder.Property(u => u.Email).IsRequired().HasMaxLength(254);
        // Índice único: la base de datos impide emails duplicados aunque falle la validación del código
        builder.HasIndex(u => u.Email).IsUnique();
        // Hash obligatorio (un hash BCrypt mide 60 caracteres)
        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(100);
    }
}