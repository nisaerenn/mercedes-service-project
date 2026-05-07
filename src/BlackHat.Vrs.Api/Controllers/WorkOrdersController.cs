using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Api.Controllers;

// WorkOrdersController, iş emri oluşturma, atama, işlem, parça/hizmet ve tamamlama API akışlarını yönetir.
// Danışman/Admin ve Usta rollerinin yetki sınırları action attribute ve servis kontrolleriyle korunur.
[Authorize]
[Route("api/workorders")]
public sealed class WorkOrdersController(IWorkOrderService workOrderService) : VrsControllerBase
{
    // Kullanıcının rolüne göre erişebileceği iş emirlerini listeler.
    // Müşteri servis geçmişini, usta atanmış işlerini, yönetim tüm iş emirlerini alır.
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WorkOrderDto>>> Get(CancellationToken cancellationToken)
        => Ok(await workOrderService.GetWorkOrdersAsync(CurrentUserContext, cancellationToken));

    // Belirli iş emri detayını döndürür.
    // Hizmet ve parça detayları DTO içinde birlikte gelir.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<WorkOrderDto>> GetById(int id, CancellationToken cancellationToken)
        => Ok(await workOrderService.GetByIdAsync(id, CurrentUserContext, cancellationToken));

    // Onaylı randevudan yeni iş emri oluşturur.
    // Sadece Danışman/Admin rolleri tarafından kullanılabilir.
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Danisman)]
    [HttpPost("from-appointment/{appointmentId:int}")]
    public async Task<ActionResult<WorkOrderDto>> CreateFromAppointment(int appointmentId, CreateWorkOrderRequest request, CancellationToken cancellationToken)
        => Ok(await workOrderService.CreateFromAppointmentAsync(appointmentId, request, CurrentUserContext, cancellationToken));

    // İş emrine teknisyen atar.
    // Ustanın başka aktif iş emri olup olmadığı servis katmanında kontrol edilir.
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Danisman)]
    [HttpPatch("{id:int}/assign-technician/{technicianId:int}")]
    public async Task<ActionResult<WorkOrderDto>> AssignTechnician(int id, int technicianId, CancellationToken cancellationToken)
        => Ok(await workOrderService.AssignTechnicianAsync(id, technicianId, CurrentUserContext, cancellationToken));

    // Atanmış ustanın iş emrini başlatmasını sağlar.
    // Sadece Usta rolü ve atanmış teknisyen kuralı geçerlidir.
    [Authorize(Roles = RoleNames.Usta)]
    [HttpPatch("{id:int}/start")]
    public async Task<ActionResult<WorkOrderDto>> Start(int id, CancellationToken cancellationToken)
        => Ok(await workOrderService.StartAsync(id, CurrentUserContext, cancellationToken));

    // Ustanın teknik notları güncellemesini sağlar.
    // Kilitli iş emirlerinde değişiklik servis katmanında engellenir.
    [Authorize(Roles = RoleNames.Usta)]
    [HttpPatch("{id:int}/notes")]
    public async Task<ActionResult<WorkOrderDto>> Notes(int id, UpdateTechnicalNotesRequest request, CancellationToken cancellationToken)
        => Ok(await workOrderService.UpdateNotesAsync(id, request, CurrentUserContext, cancellationToken));

    // İş emrine hizmet kalemi ekler.
    // Danışman/Admin rolleri tarafından işçilik toplamını güncellemek için kullanılır.
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Danisman)]
    [HttpPost("{id:int}/services")]
    public async Task<ActionResult<WorkOrderDto>> AddService(int id, AddWorkOrderServiceRequest request, CancellationToken cancellationToken)
        => Ok(await workOrderService.AddServiceAsync(id, request, CurrentUserContext, cancellationToken));

    // İş emrine yedek parça kullanımı ekler.
    // Stok düşümü transaction içinde yapılır ve yetersiz stok engellenir.
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Danisman + "," + RoleNames.Usta)]
    [HttpPost("{id:int}/parts")]
    public async Task<ActionResult<WorkOrderDto>> AddPart(int id, AddPartUsageRequest request, CancellationToken cancellationToken)
        => Ok(await workOrderService.AddPartAsync(id, request, CurrentUserContext, cancellationToken));

    // Ustanın atanmış iş emrini tamamlamasını sağlar.
    // Tamamlama sonrası randevu durumu da güncellenir.
    [Authorize(Roles = RoleNames.Usta)]
    [HttpPatch("{id:int}/complete")]
    public async Task<ActionResult<WorkOrderDto>> Complete(int id, CancellationToken cancellationToken)
        => Ok(await workOrderService.CompleteAsync(id, CurrentUserContext, cancellationToken));

    // Danışman/Admin tarafından tamamlanmış iş emrini kapatır.
    // Faturalandırma öncesi manuel kapatma akışında kullanılır.
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Danisman)]
    [HttpPatch("{id:int}/close")]
    public async Task<ActionResult<WorkOrderDto>> Close(int id, CancellationToken cancellationToken)
        => Ok(await workOrderService.CloseAsync(id, CurrentUserContext, cancellationToken));
}
