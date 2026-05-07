using System.Security.Claims;
using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Web.Controllers;

// VrsWebController, MVC controllerları için ortak kullanıcı bağlamı ve yardımcı yönlendirmeleri sağlar.
// Role göre ana sayfaya yönlendirme ve flash mesaj işlemleri burada toplanır.
public abstract class VrsWebController : Controller
{
    // Cookie içindeki claimlerden CurrentUserContext oluşturur.
    // Servis katmanındaki rol ve sahiplik kontrollerine mevcut kullanıcı bilgisini taşır.
    protected CurrentUserContext CurrentUserContext
    {
        get
        {
            var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
            var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            return new CurrentUserContext(id, email, role);
        }
    }

    // Mevcut cookie rol claimine göre kullanıcıyı kendi paneline yönlendirir.
    // Login dışındaki genel home redirect akışlarında kullanılır.
    protected IActionResult RedirectToRoleHome()
        => RedirectToRoleHome(User.FindFirstValue(ClaimTypes.Role) ?? string.Empty);

    // Verilen role göre doğru başlangıç sayfasını belirler.
    // Login sonrası yeni oluşturulan role bilgisiyle yanlış AccessDenied yönlendirmesini engeller.
    protected IActionResult RedirectToRoleHome(string role)
    {
        if (role == RoleNames.Admin)
        {
            return RedirectToAction("Dashboard", "Admin");
        }

        if (role == RoleNames.Danisman)
        {
            return RedirectToAction("Appointments", "Advisor");
        }

        if (role == RoleNames.Usta)
        {
            return RedirectToAction("WorkOrders", "Technician");
        }

        return RedirectToAction("Vehicles", "Customer");
    }

    // Başarılı işlemler için tek seferlik TempData mesajı oluşturur.
    // Layout içinde kullanıcıya yeşil bildirim olarak gösterilir.
    protected void FlashSuccess(string message) => TempData["Success"] = message;

    // Hatalı işlemler için tek seferlik TempData mesajı oluşturur.
    // Layout içinde kullanıcıya kırmızı bildirim olarak gösterilir.
    protected void FlashError(string message) => TempData["Error"] = message;
}
