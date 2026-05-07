using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Web.Controllers;

// AdvisorController, Danışman ve Admin rollerinin randevu, iş emri ve fatura operasyonlarını yönetir.
// Danışman panelindeki onay, atama, hizmet ekleme ve fatura kesme formlarını karşılar.
[Authorize(Roles = RoleNames.Danisman + "," + RoleNames.Admin)]
[Route("advisor")]
public sealed class AdvisorController(
    IAppointmentService appointmentService,
    IWorkOrderService workOrderService,
    IUserService userService,
    IServiceCatalogService serviceCatalogService,
    IInvoiceService invoiceService) : VrsWebController
{
    [HttpGet("appointments")]
    // Danışmanın görebileceği randevuları advisor/appointments sayfasına gönderir.
    // Onay, red ve iş emrine dönüştürme butonları bu liste üzerinden çalışır.
    public async Task<IActionResult> Appointments(CancellationToken cancellationToken)
        => View(await appointmentService.GetAppointmentsAsync(CurrentUserContext, cancellationToken));

    [ValidateAntiForgeryToken]
    [HttpPost("appointments/{id:int}/approve")]
    // Bekleyen randevuyu onaylama form post'unu karşılar.
    // İşlem sonrası randevu listesine geri döner.
    public async Task<IActionResult> Approve(int id, CancellationToken cancellationToken)
    {
        await appointmentService.ApproveAsync(id, CurrentUserContext, cancellationToken);
        return RedirectToAction(nameof(Appointments));
    }

    [ValidateAntiForgeryToken]
    [HttpPost("appointments/{id:int}/reject")]
    // Randevu reddetme form post'unu karşılar.
    // İsteğe bağlı red nedeni servis katmanında açıklamaya eklenir.
    public async Task<IActionResult> Reject(int id, string? reason, CancellationToken cancellationToken)
    {
        await appointmentService.RejectAsync(id, CurrentUserContext, reason, cancellationToken);
        return RedirectToAction(nameof(Appointments));
    }

    [ValidateAntiForgeryToken]
    [HttpPost("appointments/{id:int}/workorder")]
    // Onaylı randevudan iş emri oluşturma formunu karşılar.
    // Başarılı işlemden sonra danışman randevu listesine mesajla döner.
    public async Task<IActionResult> CreateWorkOrder(int id, string? faultDescription, CancellationToken cancellationToken)
    {
        try
        {
            await workOrderService.CreateFromAppointmentAsync(id, new CreateWorkOrderRequest(faultDescription), CurrentUserContext, cancellationToken);
            FlashSuccess("Is emri olusturuldu.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(Appointments));
    }

    [HttpGet("workorders")]
    // Aktif ve geçmiş iş emirlerini danışman iş emri sayfasına gönderir.
    // Uygun ustalar ve hizmet katalog verileri ViewBag ile hazırlanır.
    public async Task<IActionResult> WorkOrders(CancellationToken cancellationToken)
    {
        ViewBag.Technicians = await userService.GetAvailableTechniciansAsync(cancellationToken);
        ViewBag.Services = await serviceCatalogService.GetServicesAsync(false, cancellationToken);
        return View(await workOrderService.GetWorkOrdersAsync(CurrentUserContext, cancellationToken));
    }

    [ValidateAntiForgeryToken]
    [HttpPost("workorders/{id:int}/assign")]
    // İş emrine usta atama form post'unu karşılar.
    // Ustanın aktif iş emri olup olmadığı servis katmanında kontrol edilir.
    public async Task<IActionResult> Assign(int id, int technicianId, CancellationToken cancellationToken)
    {
        try
        {
            await workOrderService.AssignTechnicianAsync(id, technicianId, CurrentUserContext, cancellationToken);
            FlashSuccess("Usta atandi.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(WorkOrders));
    }

    [ValidateAntiForgeryToken]
    [HttpPost("workorders/{id:int}/services")]
    // İş emrine hizmet kalemi ekleme formunu karşılar.
    // Başarılı veya hatalı sonuçta advisor/workorders sayfasına geri döner.
    public async Task<IActionResult> AddService(int id, int serviceId, int quantity, CancellationToken cancellationToken)
    {
        try
        {
            await workOrderService.AddServiceAsync(id, new AddWorkOrderServiceRequest(serviceId, quantity), CurrentUserContext, cancellationToken);
            FlashSuccess("Hizmet is emrine eklendi.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(WorkOrders));
    }

    [ValidateAntiForgeryToken]
    [HttpPost("workorders/{id:int}/invoice")]
    // Tamamlanmış iş emri için fatura oluşturma formunu karşılar.
    // Başarılı işlemde fatura detay sayfasına yönlendirir.
    public async Task<IActionResult> GenerateInvoice(int id, CancellationToken cancellationToken)
    {
        try
        {
            var invoice = await invoiceService.GenerateAsync(id, CurrentUserContext, cancellationToken);
            FlashSuccess("Fatura olusturuldu.");
            return RedirectToAction(nameof(InvoiceDetails), new { id = invoice.Id });
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
            return RedirectToAction(nameof(WorkOrders));
        }
    }

    [HttpGet("invoices")]
    // Danışmanın erişebileceği faturaları advisor/invoices sayfasında listeler.
    // Admin ve Danışman rolleri tüm faturaları görebilir.
    public async Task<IActionResult> Invoices(CancellationToken cancellationToken)
        => View(await invoiceService.GetInvoicesAsync(CurrentUserContext, cancellationToken));

    [HttpGet("invoices/{id:int}")]
    // Seçilen faturanın detayını danışman ekranında gösterir.
    // Yazdırılabilir fatura görünümü InvoiceDto verisiyle oluşturulur.
    public async Task<IActionResult> InvoiceDetails(int id, CancellationToken cancellationToken)
        => View(await invoiceService.GetByIdAsync(id, CurrentUserContext, cancellationToken));
}
