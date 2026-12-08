// Importa Resultado y TipoError
using MiProyecto.Application.Common;
// Importa los DTOs
using MiProyecto.Application.DTOs;
// Importa los contratos
using MiProyecto.Application.Interfaces;
// Importa la entidad Gasto
using MiProyecto.Domain.Entities;

// Espacio de nombres de los servicios de la capa Application
namespace MiProyecto.Application.Services;

// Lógica de negocio de los gastos; el constructor primario recibe el repositorio por inyección
public class GastoService(IGastoRepository gastos) : IGastoService
{
    // Importe máximo permitido (cabe en la columna decimal(18,2) con mucho margen)
    private const decimal ImporteMaximo = 999_999_999.99m;
    // Longitud máxima de la descripción (igual que en la base de datos)
    private const int DescripcionMaxima = 200;
    // Tamaño de página por defecto y máximo permitido
    private const int TamanoPorDefecto = 20;
    private const int TamanoMaximo = 100;
    // Fecha mínima aceptada para un gasto
    private static readonly DateOnly FechaMinima = new(2000, 1, 1);

    // CREAR
    public async Task<Resultado<GastoResponse>> CrearAsync(
        Guid usuarioId, CrearGastoRequest request, CancellationToken ct = default)
    {
        // Redondea el importe a 2 decimales (céntimos); 0.005 pasa a 0.01
        var importe = Math.Round(request.Importe, 2, MidpointRounding.AwayFromZero);
        // Limpia espacios de la descripción (si viene null, usa texto vacío)
        var descripcion = request.Descripcion?.Trim() ?? string.Empty;
        // Fecha de hoy en UTC, para calcular el límite superior
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);

        // El importe debe ser positivo y no pasar del máximo
        if (importe <= 0 || importe > ImporteMaximo)
            return Resultado<GastoResponse>.Falla(TipoError.Validacion,
                $"El importe debe ser mayor que 0 y no superar {ImporteMaximo:N2}.");

        // La fecha es obligatoria: si no llega, vale 0001-01-01 y queda fuera del rango
        // Se admite hasta un año en el futuro (gastos programados) y se evita el desfase de zona horaria
        if (request.Fecha < FechaMinima || request.Fecha > hoy.AddYears(1))
            return Resultado<GastoResponse>.Falla(TipoError.Validacion,
                "La fecha es obligatoria y debe estar entre el 01/01/2000 y un año desde hoy.");

        // La descripción no puede pasar del máximo
        if (descripcion.Length > DescripcionMaxima)
            return Resultado<GastoResponse>.Falla(TipoError.Validacion,
                $"La descripción admite hasta {DescripcionMaxima} caracteres.");

        // Si se indicó categoría, debe existir y ser del usuario; el mensaje es el mismo en ambos casos
        if (request.CategoriaId is { } categoriaId &&
            !await gastos.ExisteCategoriaDelUsuarioAsync(usuarioId, categoriaId, ct))
            return Resultado<GastoResponse>.Falla(TipoError.Validacion, "La categoría no existe.");

        // Crea la entidad; el UsuarioId viene del token, nunca del cuerpo de la petición
        var gasto = new Gasto
        {
            Importe = importe,
            Fecha = request.Fecha,
            Descripcion = descripcion,
            CategoriaId = request.CategoriaId,
            UsuarioId = usuarioId
        };

        // Guarda el gasto en la base de datos
        await gastos.AgregarAsync(gasto, ct);

        // Devuelve los datos públicos del gasto creado
        return Resultado<GastoResponse>.Ok(ConvertirARespuesta(gasto));
    }

    // LISTAR
    public async Task<Resultado<ListaGastosResponse>> ObtenerDelUsuarioAsync(
        Guid usuarioId, FiltroGastos filtro, int? pagina, int? tamano, CancellationToken ct = default)
    {
        // Un rango de fechas al revés no tiene sentido
        if (filtro.Desde is { } desde && filtro.Hasta is { } hasta && desde > hasta)
            return Resultado<ListaGastosResponse>.Falla(TipoError.Validacion,
                "La fecha 'desde' no puede ser posterior a 'hasta'.");

        // Ajusta la paginación a valores seguros: página mínima 1 y tamaño entre 1 y el máximo
        var paginaFinal = Math.Max(pagina ?? 1, 1);
        var tamanoFinal = Math.Clamp(tamano ?? TamanoPorDefecto, 1, TamanoMaximo);

        // Pide al repositorio solo los gastos de ese usuario, con filtro y paginación
        var (items, total, suma) = await gastos.ListarAsync(usuarioId, filtro, paginaFinal, tamanoFinal, ct);

        // Convierte cada entidad en su DTO público
        IReadOnlyList<GastoResponse> respuesta = items.Select(ConvertirARespuesta).ToList();

        // Devuelve la página con el total y la suma del filtro
        return Resultado<ListaGastosResponse>.Ok(
            new ListaGastosResponse(paginaFinal, tamanoFinal, total, suma, respuesta));
    }

    // ELIMINAR
    public async Task<Resultado<bool>> EliminarAsync(Guid usuarioId, Guid gastoId, CancellationToken ct = default)
    {
        // El borrado filtra por id Y por usuario: no se puede eliminar el gasto de otra persona
        var eliminado = await gastos.EliminarAsync(gastoId, usuarioId, ct);

        // Si no se borró nada, el gasto no existe o es de otro usuario; la respuesta es la misma
        if (!eliminado)
            return Resultado<bool>.Falla(TipoError.NoEncontrado, "Gasto no encontrado.");

        // Operación exitosa
        return Resultado<bool>.Ok(true);
    }

    // Convierte la entidad en el DTO que se devuelve al cliente
    private static GastoResponse ConvertirARespuesta(Gasto g) =>
        new(g.Id, g.Importe, g.Fecha, g.Descripcion, g.CategoriaId, g.CreadoEn);
}
