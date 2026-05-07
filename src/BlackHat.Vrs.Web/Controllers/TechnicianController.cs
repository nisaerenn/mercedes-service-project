using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Web.Controllers;

// TechnicianController, Usta rolündeki kullanıcının atanmış iş emirlerini yönetir.
// Usta panelinde iş başlatma, not ekleme, parça kullanımı ve tamamlama işlemlerini karşılar.
[Authorize(Roles = RoleNames.Usta)]
[Route("technician")]
public sealed class TechnicianController(
    IWorkOrderService workOrderService,
    ISparePartService sparePartService) : VrsWebController
{
    [HttpGet("workorders")]
    // Atanmış iş emirlerini technician/workorders sayfasında listeler.
    // Usta yalnızca kendisine atanmış kayıtları görebilir.
    public async Task<IActionResult> WorkOrders(CancellationToken cancellationToken)
        => View(await workOrderService.GetWorkOrdersAsync(CurrentUserContext, cancellationToken));

    [HttpGet("workorders/{id:int}")]
    // İş emri detayını, seçilmiş hizmetleri ve aranabilir parça listesini gösterir.
    // Parça arama kelimesiyle yedek parça dropdown/listesi filtrelenir.
    public async Task<IActionResult> Details(int id, string? keyword, CancellationToken cancellationToken)
    {
        ViewBag.Parts = await sparePartService.GetSparePartsAsync(keyword, false, cancellationToken);
        ViewBag.Keyword = keyword;
        return View(await workOrderService.GetByIdAsync(id, CurrentUserContext, cancellationToken));
    }

    [ValidateAntiForgeryToken]
    [HttpPost("workorders/{id:int}/start")]
    // Ustanın atanmış iş emrini başlatma formunu karşılar.
    // İşlemden sonra aynı detay sayfasına mesajla geri döner.
    public async Task<IActionResult> Start(int id, CancellationToken cancellationToken)
    {
        try
        {
            await workOrderService.StartAsync(id, CurrentUserContext, cancellationToken);
            FlashSuccess("Is emri baslatildi.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [ValidateAntiForgeryToken]
    [HttpPost("workorders/{id:int}/notes")]
    // Ustanın teknik notları kaydetme formunu karşılar.
    // Kilitli iş emirlerinde servis katmanı değişikliği engeller.
    public async Task<IActionResult> Notes(int id, string technicalNotes, CancellationToken cancellationToken)
    {
        try
        {
            await workOrderService.UpdateNotesAsync(id, new UpdateTechnicalNotesRequest(technicalNotes), CurrentUserContext, cancellationToken);
            FlashSuccess("Teknik notlar kaydedildi.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [ValidateAntiForgeryToken]
    [HttpPost("workorders/{id:int}/parts")]
    // İş emrine yedek parça kullanımı ekleme form post'unu karşılar.
    // Stok yetersizse isteğe bağlı tedarik talebi oluşturma seçeneğini servis katmanına iletir.
    public async Task<IActionResult> AddPart(int id, int sparePartId, int quantity, bool createProcurementRequestIfInsufficient, CancellationToken cancellationToken)
    {
        try
        {
            await workOrderService.AddPartAsync(id, new AddPartUsageRequest(sparePartId, quantity, createProcurementRequestIfInsufficient), CurrentUserContext, cancellationToken);
            FlashSuccess("Parca kullanimi kaydedildi.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [ValidateAntiForgeryToken]
    [HttpPost("workorders/{id:int}/complete")]
    // Ustanın iş emrini tamamlandı durumuna almasını sağlar.
    // Başarılı işlemden sonra iş emri detay sayfasına geri döner.
    public async Task<IActionResult> Complete(int id, CancellationToken cancellationToken)
    {
        try
        {
            await workOrderService.CompleteAsync(id, CurrentUserContext, cancellationToken);
            FlashSuccess("Is emri tamamlandi.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
