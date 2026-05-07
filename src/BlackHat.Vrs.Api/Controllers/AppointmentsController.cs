using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Api.Controllers;

// AppointmentsController, randevu listeleme, oluşturma, onay, red ve iptal API endpointlerini yönetir.
// Rol bazlı randevu erişimi ve slot doluluk kontrolleri AppointmentService tarafından yapılır.
[Authorize]
[Route("api/appointments")]
public sealed class AppointmentsController(IAppointmentService appointmentService) : VrsControllerBase
{
    // Mevcut kullanıcının görebileceği randevuları döndürür.
    // Müşteri kendi randevularını, Danışman/Admin tüm kayıtları görür.
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AppointmentDto>>> Get(CancellationToken cancellationToken)
        => Ok(await appointmentService.GetAppointmentsAsync(CurrentUserContext, cancellationToken));

    // Belirli randevu detayını döndürür.
    // Görüntüleme yetkisi CurrentUserContext üzerinden kontrol edilir.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> GetById(int id, CancellationToken cancellationToken)
        => Ok(await appointmentService.GetByIdAsync(id, CurrentUserContext, cancellationToken));

    // Seçilen tarihteki uygun randevu saatlerini döndürür.
    // Web randevu formu ve API istemcileri bu endpointi kullanabilir.
    [AllowAnonymous]
    [HttpGet("available-slots")]
    public async Task<ActionResult<IReadOnlyList<TimeOnly>>> AvailableSlots([FromQuery] DateOnly date, CancellationToken cancellationToken)
        => Ok(await appointmentService.GetAvailableSlotsAsync(date, cancellationToken));

    // Müşteri rolüyle yeni randevu talebi oluşturur.
    // Aynı tarih-saat doluysa servis ve DB seviyesinde engellenir.
    [Authorize(Roles = RoleNames.Musteri)]
    [HttpPost]
    public async Task<ActionResult<AppointmentDto>> Create(CreateAppointmentRequest request, CancellationToken cancellationToken)
        => Ok(await appointmentService.CreateAsync(request, CurrentUserContext, cancellationToken));

    // Danışman/Admin tarafından bekleyen randevuyu onaylar.
    // Başarılı işlemde güncel randevu DTO'su döner.
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Danisman)]
    [HttpPatch("{id:int}/approve")]
    public async Task<ActionResult<AppointmentDto>> Approve(int id, CancellationToken cancellationToken)
        => Ok(await appointmentService.ApproveAsync(id, CurrentUserContext, cancellationToken));

    // Danışman/Admin tarafından randevuyu reddeder.
    // İsteğe bağlı red nedeni request body üzerinden alınır.
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Danisman)]
    [HttpPatch("{id:int}/reject")]
    public async Task<ActionResult<AppointmentDto>> Reject(int id, AppointmentDecisionRequest request, CancellationToken cancellationToken)
        => Ok(await appointmentService.RejectAsync(id, CurrentUserContext, request.Reason, cancellationToken));

    // Randevu iptal işlemini yapar.
    // Müşteri sadece kendi bekleyen randevusunu iptal edebilir.
    [HttpPatch("{id:int}/cancel")]
    public async Task<ActionResult<AppointmentDto>> Cancel(int id, CancellationToken cancellationToken)
        => Ok(await appointmentService.CancelAsync(id, CurrentUserContext, cancellationToken));
}
