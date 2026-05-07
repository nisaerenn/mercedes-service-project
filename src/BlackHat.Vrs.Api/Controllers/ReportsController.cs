using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Api.Controllers;

// ReportsController, yalnızca Admin rolüne açık raporlama API endpointlerini içerir.
// Dashboard, gelir, stok ve teknisyen performansı verilerini aggregate sorgularla döndürür.
[Authorize(Roles = RoleNames.Admin)]
[Route("api/reports")]
public sealed class ReportsController(IReportService reportService) : VrsControllerBase
{
    // Admin dashboard için özet metrikleri ve son kayıtları döndürür.
    // Web dashboard ve API testlerinde kullanılır.
    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardDto>> Dashboard(CancellationToken cancellationToken)
        => Ok(await reportService.GetDashboardAsync(cancellationToken));

    // Aylık servis hacmi raporunu döndürür.
    // Dashboard grafik verisi olarak kullanılır.
    [HttpGet("monthly-service-volume")]
    public async Task<ActionResult<IReadOnlyList<MonthlyServiceVolumeDto>>> MonthlyServiceVolume(CancellationToken cancellationToken)
        => Ok(await reportService.GetMonthlyServiceVolumeAsync(cancellationToken));

    // En çok kullanılan yedek parçaları listeler.
    // Stok ve operasyon raporları için kullanılır.
    [HttpGet("top-used-parts")]
    public async Task<ActionResult<IReadOnlyList<TopUsedPartDto>>> TopUsedParts(CancellationToken cancellationToken)
        => Ok(await reportService.GetTopUsedPartsAsync(cancellationToken));

    // Aylık gelir raporunu döndürür.
    // Fatura toplamları üzerinden hesaplanır.
    [HttpGet("revenue")]
    public async Task<ActionResult<IReadOnlyList<RevenueDto>>> Revenue(CancellationToken cancellationToken)
        => Ok(await reportService.GetRevenueAsync(cancellationToken));

    // Usta bazlı tamamlanan iş emri performansını döndürür.
    // Admin teknisyen performansı raporu için kullanılır.
    [HttpGet("technician-performance")]
    public async Task<ActionResult<IReadOnlyList<TechnicianPerformanceDto>>> TechnicianPerformance(CancellationToken cancellationToken)
        => Ok(await reportService.GetTechnicianPerformanceAsync(cancellationToken));
}
