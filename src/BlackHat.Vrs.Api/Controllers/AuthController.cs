using BlackHat.Vrs.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Api.Controllers;

// AuthController, JWT tabanlı API giriş, kayıt ve mevcut kullanıcı bilgisi endpointlerini yönetir.
// Mobil/harici istemciler için auth servisinin dışa açılan HTTP katmanıdır.
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : VrsControllerBase
{
    // Kullanıcı e-posta/şifre bilgisiyle JWT token üretir.
    // Başarılı cevapta token, son kullanma tarihi ve kullanıcı özetini döndürür.
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginRequest request, CancellationToken cancellationToken)
        => Ok(await authService.LoginAsync(request, cancellationToken));

    // Yeni müşteri kullanıcısı oluşturur ve JWT token ile cevap verir.
    // Varsayılan olarak Musteri rolü atanan kayıt akışıdır.
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterRequest request, CancellationToken cancellationToken)
        => Ok(await authService.RegisterAsync(request, cancellationToken));

    // JWT ile giriş yapmış kullanıcının profil özetini döndürür.
    // Authorization header içindeki token claimlerini kullanır.
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserInfoDto>> Me(CancellationToken cancellationToken)
        => Ok(await authService.GetMeAsync(CurrentUserContext.Id, cancellationToken));
}
