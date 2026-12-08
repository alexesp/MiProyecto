// Importa Resultado
using MiProyecto.Application.Common;
// Importa los DTOs
using MiProyecto.Application.DTOs;

// Espacio de nombres de los contratos de la capa Application
namespace MiProyecto.Application.Interfaces;

// Contrato del servicio de categorías; todas las operaciones reciben el id del usuario dueño
public interface ICategoriaService
{
    // Crea una categoría nueva para el usuario
    Task<Resultado<CategoriaResponse>> CrearAsync(Guid usuarioId, CrearCategoriaRequest request, CancellationToken ct = default);

    // Devuelve todas las categorías del usuario
    Task<Resultado<IReadOnlyList<CategoriaResponse>>> ObtenerDelUsuarioAsync(Guid usuarioId, CancellationToken ct = default);

    // Elimina una categoría del usuario
    Task<Resultado<bool>> EliminarAsync(Guid usuarioId, Guid categoriaId, CancellationToken ct = default);
}
