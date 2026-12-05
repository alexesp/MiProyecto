// Importa MailAddress, usado para validar el formato del email
using System.Net.Mail;
// Importa Resultado y TipoError
using MiProyecto.Application.Common;
// Importa los DTOs
using MiProyecto.Application.DTOs;
// Importa los contratos
using MiProyecto.Application.Interfaces;
// Importa la entidad Usuario
using MiProyecto.Domain.Entities;

// Espacio de nombres de los servicios de la capa Application
namespace MiProyecto.Application.Services;

// Lógica de registro, login y cambio de contraseña
// Constructor primario: recibe las dependencias por inyección
public class AuthService(
    IUsuarioRepository usuarios,
    IPasswordHasher hasher,
    IJwtTokenGenerator jwt) : IAuthService
{
    // Longitud mínima de contraseña
    private const int PasswordMinima = 8;
    // BCrypt solo usa los primeros 72 bytes, así que limitamos el máximo
    private const int PasswordMaxima = 72;

    // REGISTRO
    public async Task<Resultado<AuthResponse>> RegistrarAsync(RegistroRequest request, CancellationToken ct = default)
    {
        // Limpia espacios del nombre (si viene null, usa texto vacío)
        var nombre = request.Nombre?.Trim() ?? string.Empty;
        // Normaliza el email: sin espacios y en minúsculas
        var email = NormalizarEmail(request.Email);

        // El nombre es obligatorio y no puede pasar de 100 caracteres
        if (nombre.Length is 0 or > 100)
            return Resultado<AuthResponse>.Falla(TipoError.Validacion, "El nombre es obligatorio (máximo 100 caracteres).");

        // El email debe tener un formato válido
        if (!EmailValido(email))
            return Resultado<AuthResponse>.Falla(TipoError.Validacion, "El email no es válido.");

        // La contraseña debe cumplir la longitud permitida
        if (!PasswordValida(request.Password))
            return Resultado<AuthResponse>.Falla(TipoError.Validacion,
                $"La contraseña debe tener entre {PasswordMinima} y {PasswordMaxima} caracteres.");

        // No se permiten dos cuentas con el mismo email
        if (await usuarios.ExisteEmailAsync(email, ct))
            return Resultado<AuthResponse>.Falla(TipoError.Conflicto, "Ya existe una cuenta con ese email.");

        // Crea la entidad guardando solo el hash, nunca la contraseña
        var usuario = new Usuario
        {
            Nombre = nombre,
            Email = email,
            PasswordHash = hasher.Hashear(request.Password)
        };

        // Guarda el usuario en la base de datos
        await usuarios.AgregarAsync(usuario, ct);

        // Devuelve el token para que el usuario quede identificado al registrarse
        return Resultado<AuthResponse>.Ok(CrearRespuesta(usuario));
    }

    // LOGIN
    public async Task<Resultado<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        // Normaliza el email igual que en el registro
        var email = NormalizarEmail(request.Email);

        // Busca al usuario por email
        var usuario = await usuarios.ObtenerPorEmailAsync(email, ct);

        // Mismo mensaje si el email no existe o la contraseña es incorrecta,
        // para no revelar qué emails están registrados
        if (usuario is null || string.IsNullOrEmpty(request.Password) ||
            !hasher.Verificar(request.Password, usuario.PasswordHash))
            return Resultado<AuthResponse>.Falla(TipoError.NoAutorizado, "Email o contraseña incorrectos.");

        // Credenciales correctas: devuelve el token
        return Resultado<AuthResponse>.Ok(CrearRespuesta(usuario));
    }

    // CAMBIO DE CONTRASEÑA
    public async Task<Resultado<bool>> CambiarPasswordAsync(Guid usuarioId, CambiarPasswordRequest request, CancellationToken ct = default)
    {
        // Busca al usuario autenticado
        var usuario = await usuarios.ObtenerPorIdAsync(usuarioId, ct);
        // Si el id del token ya no existe en la base de datos, devuelve 404
        if (usuario is null)
            return Resultado<bool>.Falla(TipoError.NoEncontrado, "Usuario no encontrado.");

        // Exige la contraseña actual correcta, por si alguien usa una sesión abierta ajena
        if (string.IsNullOrEmpty(request.PasswordActual) ||
            !hasher.Verificar(request.PasswordActual, usuario.PasswordHash))
            return Resultado<bool>.Falla(TipoError.NoAutorizado, "La contraseña actual es incorrecta.");

        // Valida la contraseña nueva
        if (!PasswordValida(request.PasswordNueva))
            return Resultado<bool>.Falla(TipoError.Validacion,
                $"La contraseña nueva debe tener entre {PasswordMinima} y {PasswordMaxima} caracteres.");

        // Evita reutilizar la misma contraseña
        if (request.PasswordNueva == request.PasswordActual)
            return Resultado<bool>.Falla(TipoError.Validacion, "La contraseña nueva debe ser distinta de la actual.");

        // Guarda el hash de la contraseña nueva
        usuario.PasswordHash = hasher.Hashear(request.PasswordNueva);
        // Persiste el cambio
        await usuarios.ActualizarAsync(usuario, ct);

        // Operación exitosa
        return Resultado<bool>.Ok(true);
    }

    // Quita espacios y pasa a minúsculas; si viene null, devuelve texto vacío
    private static string NormalizarEmail(string? email) =>
        (email ?? string.Empty).Trim().ToLowerInvariant();

    // Comprueba formato de email y que no tenga nombre decorado ("Ana <ana@x.com>")
    private static bool EmailValido(string email) =>
        email.Length is > 0 and <= 254 &&
        MailAddress.TryCreate(email, out var direccion) &&
        direccion.Address == email;

    // Comprueba que la contraseña no sea nula y cumpla los límites de longitud
    private static bool PasswordValida(string? password) =>
        password is not null && password.Length >= PasswordMinima && password.Length <= PasswordMaxima;

    // Genera el token y arma la respuesta que se devuelve al cliente
    private AuthResponse CrearRespuesta(Usuario usuario)
    {
        // Pide el token y su fecha de expiración al generador JWT
        var (token, expira) = jwt.Generar(usuario);
        // Devuelve los datos públicos del usuario con el token
        return new AuthResponse(usuario.Id, usuario.Nombre, usuario.Email, token, expira);
    }
}