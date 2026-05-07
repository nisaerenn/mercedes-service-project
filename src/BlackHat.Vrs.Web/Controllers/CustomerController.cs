using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using BlackHat.Vrs.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Web.Controllers;

// CustomerController, Musteri rolündeki kullanıcıların araç, randevu, servis geçmişi ve fatura ekranlarını yönetir.
// Tüm actionlar giriş yapan müşterinin kendi verileriyle çalışacak şekilde servis katmanındaki sahiplik kontrollerini kullanır.
[Authorize(Roles = RoleNames.Musteri)]
[Route("customer")]
public sealed class CustomerController(
    IVehicleService vehicleService,
    IVehicleModelService vehicleModelService,
    IAppointmentService appointmentService,
    IWorkOrderService workOrderService,
    IInvoiceService invoiceService) : VrsWebController
{
    [HttpGet("vehicles")]
    // Müşterinin araç listesini ve Mercedes model dropdown verisini customer/vehicles sayfasına gönderir.
    // Aktif ve pasif tüm müşteri araçları bu ekranda gösterilir.
    public async Task<IActionResult> Vehicles(CancellationToken cancellationToken)
        => View(new CustomerVehiclesPageViewModel
        {
            Vehicles = await vehicleService.GetVehiclesAsync(CurrentUserContext, cancellationToken),
            VehicleModels = await vehicleModelService.GetActiveModelsAsync(cancellationToken)
        });

    [ValidateAntiForgeryToken]
    [HttpPost("vehicles")]
    // customer/vehicles sayfasındaki araç ekleme formunu karşılar.
    // ModelState ve servis validasyonlarından sonra kullanıcıyı tekrar araç listesine yönlendirir.
    public async Task<IActionResult> AddVehicle(VehicleFormViewModel form, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                FlashError("Arac bilgilerini kontrol edin.");
                return RedirectToAction(nameof(Vehicles));
            }

            await vehicleService.CreateAsync(new CreateVehicleRequest(form.Vin, form.Plate, form.Model, form.ModelYear, null), CurrentUserContext, cancellationToken);
            FlashSuccess("Arac kaydedildi.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(Vehicles));
    }

    [ValidateAntiForgeryToken]
    [HttpPost("vehicles/{vin}/deactivate")]
    // Müşterinin kendi aktif aracını pasifleştirmesini sağlar.
    // İşlem tamamlanınca customer/vehicles sayfasına başarı veya hata mesajıyla döner.
    public async Task<IActionResult> DeactivateVehicle(string vin, CancellationToken cancellationToken)
    {
        try
        {
            await vehicleService.SetActiveAsync(vin, false, CurrentUserContext, cancellationToken);
            FlashSuccess("Arac pasiflestirildi.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(Vehicles));
    }

    [ValidateAntiForgeryToken]
    [HttpPost("vehicles/{vin}/activate")]
    // Müşterinin kendi pasif aracını tekrar aktif hale getirmesini sağlar.
    // Başka müşteriye ait araçlar servis katmanındaki sahiplik kontrolüyle engellenir.
    public async Task<IActionResult> ActivateVehicle(string vin, CancellationToken cancellationToken)
    {
        try
        {
            await vehicleService.SetActiveAsync(vin, true, CurrentUserContext, cancellationToken);
            FlashSuccess("Arac aktiflestirildi.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(Vehicles));
    }

    [HttpGet("appointments")]
    // Müşterinin araçlarını ve randevu geçmişini customer/appointments sayfasına taşır.
    // Randevu oluşturma formu bu verilerle araç seçimi yapar.
    public async Task<IActionResult> Appointments(CancellationToken cancellationToken)
    {
        var vm = new CustomerAppointmentPageViewModel
        {
            Vehicles = await vehicleService.GetVehiclesAsync(CurrentUserContext, cancellationToken),
            Appointments = await appointmentService.GetAppointmentsAsync(CurrentUserContext, cancellationToken)
        };
        return View(vm);
    }

    [ValidateAntiForgeryToken]
    [HttpPost("appointments")]
    // customer/appointments sayfasındaki randevu oluşturma formunu karşılar.
    // Slot doluluğu ve araç sahipliği kontrolleri servis katmanında yapılır.
    public async Task<IActionResult> CreateAppointment(AppointmentFormViewModel form, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                FlashError("Randevu bilgilerini kontrol edin.");
                return RedirectToAction(nameof(Appointments));
            }

            await appointmentService.CreateAsync(new CreateAppointmentRequest(form.VehicleVin, form.AppointmentDate, form.AppointmentTime, form.Description), CurrentUserContext, cancellationToken);
            FlashSuccess("Randevu talebi olusturuldu.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(Appointments));
    }

    [HttpGet("appointments/slots")]
    // Seçilen tarihe göre uygun randevu saatlerini JSON olarak döndürür.
    // Randevu formundaki saat dropdown'ı fetch/AJAX ile bu action'ı kullanır.
    public async Task<IActionResult> Slots(DateOnly date, CancellationToken cancellationToken)
        => Json((await appointmentService.GetAvailableSlotsAsync(date, cancellationToken)).Select(x => x.ToString("HH:mm")));

    [ValidateAntiForgeryToken]
    [HttpPost("appointments/{id:int}/cancel")]
    // Müşterinin kendi bekleyen randevusunu iptal etmesini sağlar.
    // İşlem sonrası kullanıcı customer/appointments sayfasına yönlendirilir.
    public async Task<IActionResult> CancelAppointment(int id, CancellationToken cancellationToken)
    {
        try
        {
            await appointmentService.CancelAsync(id, CurrentUserContext, cancellationToken);
            FlashSuccess("Randevu iptal edildi.");
        }
        catch (AppException ex)
        {
            FlashError(ex.Message);
        }

        return RedirectToAction(nameof(Appointments));
    }

    [HttpGet("service-history")]
    // Müşterinin kendi araçlarına ait servis geçmişini listeler.
    // customer/service-history sayfasına iş emri özetlerini gönderir.
    public async Task<IActionResult> ServiceHistory(CancellationToken cancellationToken)
        => View(await workOrderService.GetWorkOrdersAsync(CurrentUserContext, cancellationToken));

    [HttpGet("invoices")]
    // Müşterinin kendi faturalarını customer/invoices sayfasında listeler.
    // Servis katmanı başka müşterilerin faturalarını filtreler.
    public async Task<IActionResult> Invoices(CancellationToken cancellationToken)
        => View(await invoiceService.GetInvoicesAsync(CurrentUserContext, cancellationToken));

    [HttpGet("invoices/{id:int}")]
    // Müşterinin yetkili olduğu fatura detayını gösterir.
    // Print-friendly invoice view bu action'dan gelen InvoiceDto ile oluşturulur.
    public async Task<IActionResult> InvoiceDetails(int id, CancellationToken cancellationToken)
        => View(await invoiceService.GetByIdAsync(id, CurrentUserContext, cancellationToken));
}
