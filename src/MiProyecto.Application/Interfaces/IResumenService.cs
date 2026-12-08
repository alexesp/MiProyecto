// Importa Resultado
using MiProyecto.Application.Common;
// Importa los DTOs
using MiProyecto.Application.DTOs;

// Espacio de nombres de los contratos de la capa Application
namespace MiProyecto.Application.Interfaces;

// Contrato del servicio de resúmenes; recibe siempre el id del usuario dueño de los datos
public interface IResumenService
{
    // Devuelve el resumen de un mes; si no se indican año y mes, usa el mes actual (UTC)
    Task<Resultado<ResumenMesResponse>> ObtenerMesAsync(
        Guid usuarioId, int? anio, int? mes, CancellationToken ct = default);
}
