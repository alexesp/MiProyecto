// Importa EF Core
using Microsoft.EntityFrameworkCore;
// Importa los contratos
using MiProyecto.Application.Interfaces;
// Importa la entidad Usuario
using MiProyecto.Domain.Entities;
// Importa el DbContext
using MiProyecto.Infrastructure.Persistence;

// Espacio de nombres de los repositorios
namespace MiProyecto.Infrastructure.Repositories;

// Implementación del repositorio con EF Core
// Usa una fábrica de DbContext: crea uno nuevo por operación, lo recomendado en Blazor Server
public class UsuarioRepository(IDbContextFactory<AppDbContext> fabrica) : IUsuarioRepository
{
    // Busca por id
    public async Task<Usuario?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default)
    {
        // Crea un DbContext y lo libera al terminar el método ("await using")
        await using var db = await fabrica.CreateDbContextAsync(ct);
        // AsNoTracking: solo lectura, más rápido; devuelve null si no hay coincidencia
        return await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    // Busca por email (ya normalizado en minúsculas)
    public async Task<Usuario?> ObtenerPorEmailAsync(string email, CancellationToken ct = default)
    {
        // Crea un DbContext para esta operación
        await using var db = await fabrica.CreateDbContextAsync(ct);
        // Busca el primer usuario con ese email
        return await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, ct);
    }

    // Comprueba si el email ya existe
    public async Task<bool> ExisteEmailAsync(string email, CancellationToken ct = default)
    {
        // Crea un DbContext para esta operación
        await using var db = await fabrica.CreateDbContextAsync(ct);
        // AnyAsync genera un SELECT EXISTS, sin traer datos
        return await db.Usuarios.AnyAsync(u => u.Email == email, ct);
    }

    // Inserta un usuario nuevo
    public async Task AgregarAsync(Usuario usuario, CancellationToken ct = default)
    {
        // Crea un DbContext para esta operación
        await using var db = await fabrica.CreateDbContextAsync(ct);
        // Marca el usuario para insertarlo
        db.Usuarios.Add(usuario);
        // Ejecuta el INSERT en PostgreSQL
        await db.SaveChangesAsync(ct);
    }

    // Actualiza un usuario existente
    public async Task ActualizarAsync(Usuario usuario, CancellationToken ct = default)
    {
        // Crea un DbContext para esta operación
        await using var db = await fabrica.CreateDbContextAsync(ct);
        // Marca el usuario como modificado
        db.Usuarios.Update(usuario);
        // Ejecuta el UPDATE en PostgreSQL
        await db.SaveChangesAsync(ct);
    }
}