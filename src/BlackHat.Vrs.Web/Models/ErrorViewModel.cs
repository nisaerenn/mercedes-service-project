namespace BlackHat.Vrs.Web.Models;

// ErrorViewModel, MVC hata sayfasında gösterilen request id bilgisini taşır.
// HomeController Error actionı tarafından Error.cshtml view'ine gönderilir.
public class ErrorViewModel
{
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
