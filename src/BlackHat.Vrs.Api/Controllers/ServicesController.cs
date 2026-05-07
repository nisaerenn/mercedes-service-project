using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Api.Controllers;

// ServicesController, hizmet katalog kayıtlarını API üzerinden yönetir.
// Admin/Danışman listeleyebilir, ekleme/güncelleme/pasifleştirme işlemleri bu controllerdan geçer.
[Authorize(Roles = RoleNames.Admin + "," + RoleNames.Danisman)]
[Route("api/services")]
public sealed class ServicesController(IServiceCatalogService serviceCatalogService) : VrsControllerBase
{
    // Hizmetleri aktiflik filtresiyle listeler.
    // İş emrine hizmet seçimi ve katalog yönetimi için kullanılır.
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ServiceDto>>> Get([FromQuery] bool includeInactive, CancellationToken cancellationToken)
        => Ok(await serviceCatalogService.GetServicesAsync(includeInactive, cancellationToken));

    // Yeni hizmet katalog kaydı oluşturur.
    // BasePrice ve süre bilgileri request modelinden alınır.
    [HttpPost]
    public async Task<ActionResult<ServiceDto>> Create(UpsertServiceRequest request, CancellationToken cancellationToken)
        => Ok(await serviceCatalogService.CreateAsync(request, cancellationToken));

    // Mevcut hizmet katalog kaydını günceller.
    // Admin/Danışman API istemcileri tarafından kullanılabilir.
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ServiceDto>> Update(int id, UpsertServiceRequest request, CancellationToken cancellationToken)
        => Ok(await serviceCatalogService.UpdateAsync(id, request, cancellationToken));

    // Hizmeti fiziksel silmeden pasif hale getirir.
    // Soft delete yaklaşımıyla katalog bütünlüğünü korur.
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await serviceCatalogService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
