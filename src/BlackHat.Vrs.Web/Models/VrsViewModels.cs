using System.ComponentModel.DataAnnotations;
using BlackHat.Vrs.Application;

namespace BlackHat.Vrs.Web.Models;

// LoginViewModel, MVC login formundan gelen e-posta ve şifre bilgisini taşır.
// AuthController Login POST actionında model validation için kullanılır.
public sealed class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}

// RegisterViewModel, müşteri kayıt ekranındaki form alanlarını temsil eder.
// AuthController Register POST actionında yeni Musteri hesabı oluşturmak için kullanılır.
public sealed class RegisterViewModel
{
    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(6), DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }
}

// VehicleFormViewModel, customer/vehicles araç ekleme formundaki alanları temsil eder.
// VIN, plaka, model ve model yılı validation kurallarını UI katmanında taşır.
public sealed class VehicleFormViewModel
{
    [Required, StringLength(17, MinimumLength = 17)]
    public string Vin { get; set; } = string.Empty;

    [Required]
    public string Plate { get; set; } = string.Empty;

    [Required]
    public string Model { get; set; } = string.Empty;

    [Range(1990, 2100)]
    public int ModelYear { get; set; } = DateTime.UtcNow.Year;
}

// CustomerVehiclesPageViewModel, customer/vehicles sayfasının liste ve dropdown verilerini birleştirir.
// Araç listesiyle aktif Mercedes model listesini aynı view'e taşır.
public sealed class CustomerVehiclesPageViewModel
{
    public IReadOnlyList<VehicleDto> Vehicles { get; set; } = Array.Empty<VehicleDto>();
    public IReadOnlyList<VehicleModelDto> VehicleModels { get; set; } = Array.Empty<VehicleModelDto>();
    public VehicleFormViewModel Form { get; set; } = new();
}

// AppointmentFormViewModel, müşteri randevu oluşturma formundaki alanları temsil eder.
// Araç VIN, tarih, saat ve açıklama bilgisi controller'a bu modelle gelir.
public sealed class AppointmentFormViewModel
{
    [Required, StringLength(17, MinimumLength = 17)]
    public string VehicleVin { get; set; } = string.Empty;

    public DateOnly AppointmentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
    public TimeOnly AppointmentTime { get; set; } = new(9, 0);
    public string? Description { get; set; }
}

// CustomerAppointmentPageViewModel, müşteri randevu sayfası için araç ve randevu listelerini taşır.
// Appointment oluşturma formu ve mevcut randevu tablosu aynı modelden beslenir.
public sealed class CustomerAppointmentPageViewModel
{
    public IReadOnlyList<VehicleDto> Vehicles { get; set; } = Array.Empty<VehicleDto>();
    public IReadOnlyList<AppointmentDto> Appointments { get; set; } = Array.Empty<AppointmentDto>();
    public AppointmentFormViewModel Form { get; set; } = new();
}

// AdminDashboardPageViewModel, admin dashboard view'ine gönderilen rapor verisini sarmalar.
// Dashboard.cshtml içinde metrik kartları ve grafikler bu modelle oluşturulur.
public sealed class AdminDashboardPageViewModel
{
    public DashboardDto Dashboard { get; set; } = null!;
}
