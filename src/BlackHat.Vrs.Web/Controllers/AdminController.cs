using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using BlackHat.Vrs.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Web.Controllers;

// AdminController, Admin rolüne özel dashboard, kullanıcı, stok, hizmet ve rapor ekranlarını yönetir.
// Controller actionları admin panelindeki form post ve listeleme işlemlerini servis katmanına taşır.
[Authorize(Roles = RoleNames.Admin)]
[Route("admin")]
public sealed class AdminController(
    IReportService reportService,
    IUserService userService,
    ISparePartService sparePartService,
    IServiceCatalogService serviceCatalogService) : VrsWebController
{
    [HttpGet("dashboard")]
    // Admin dashboard kartları ve özet rapor verilerini Dashboard.cshtml sayfasına gönderir.
    // Gelir, iş emri, kritik stok ve bekleyen randevu metriklerini gösterir.
    public async Task<IActionResult> Dashboard(CancellationToken cancellationToken)
        => View(new AdminDashboardPageViewModel { Dashboard = await reportService.GetDashboardAsync(cancellationToken) });

    [HttpGet("users")]
    // Admin kullanıcı listesini ve rol seçeneklerini Users.cshtml sayfasına taşır.
    // Personel oluşturma formu için rol listesini ViewBag üzerinden hazırlar.
    public async Task<IActionResult> Users(CancellationToken cancellationToken)
    {
        ViewBag.Roles = await userService.GetRolesAsync(cancellationToken);
        return View(await userService.GetUsersAsync(cancellationToken));
    }

    [ValidateAntiForgeryToken]
    [HttpPost("users/create")]
    // Admin panelindeki personel oluşturma formunu karşılar.
    // Başarılı işlemden sonra kullanıcı listesine mesajla geri döner.
    public async Task<IActionResult> CreateEmployee(string firstName, string lastName, string email, string password, string? phoneNumber, string role, CancellationToken cancellationToken)
    {
        try
        {
            await userService.CreateEmployeeAsync(new CreateEmployeeRequest(firstName, lastName, email, password, phoneNumber, role), cancellationToken);
            FlashSuccess("Personel kullanicisi olusturuldu.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(Users));
    }

    [ValidateAntiForgeryToken]
    [HttpPost("users/{id:int}/deactivate")]
    // Admin tarafından seçilen kullanıcıyı pasif hale getirir.
    // İşlemden sonra Users.cshtml sayfasına yönlendirir.
    public async Task<IActionResult> DeactivateUser(int id, CancellationToken cancellationToken)
    {
        await userService.SetActiveAsync(id, false, cancellationToken);
        return RedirectToAction(nameof(Users));
    }

    [ValidateAntiForgeryToken]
    [HttpPost("users/{id:int}/activate")]
    // Admin tarafından seçilen kullanıcıyı tekrar aktif hale getirir.
    // İşlemden sonra Users.cshtml sayfasına yönlendirir.
    public async Task<IActionResult> ActivateUser(int id, CancellationToken cancellationToken)
    {
        await userService.SetActiveAsync(id, true, cancellationToken);
        return RedirectToAction(nameof(Users));
    }

    [HttpGet("roles")]
    // Sistemde tanımlı rolleri salt okunur olarak gösterir.
    // Admin/roles sayfasına RoleDto listesini gönderir.
    public async Task<IActionResult> Roles(CancellationToken cancellationToken)
        => View(await userService.GetRolesAsync(cancellationToken));

    [HttpGet("spareparts")]
    // Yedek parça listesini arama filtresiyle admin/spareparts sayfasına gönderir.
    // Kritik stok satırları view tarafında bu veriyle vurgulanır.
    public async Task<IActionResult> SpareParts(string? keyword, CancellationToken cancellationToken)
    {
        ViewBag.Keyword = keyword;
        return View(await sparePartService.GetSparePartsAsync(keyword, true, cancellationToken));
    }

    [ValidateAntiForgeryToken]
    [HttpPost("spareparts/create")]
    // Admin yedek parça ekleme formunu karşılar.
    // Validasyon hatalarında kullanıcıyı anlaşılır mesajla stok sayfasına geri yönlendirir.
    public async Task<IActionResult> CreatePart(string partName, string partCode, int stockQuantity, decimal unitPrice, int criticalThreshold, CancellationToken cancellationToken)
    {
        try
        {
            await sparePartService.CreateAsync(new UpsertSparePartRequest(partName, partCode, stockQuantity, unitPrice, criticalThreshold, true), cancellationToken);
            FlashSuccess("Yedek parca eklendi.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(SpareParts));
    }

    [HttpGet("spareparts/{id:int}/edit")]
    // Seçilen yedek parçayı düzenleme formuna getirir.
    // admin/spareparts/{id}/edit route'u üzerinden EditSparePart.cshtml sayfasını açar.
    public async Task<IActionResult> EditSparePart(int id, CancellationToken cancellationToken)
        => View(await sparePartService.GetByIdAsync(id, cancellationToken));

    [ValidateAntiForgeryToken]
    [HttpPost("spareparts/{id:int}/edit")]
    // Yedek parça düzenleme formunun POST işlemini karşılar.
    // Güncelleme başarılıysa admin/spareparts sayfasına başarı mesajıyla döner.
    public async Task<IActionResult> EditSparePart(int id, string partName, string partCode, int stockQuantity, decimal unitPrice, int criticalThreshold, bool isActive, CancellationToken cancellationToken)
    {
        try
        {
            await sparePartService.UpdateAsync(id, new UpsertSparePartRequest(partName, partCode, stockQuantity, unitPrice, criticalThreshold, isActive), cancellationToken);
            FlashSuccess("Yedek parca guncellendi.");
            return RedirectToAction(nameof(SpareParts));
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
            return View(await sparePartService.GetByIdAsync(id, cancellationToken));
        }
    }

    [ValidateAntiForgeryToken]
    [HttpPost("spareparts/{id:int}/increase")]
    // Admin stok artırma formunu karşılar.
    // Pozitif miktar kontrolü servis katmanında yapılır ve kullanıcı stok sayfasına döner.
    public async Task<IActionResult> IncreaseStock(int id, int quantity, CancellationToken cancellationToken)
    {
        try
        {
            await sparePartService.IncreaseStockAsync(id, quantity, cancellationToken);
            FlashSuccess("Stok guncellendi.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(SpareParts));
    }

    [HttpGet("services")]
    // Hizmet katalog kayıtlarını admin/services sayfasına gönderir.
    // Aktif ve pasif hizmetleri yönetim amacıyla birlikte listeler.
    public async Task<IActionResult> Services(CancellationToken cancellationToken)
        => View(await serviceCatalogService.GetServicesAsync(true, cancellationToken));

    [ValidateAntiForgeryToken]
    [HttpPost("services/create")]
    // Admin hizmet ekleme formunu karşılar.
    // Başarılı ekleme sonrası hizmet listesine mesajla geri döner.
    public async Task<IActionResult> CreateService(string serviceName, string? description, decimal basePrice, int estimatedMinutes, CancellationToken cancellationToken)
    {
        try
        {
            await serviceCatalogService.CreateAsync(new UpsertServiceRequest(serviceName, description, basePrice, estimatedMinutes, true), cancellationToken);
            FlashSuccess("Hizmet eklendi.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(Services));
    }

    [ValidateAntiForgeryToken]
    [HttpPost("services/{id:int}/delete")]
    // Seçilen hizmeti pasif hale getirir.
    // İşlem sonrası admin/services sayfasına yönlendirir.
    public async Task<IActionResult> DeleteService(int id, CancellationToken cancellationToken)
    {
        await serviceCatalogService.DeleteAsync(id, cancellationToken);
        return RedirectToAction(nameof(Services));
    }

    [HttpGet("reports")]
    // Admin rapor ekranı için dashboard özet verilerini yeniden kullanır.
    // Raporlar sayfasına temel operasyon metriklerini gönderir.
    public async Task<IActionResult> Reports(CancellationToken cancellationToken)
        => View(await reportService.GetDashboardAsync(cancellationToken));
}
