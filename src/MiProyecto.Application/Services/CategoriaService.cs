// Importa Resultado y TipoError
using MiProyecto.Application.Common;
// Importa los DTOs
using MiProyecto.Application.DTOs;
// Importa los contratos
using MiProyecto.Application.Interfaces;
// Importa la entidad Categoria
using MiProyecto.Domain.Entities;

// Espacio de nombres de los servicios de la capa Application
namespace MiProyecto.Application.Services;

// Lógica de negocio de las categorías; el constructor primario recibe el repositorio por inyección
public class CategoriaService(ICategoriaRepository categorias) : ICategoriaService
{
    // Longitud máxima del nombre (igual que en la base de datos)
    private const int NombreMaximo = 50;
    // Longitud máxima del icono (igual que en la base de datos)
    private const int IconoMaximo = 50;
    // Máximo de categorías por usuario, para evitar abusos
    private const int CategoriasMaximas = 100;
    // Icono que se usa cuando el cliente no envía ninguno
    private const string IconoPorDefecto = "tag";

    // CREAR
    public async Task<Resultado<CategoriaResponse>> CrearAsync(
        Guid usuarioId, CrearCategoriaRequest request, CancellationToken ct = default)
    {
        // Limpia espacios del nombre (si viene null, usa texto vacío)
        var nombre = request.Nombre?.Trim() ?? string.Empty;
        // Si no hay icono, usa el de por defecto; si lo hay, le quita los espacios
        var icono = string.IsNullOrWhiteSpace(request.Icono) ? IconoPorDefecto : request.Icono.Trim();

        // El nombre es obligatorio y no puede pasar del máximo
        if (nombre.Length is 0 or > NombreMaximo)
            return Resultado<CategoriaResponse>.Falla(TipoError.Validacion,
                $"El nombre es obligatorio (máximo {NombreMaximo} caracteres).");

        // El icono no puede pasar del máximo
        if (icono.Length > IconoMaximo)
            return Resultado<CategoriaResponse>.Falla(TipoError.Validacion,
                $"El icono admite hasta {IconoMaximo} caracteres.");

        // Comprueba que el usuario no haya llegado al máximo de categorías
        if (await categorias.ContarPorUsuarioAsync(usuarioId, ct) >= CategoriasMaximas)
            return Resultado<CategoriaResponse>.Falla(TipoError.Validacion,
                $"Has alcanzado el máximo de {CategoriasMaximas} categorías.");

        // No se permiten dos categorías con el mismo nombre para el mismo usuario
        if (await categorias.ExisteNombreAsync(usuarioId, nombre, ct))
            return Resultado<CategoriaResponse>.Falla(TipoError.Conflicto,
                "Ya tienes una categoría con ese nombre.");

        // Crea la entidad; el UsuarioId viene del token, nunca del cuerpo de la petición
        var categoria = new Categoria
        {
            Nombre = nombre,
            Icono = icono,
            UsuarioId = usuarioId
        };

        // Guarda la categoría en la base de datos
        await categorias.AgregarAsync(categoria, ct);

        // Devuelve los datos públicos de la categoría creada
        return Resultado<CategoriaResponse>.Ok(ConvertirARespuesta(categoria));
    }

    // LISTAR
    public async Task<Resultado<IReadOnlyList<CategoriaResponse>>> ObtenerDelUsuarioAsync(
        Guid usuarioId, CancellationToken ct = default)
    {
        // Pide al repositorio solo las categorías de ese usuario
        var lista = await categorias.ListarPorUsuarioAsync(usuarioId, ct);

        // Convierte cada entidad en su DTO público
        IReadOnlyList<CategoriaResponse> respuesta = lista.Select(ConvertirARespuesta).ToList();

        // Devuelve la lista (vacía si el usuario aún no tiene categorías)
        return Resultado<IReadOnlyList<CategoriaResponse>>.Ok(respuesta);
    }

    // ELIMINAR
    public async Task<Resultado<bool>> EliminarAsync(
        Guid usuarioId, Guid categoriaId, CancellationToken ct = default)
    {
        // El borrado filtra por id Y por usuario: no se puede eliminar la categoría de otra persona
        var eliminada = await categorias.EliminarAsync(categoriaId, usuarioId, ct);

        // Si no se borró nada, la categoría no existe o es de otro usuario; la respuesta es la misma
        if (!eliminada)
            return Resultado<bool>.Falla(TipoError.NoEncontrado, "Categoría no encontrada.");

        // Operación exitosa
        return Resultado<bool>.Ok(true);
    }

    // Convierte la entidad en el DTO que se devuelve al cliente
    private static CategoriaResponse ConvertirARespuesta(Categoria c) =>
        new(c.Id, c.Nombre, c.Icono, c.CreadoEn);
}
