// Importa la entidad Usuario
using MiProyecto.Domain.Entities;

// Espacio de nombres de los contratos de la capa Application
namespace MiProyecto.Application.Interfaces;

// Contrato del repositorio: la capa Application lo usa sin saber que detrás hay PostgreSQL
public interface IUsuarioRepository
{
    // Busca un usuario por su id; devuelve null si no existe
    Task<Usuario?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default);

    // Busca un usuario por su email; devuelve null si no existe
    Task<Usuario?> ObtenerPorEmailAsync(string email, CancellationToken ct = default);

    // Indica si ya existe un usuario con ese email
    Task<bool> ExisteEmailAsync(string email, CancellationToken ct = default);

    // Guarda un usuario nuevo
    Task AgregarAsync(Usuario usuario, CancellationToken ct = default);

    // Guarda los cambios de un usuario existente
    Task ActualizarAsync(Usuario usuario, CancellationToken ct = default);
}