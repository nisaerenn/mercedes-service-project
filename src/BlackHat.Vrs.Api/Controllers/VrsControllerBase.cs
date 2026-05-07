using System.Security.Claims;
using BlackHat.Vrs.Application;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Api.Controllers;

[ApiController]
// VrsControllerBase, API controllerları için ortak kullanıcı bağlamı üretir.
// JWT claimlerinden CurrentUserContext oluşturup servis katmanına aktarır.
public abstract class VrsControllerBase : ControllerBase
{
    // JWT içindeki kullanıcı id, e-posta ve rol claimlerini okur.
    // Tüm korumalı API endpointlerinde yetki ve sahiplik kontrolleri için kullanılır.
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
}
