using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using TiendaWeb2.Models;

namespace TiendaWeb2.Services;

public static class Claves
{
    public static (string Hash, string Salt) Crear(string clave)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(clave, salt, 600000, HashAlgorithmName.SHA256, 32);
        return ("600000." + Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    public static bool Verificar(string clave, string hash, string salt)
    {
        string[] partes = hash.Split('.');
        int vueltas = partes.Length == 2 ? int.Parse(partes[0]) : 150000;
        hash = partes[^1];
        byte[] calculado = Rfc2898DeriveBytes.Pbkdf2(clave, Convert.FromBase64String(salt),
            vueltas, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(calculado, Convert.FromBase64String(hash));
    }
}

public class Tokens(string secreto)
{
    public string Generar(Usuario usuario)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new Claim("name", usuario.Nombre),
            new Claim("role", usuario.Rol),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        var llave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secreto));
        var token = new JwtSecurityToken(
            issuer: "TiendaWeb2", audience: "TiendaWeb2Web", claims: claims,
            notBefore: DateTime.UtcNow, expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: new SigningCredentials(llave, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
