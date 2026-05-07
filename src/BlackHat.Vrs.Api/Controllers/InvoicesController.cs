using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlackHat.Vrs.Api.Controllers;

// InvoicesController, fatura listeleme, detay görüntüleme ve fatura oluşturma API endpointlerini sağlar.
// Müşteri veri izolasyonu ve fatura kilitleme kuralları InvoiceService içinde uygulanır.
[Authorize]
[Route("api/invoices")]
public sealed class InvoicesController(IInvoiceService invoiceService) : VrsControllerBase
{
    // Kullanıcının görebileceği faturaları listeler.
    // Müşteri kendi faturalarını, Danışman/Admin tüm faturaları alır.
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<InvoiceDto>>> Get(CancellationToken cancellationToken)
        => Ok(await invoiceService.GetInvoicesAsync(CurrentUserContext, cancellationToken));

    // Belirli fatura detayını döndürür.
    // Hizmet ve parça kalemleri response içinde yer alır.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<InvoiceDto>> GetById(int id, CancellationToken cancellationToken)
        => Ok(await invoiceService.GetByIdAsync(id, CurrentUserContext, cancellationToken));

    // Tamamlanmış iş emrinden fatura üretir.
    // Sadece Danışman/Admin rolleri tarafından kullanılabilir.
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Danisman)]
    [HttpPost("generate/{workOrderId:int}")]
    public async Task<ActionResult<InvoiceDto>> Generate(int workOrderId, CancellationToken cancellationToken)
        => Ok(await invoiceService.GenerateAsync(workOrderId, CurrentUserContext, cancellationToken));

    // İş emrine bağlı faturayı döndürür.
    // İş emri detayından fatura sorgulama senaryolarında kullanılır.
    [HttpGet("workorder/{workOrderId:int}")]
    public async Task<ActionResult<InvoiceDto>> GetByWorkOrder(int workOrderId, CancellationToken cancellationToken)
        => Ok(await invoiceService.GetByWorkOrderIdAsync(workOrderId, CurrentUserContext, cancellationToken));
}
