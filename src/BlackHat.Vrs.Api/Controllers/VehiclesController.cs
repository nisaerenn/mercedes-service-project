using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Api.Controllers;

// VehiclesController, araç kayıtlarının API üzerinden listelenmesi ve yönetilmesini sağlar.
// Müşteri sahiplik sınırları, Admin/Danışman genel erişimi servis katmanında uygulanır.
[Authorize(Roles = $"{RoleNames.Musteri},{RoleNames.Admin},{RoleNames.Danisman}")]
[Route("api/vehicles")]
public sealed class VehiclesController(IVehicleService vehicleService) : VrsControllerBase
{
    // Rol bazlı araç listesini döndürür.
    // Müşteri yalnızca kendi araçlarını, Admin/Danışman tüm araçları alır.
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<VehicleDto>>> Get(CancellationToken cancellationToken)
        => Ok(await vehicleService.GetVehiclesAsync(CurrentUserContext, cancellationToken));

    // VIN değerine göre tek araç detayını döndürür.
    // Sahiplik veya rol kontrolü servis katmanında yapılır.
    [HttpGet("{vin}")]
    public async Task<ActionResult<VehicleDto>> GetByVin(string vin, CancellationToken cancellationToken)
        => Ok(await vehicleService.GetByVinAsync(vin, CurrentUserContext, cancellationToken));

    // Yeni araç kaydı oluşturur.
    // VIN, plaka, model ve müşteri sahipliği kuralları servis katmanında doğrulanır.
    [HttpPost]
    public async Task<ActionResult<VehicleDto>> Create(CreateVehicleRequest request, CancellationToken cancellationToken)
        => Ok(await vehicleService.CreateAsync(request, CurrentUserContext, cancellationToken));

    // Mevcut araç bilgisini günceller.
    // Aktiflik, model ve plaka değişiklikleri için validation uygulanır.
    [HttpPut("{vin}")]
    public async Task<ActionResult<VehicleDto>> Update(string vin, UpdateVehicleRequest request, CancellationToken cancellationToken)
        => Ok(await vehicleService.UpdateAsync(vin, request, CurrentUserContext, cancellationToken));

    // Aracı soft delete mantığıyla pasif hale getirir.
    // Geriye dönük API uyumluluğu için DELETE route'u korunur.
    [HttpDelete("{vin}")]
    public async Task<IActionResult> Delete(string vin, CancellationToken cancellationToken)
    {
        await vehicleService.DeleteAsync(vin, CurrentUserContext, cancellationToken);
        return NoContent();
    }

    // Pasif aracı tekrar aktif hale getirir.
    // Müşteri sadece kendi aracını aktifleştirebilir.
    [HttpPatch("{vin}/activate")]
    public async Task<IActionResult> Activate(string vin, CancellationToken cancellationToken)
    {
        await vehicleService.SetActiveAsync(vin, true, CurrentUserContext, cancellationToken);
        return NoContent();
    }

    // Aktif aracı pasif hale getirir.
    // Yetki ve sahiplik kontrolünden sonra IsActive alanını günceller.
    [HttpPatch("{vin}/deactivate")]
    public async Task<IActionResult> Deactivate(string vin, CancellationToken cancellationToken)
    {
        await vehicleService.SetActiveAsync(vin, false, CurrentUserContext, cancellationToken);
        return NoContent();
    }
}
