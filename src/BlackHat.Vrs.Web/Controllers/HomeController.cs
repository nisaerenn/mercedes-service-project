using System.Diagnostics;
using BlackHat.Vrs.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Web.Controllers;

// HomeController, web uygulamasının giriş noktasını ve genel hata sayfasını yönetir.
// Giriş yapan kullanıcıyı rolüne göre doğru panele yönlendiren hafif bir controllerdır.
public sealed class HomeController : VrsWebController
{
    // Ana sayfa isteğini karşılar ve oturum durumuna göre login veya role özel panele yönlendirir.
    // Kullanıcı zaten giriş yaptıysa rol bazlı dashboard akışı başlatılır.
    [AllowAnonymous]
    public IActionResult Index()
    {
        if (!User.Identity?.IsAuthenticated ?? true)
        {
            return RedirectToAction("Login", "Auth");
        }

        return RedirectToRoleHome();
    }

    // Beklenmeyen MVC hatalarında standart hata sayfasını döndürür.
    // RequestId bilgisini Error view modeline ekler.
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
        => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
