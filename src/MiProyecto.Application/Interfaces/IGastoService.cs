// Importa Resultado
using MiProyecto.Application.Common;
// Importa los DTOs
using MiProyecto.Application.DTOs;

// Espacio de nombres de los contratos de la capa Application
namespace MiProyecto.Application.Interfaces;

// Contrato del servicio de gastos; todas las operaciones reciben el id del usuario dueño
public interface IGastoService
{
    // Crea un gasto nuevo para el usuario
    Task<Resultado<GastoResponse>> CrearAsync(Guid usuarioId, CrearGastoRequest request, CancellationToken ct = default);

    // Devuelve una página de gastos del usuario, aplicando los filtros recibidos
    Task<Resultado<ListaGastosResponse>> ObtenerDelUsuarioAsync(
        Guid usuarioId, FiltroGastos filtro, int? pagina, int? tamano, CancellationToken ct = default);

    // Elimina un gasto del usuario
    Task<Resultado<bool>> EliminarAsync(Guid usuarioId, Guid gastoId, CancellationToken ct = default);
}
