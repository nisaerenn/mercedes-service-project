using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Api.Controllers;

// SparePartsController, yedek parça arama, kritik stok ve stok yönetimi API endpointlerini sağlar.
// Usta arama yapabilir, stok değiştirme işlemleri Admin rolüyle sınırlandırılır.
[Authorize(Roles = RoleNames.Admin + "," + RoleNames.Danisman + "," + RoleNames.Usta)]
[Route("api/spareparts")]
public sealed class SparePartsController(ISparePartService sparePartService) : VrsControllerBase
{
    // Yedek parçaları arama ve aktiflik filtresiyle listeler.
    // Admin stok ekranı ve API istemcileri için genel liste endpointidir.
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SparePartDto>>> Get([FromQuery] string? keyword, [FromQuery] bool includeInactive, CancellationToken cancellationToken)
        => Ok(await sparePartService.GetSparePartsAsync(keyword, includeInactive, cancellationToken));

    // Kritik stok seviyesindeki parçaları döndürür.
    // Dashboard ve stok uyarı senaryolarında kullanılır.
    [HttpGet("critical")]
    public async Task<ActionResult<IReadOnlyList<SparePartDto>>> Critical(CancellationToken cancellationToken)
        => Ok(await sparePartService.GetCriticalAsync(cancellationToken));

    // Usta ve danışmanların parça adı veya koduyla arama yapmasını sağlar.
    // İş emrine parça ekleme akışında kullanılır.
    [HttpGet("search")]
    public async Task<ActionResult<IReadOnlyList<SparePartDto>>> Search([FromQuery] string? keyword, CancellationToken cancellationToken)
        => Ok(await sparePartService.GetSparePartsAsync(keyword, false, cancellationToken));

    // Admin rolüyle yeni yedek parça oluşturur.
    // Parça adı, kod, stok ve fiyat validasyonları servis katmanındadır.
    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    public async Task<ActionResult<SparePartDto>> Create(UpsertSparePartRequest request, CancellationToken cancellationToken)
        => Ok(await sparePartService.CreateAsync(request, cancellationToken));

    // Admin rolüyle mevcut yedek parçayı günceller.
    // Düzenlenebilir stok, fiyat ve eşik bilgilerini request modelinden alır.
    [Authorize(Roles = RoleNames.Admin)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<SparePartDto>> Update(int id, UpsertSparePartRequest request, CancellationToken cancellationToken)
        => Ok(await sparePartService.UpdateAsync(id, request, cancellationToken));

    // Admin rolüyle stok miktarını artırır.
    // Negatif veya sıfır miktar servis katmanında reddedilir.
    [Authorize(Roles = RoleNames.Admin)]
    [HttpPatch("{id:int}/increase-stock")]
    public async Task<ActionResult<SparePartDto>> IncreaseStock(int id, IncreaseStockRequest request, CancellationToken cancellationToken)
        => Ok(await sparePartService.IncreaseStockAsync(id, request.Quantity, cancellationToken));

    // Admin rolüyle yedek parçayı pasif hale getirir.
    // Fiziksel silme yerine soft delete yaklaşımı kullanılır.
    [Authorize(Roles = RoleNames.Admin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await sparePartService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
