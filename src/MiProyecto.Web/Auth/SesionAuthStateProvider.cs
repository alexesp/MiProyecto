// Importa el manejador que lee tokens JWT (no los valida: el token lo emitió este mismo servidor)
using System.IdentityModel.Tokens.Jwt;
// Importa ClaimsIdentity y ClaimsPrincipal, que representan al usuario
using System.Security.Claims;
// Importa CryptographicException, que salta si el almacén protegido no se puede descifrar
using System.Security.Cryptography;
// Importa AuthenticationStateProvider y AuthenticationState
using Microsoft.AspNetCore.Components.Authorization;
// Importa ProtectedSessionStorage: almacén del navegador cifrado con Data Protection
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

// Espacio de nombres de las clases de autenticación de la interfaz
namespace MiProyecto.Web.Auth;

// Dice a Blazor quién es el usuario actual; el constructor primario recibe el almacén del navegador
public class SesionAuthStateProvider(ProtectedSessionStorage almacen) : AuthenticationStateProvider
{
    // Nombre con el que se guarda el token en el almacén del navegador
    private const string ClaveToken = "token";

    // Usuario "vacío" (sin identidad autenticada) que representa a un visitante anónimo
    private static readonly ClaimsPrincipal Anonimo = new(new ClaimsIdentity());

    // Lector de tokens JWT, reutilizado en todas las llamadas
    private readonly JwtSecurityTokenHandler _manejador = new();

    // Usuario actual en memoria; empieza como anónimo
    private ClaimsPrincipal _usuario = Anonimo;

    // Momento (UTC) en que expira el token actual
    private DateTime _expiraEn = DateTime.MinValue;

    // Token actual; las páginas lo pueden usar para llamar a APIs protegidas (null si no hay sesión)
    public string? Token { get; private set; }

    // Blazor llama a este método cada vez que necesita saber quién es el usuario
    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        // Si ya hay un token vigente en memoria, lo usa sin consultar el navegador
        if (Token is not null && _expiraEn > DateTime.UtcNow)
            return new AuthenticationState(_usuario);

        try
        {
            // Lee el token guardado en el navegador (devuelve Success=false si no hay nada)
            var guardado = await almacen.GetAsync<string>(ClaveToken);
            // Aplica el token leído, o ninguno si no existía
            Aplicar(guardado.Success ? guardado.Value : null);
        }
        catch (InvalidOperationException)
        {
            // Durante el prerenderizado no hay JavaScript disponible: devuelve anónimo sin borrar nada
            return new AuthenticationState(Anonimo);
        }
        catch (CryptographicException)
        {
            // El dato guardado no se puede descifrar (por ejemplo, cambiaron las claves): sesión anónima
            Aplicar(null);
        }

        // Devuelve el estado resultante
        return new AuthenticationState(_usuario);
    }

    // Se llama tras un login o registro correctos
    public async Task IniciarSesionAsync(string token)
    {
        // Guarda el token (cifrado) en el almacén de sesión del navegador
        await almacen.SetAsync(ClaveToken, token);
        // Actualiza el usuario en memoria con los datos del token
        Aplicar(token);
        // Avisa a todos los componentes (menú, páginas) de que el usuario cambió
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_usuario)));
    }

    // Se llama al pulsar "Cerrar sesión"
    public async Task CerrarSesionAsync()
    {
        // Borra el token del navegador
        await almacen.DeleteAsync(ClaveToken);
        // Vuelve a dejar el usuario como anónimo
        Aplicar(null);
        // Avisa a los componentes del cambio
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_usuario)));
    }

    // Convierte un token en usuario (o en anónimo si es nulo, inválido o está caducado)
    private void Aplicar(string? token)
    {
        // Sin token: no hay sesión
        if (string.IsNullOrWhiteSpace(token))
        {
            Limpiar();
            return;
        }

        try
        {
            // Lee el contenido del token (cabecera, claims y fechas)
            var jwt = _manejador.ReadJwtToken(token);

            // Si ya caducó, se trata como si no hubiera sesión
            if (jwt.ValidTo <= DateTime.UtcNow)
            {
                Limpiar();
                return;
            }

            // Crea la identidad con los claims del token; "jwt" es el tipo de autenticación,
            // "name" indica qué claim es el nombre y "role" cuál es el rol
            var identidad = new ClaimsIdentity(jwt.Claims, "jwt", "name", "role");
            // Guarda el usuario autenticado en memoria
            _usuario = new ClaimsPrincipal(identidad);
            // Guarda el token y su fecha de expiración
            Token = token;
            _expiraEn = jwt.ValidTo;
        }
        catch (Exception)
        {
            // Cualquier fallo al leer el token (formato inválido, texto corrupto) equivale a no tener sesión
            Limpiar();
        }
    }

    // Deja el estado como visitante anónimo
    private void Limpiar()
    {
        // Elimina el token en memoria
        Token = null;
        // Reinicia la fecha de expiración
        _expiraEn = DateTime.MinValue;
        // Vuelve al usuario anónimo
        _usuario = Anonimo;
    }
}
