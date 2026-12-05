// Importa JwtSecurityToken y JwtRegisteredClaimNames
using System.IdentityModel.Tokens.Jwt;
// Importa Claim
using System.Security.Claims;
// Importa Encoding para convertir texto a bytes
using System.Text;
// Importa IOptions
using Microsoft.Extensions.Options;
// Importa SymmetricSecurityKey y SigningCredentials
using Microsoft.IdentityModel.Tokens;
// Importa el contrato
using MiProyecto.Application.Interfaces;
// Importa la entidad Usuario
using MiProyecto.Domain.Entities;

// Espacio de nombres de seguridad
namespace MiProyecto.Infrastructure.Security;

// Genera tokens JWT firmados con HMAC-SHA256
public class JwtTokenGenerator(IOptions<JwtOptions> opciones) : IJwtTokenGenerator
{
    // Guarda las opciones ya leídas de la configuración
    private readonly JwtOptions _opciones = opciones.Value;

    // Crea el token de un usuario
    public (string Token, DateTime ExpiraEn) Generar(Usuario usuario)
    {
        // Calcula cuándo expira el token (siempre en UTC)
        var expira = DateTime.UtcNow.AddMinutes(_opciones.ExpiraMinutos);

        // Claims: datos que viajan dentro del token
        var claims = new List<Claim>
        {
            // "sub" (subject): id del usuario
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            // Email del usuario
            new(JwtRegisteredClaimNames.Email, usuario.Email),
            // Nombre del usuario
            new(JwtRegisteredClaimNames.Name, usuario.Nombre),
            // "jti": id único del token (permitiría revocarlo en el futuro)
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // Convierte la clave secreta de texto a bytes para firmar
        var clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opciones.Key));
        // Define el algoritmo de firma
        var credenciales = new SigningCredentials(clave, SecurityAlgorithms.HmacSha256);

        // Arma el token con emisor, audiencia, claims, vigencia y firma
        var token = new JwtSecurityToken(
            issuer: _opciones.Issuer,
            audience: _opciones.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expira,
            signingCredentials: credenciales);

        // Serializa el token a texto (cabecera.contenido.firma) y lo devuelve con su expiración
        return (new JwtSecurityTokenHandler().WriteToken(token), expira);
    }
}