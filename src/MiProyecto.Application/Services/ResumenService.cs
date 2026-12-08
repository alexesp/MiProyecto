// Importa Resultado y TipoError
using MiProyecto.Application.Common;
// Importa los DTOs
using MiProyecto.Application.DTOs;
// Importa los contratos
using MiProyecto.Application.Interfaces;

// Espacio de nombres de los servicios de la capa Application
namespace MiProyecto.Application.Services;

// Lógica del resumen mensual; el constructor primario recibe el repositorio por inyección
public class ResumenService(IResumenRepository resumenes) : IResumenService
{
    // Rango de años aceptado (el mismo criterio que la fecha mínima de los gastos)
    private const int AnioMinimo = 2000;
    private const int AnioMaximo = 2100;

    // Calcula el resumen de un mes
    public async Task<Resultado<ResumenMesResponse>> ObtenerMesAsync(
        Guid usuarioId, int? anio, int? mes, CancellationToken ct = default)
    {
        // Fecha y hora actuales en UTC, usadas solo cuando el cliente no indica año o mes
        var ahora = DateTime.UtcNow;
        // Usa el año recibido o, si no llegó, el actual
        var anioFinal = anio ?? ahora.Year;
        // Usa el mes recibido o, si no llegó, el actual
        var mesFinal = mes ?? ahora.Month;

        // Valida el rango del año y que el mes esté entre 1 y 12
        if (anioFinal is < AnioMinimo or > AnioMaximo || mesFinal is < 1 or > 12)
            return Resultado<ResumenMesResponse>.Falla(TipoError.Validacion,
                $"El año debe estar entre {AnioMinimo} y {AnioMaximo}, y el mes entre 1 y 12.");

        // Primer día del mes consultado
        var inicio = new DateOnly(anioFinal, mesFinal, 1);
        // Último día del mes consultado: primer día del mes siguiente menos un día
        var fin = inicio.AddMonths(1).AddDays(-1);
        // Primer día del mes anterior
        var inicioAnterior = inicio.AddMonths(-1);
        // Último día del mes anterior: el día previo al inicio del mes consultado
        var finAnterior = inicio.AddDays(-1);

        // Pide al repositorio el total por categoría del mes (solo del usuario indicado)
        var porCategoria = await resumenes.TotalesPorCategoriaAsync(usuarioId, inicio, fin, ct);
        // Pide el total del mes anterior para poder compararlo
        var totalAnterior = await resumenes.SumaAsync(usuarioId, inicioAnterior, finAnterior, ct);

        // El total del mes es la suma de los totales de todas las categorías
        var total = porCategoria.Sum(t => t.Total);
        // La cantidad de gastos es la suma de las cantidades de todas las categorías
        var cantidad = porCategoria.Sum(t => t.Cantidad);

        // Devuelve el resumen completo
        return Resultado<ResumenMesResponse>.Ok(
            new ResumenMesResponse(anioFinal, mesFinal, total, cantidad, totalAnterior, porCategoria));
    }
}
