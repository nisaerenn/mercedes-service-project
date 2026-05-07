using System.Security.Claims;
using BlackHat.Vrs.Application;
using BlackHat.Vrs.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Web.Controllers;

// AuthController, MVC kullanıcı giriş, kayıt, çıkış ve access denied ekranlarını yönetir.
// Cookie authentication ile web oturumunu başlatır ve role göre doğru panele yönlendirir.
[Route("auth")]
public sealed class AuthController(IAuthService authService) : VrsWebController
{
    // Login formunu kullanıcıya gösterir.
    // Anonim kullanıcıların /auth/login route'u üzerinden eriştiği başlangıç sayfasıdır.
    [AllowAnonymous]
    [HttpGet("login")]
    public IActionResult Login() => View(new LoginViewModel());

    // Login formunun POST isteğini karşılar ve başarılı girişte cookie oturumu oluşturur.
    // Kullanıcı rolüne göre Admin, Danışman, Usta veya Müşteri paneline yönlendirir.
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var response = await authService.LoginAsync(new LoginRequest(model.Email, model.Password), cancellationToken);
            await SignInAsync(response.User);
            return RedirectToRoleHome(response.User.Role);
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    // Müşteri kayıt formunu gösterir.
    // Yeni kullanıcılar /auth/register route'u üzerinden Musteri hesabı oluşturabilir.
    [AllowAnonymous]
    [HttpGet("register")]
    public IActionResult Register() => View(new RegisterViewModel());

    // Müşteri kayıt formunun POST isteğini karşılar ve yeni kullanıcıyı sisteme ekler.
    // Başarılı kayıttan sonra cookie oturumu açıp müşteri paneline yönlendirir.
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var response = await authService.RegisterAsync(new RegisterRequest(model.FirstName, model.LastName, model.Email, model.Password, model.PhoneNumber), cancellationToken);
            await SignInAsync(response.User);
            return RedirectToRoleHome(response.User.Role);
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    // Oturumdaki kullanıcıyı cookie authentication üzerinden sistemden çıkarır.
    // Çıkış sonrası login sayfasına yönlendirme yapar.
    [Authorize]
    [ValidateAntiForgeryToken]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    // Yetkisiz erişimlerde kullanıcıya access denied sayfasını gösterir.
    // Sadece authorization başarısız olduğunda cookie middleware tarafından kullanılır.
    [AllowAnonymous]
    [HttpGet("access-denied")]
    public IActionResult AccessDenied() => View();

    // Giriş yapan kullanıcının id, ad, e-posta ve rol claimlerini cookie içine yazar.
    // MVC [Authorize] ve User.IsInRole kontrollerinin çalışmasını sağlar.
    private async Task SignInAsync(UserInfoDto user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true });
    }
}
