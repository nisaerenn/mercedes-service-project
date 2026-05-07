using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BlackHat.Vrs.Infrastructure;

// JwtOptions, appsettings içindeki JWT issuer, audience, signing key ve süre ayarlarını temsil eder.
// JwtTokenService ve API authentication yapılandırması bu ayarları kullanır.
public sealed class JwtOptions
{
    public string Issuer { get; set; } = "BlackHat.Vrs";
    public string Audience { get; set; } = "BlackHat.Vrs.Clients";
    public string SigningKey { get; set; } = "development-signing-key-change-me-please-32";
    public int ExpiresMinutes { get; set; } = 120;
}

// PasswordService, kullanıcı parolalarını PBKDF2 ile hashleyen ve doğrulayan güvenlik servisidir.
// Auth akışı ve seed data oluşturma sırasında düz şifre saklanmasını engeller.
public sealed class PasswordService : IPasswordService
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 120_000;

    // Verilen düz parolayı salt ve iterasyon bilgisiyle birlikte saklanabilir hash formatına çevirir.
    // Kullanıcı kaydı ve seed kullanıcı oluşturma işlemlerinde kullanılır.
    public string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return $"v1.{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    // Düz parola ile kayıtlı hash değerini güvenli zamanlı karşılaştırmayla doğrular.
    // Login işlemi sırasında parolanın doğru olup olmadığını kontrol eder.
    public bool Verify(string passwordHash, string password)
    {
        var parts = passwordHash.Split('.');
        if (parts.Length != 4 || parts[0] != "v1" || !int.TryParse(parts[1], out var iterations))
        {
            return false;
        }

        var salt = Convert.FromBase64String(parts[2]);
        var storedHash = Convert.FromBase64String(parts[3]);
        var computed = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, storedHash.Length);
        return CryptographicOperations.FixedTimeEquals(storedHash, computed);
    }
}

// JwtTokenService, doğrulanmış kullanıcı için JWT token üreten altyapı servisidir.
// API login/register cevaplarında kullanıcı rol claimlerini token içine yazar.
public sealed class JwtTokenService(IOptions<JwtOptions> options) : IJwtTokenService
{
    // Kullanıcı id, e-posta, ad ve rol claimlerini içeren imzalı JWT üretir.
    // Token süresi ve imza anahtarı JwtOptions üzerinden alınır.
    public AuthResponseDto CreateToken(User user)
    {
        var jwt = options.Value;
        var expiresAt = DateTime.UtcNow.AddMinutes(jwt.ExpiresMinutes);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role.Name),
            new("role", user.Role.Name)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt,
            signingCredentials: credentials);

        var tokenText = new JwtSecurityTokenHandler().WriteToken(token);
        return new AuthResponseDto(tokenText, expiresAt, new UserInfoDto(user.Id, user.FullName, user.Email, user.Role.Name));
    }
}
