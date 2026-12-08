// Importa la entidad Categoria
using MiProyecto.Domain.Entities;

// Espacio de nombres de los contratos de la capa Application
namespace MiProyecto.Application.Interfaces;

// Contrato del repositorio: la capa Application lo usa sin saber que detrás hay PostgreSQL
public interface ICategoriaRepository
{
    // Devuelve todas las categorías de un usuario, ordenadas por nombre
    Task<IReadOnlyList<Categoria>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default);

    // Cuenta cuántas categorías tiene un usuario (sirve para limitar el máximo)
    Task<int> ContarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default);

    // Indica si el usuario ya tiene una categoría con ese nombre (sin distinguir mayúsculas)
    Task<bool> ExisteNombreAsync(Guid usuarioId, string nombre, CancellationToken ct = default);

    // Guarda una categoría nueva
    Task AgregarAsync(Categoria categoria, CancellationToken ct = default);

    // Elimina la categoría solo si pertenece a ese usuario; devuelve true si se borró alguna fila
    Task<bool> EliminarAsync(Guid id, Guid usuarioId, CancellationToken ct = default);
}
