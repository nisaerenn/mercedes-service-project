using System.ComponentModel.DataAnnotations;
using BlackHat.Vrs.Domain;

namespace BlackHat.Vrs.Application;

// CurrentUserContext, servis katmanına taşınan oturum kullanıcı bilgisini temsil eder.
// Rol ve sahiplik kontrolleri controllerlardan bu modelle servislere aktarılır.
public sealed record CurrentUserContext(int Id, string Email, string Role)
{
    public bool IsAdmin => Role == RoleNames.Admin;
    public bool IsAdvisor => Role == RoleNames.Danisman;
    public bool IsTechnician => Role == RoleNames.Usta;
    public bool IsCustomer => Role == RoleNames.Musteri;
    public bool IsAdminOrAdvisor => IsAdmin || IsAdvisor;
}

// ApiErrorResponse, API hata cevaplarının standart JSON gövdesini temsil eder.
// Global exception middleware ve model validation hatalarında kullanılır.
public sealed record ApiErrorResponse(bool Success, string Message, IEnumerable<string> Errors);

// AppException, uygulama seviyesindeki kontrollü hata tiplerinin temel sınıfıdır.
// Middleware bu sınıftan türeyen hataları uygun status code ile döndürür.
public abstract class AppException(string message) : Exception(message)
{
    public virtual int StatusCode => 400;
    public virtual IReadOnlyCollection<string> Errors => Array.Empty<string>();
}

// BusinessRuleException, iş kuralı ihlallerini temsil eder.
// Servis katmanı validasyonlarında kullanıcıya anlaşılır hata vermek için kullanılır.
public sealed class BusinessRuleException(string message) : AppException(message);

// NotFoundException, beklenen kayıt bulunamadığında kullanılan uygulama hatasıdır.
// API tarafında 404 cevabına çevrilir.
public sealed class NotFoundException(string message) : AppException(message)
{
    public override int StatusCode => 404;
}

// ForbiddenException, kullanıcının erişim yetkisi olmayan veri veya işlem denemelerini temsil eder.
// Sahiplik ve rol kontrollerinde 403 cevabı üretmek için kullanılır.
public sealed class ForbiddenException(string message) : AppException(message)
{
    public override int StatusCode => 403;
}

// AppValidationException, birden fazla validation hatasını birlikte taşır.
// Form ve API validasyonlarında hata listesini standart response'a ekler.
public sealed class AppValidationException(string message, IReadOnlyCollection<string> errors) : AppException(message)
{
    public override IReadOnlyCollection<string> Errors { get; } = errors;
}

// UserInfoDto, giriş yapan kullanıcının güvenli özet bilgisini temsil eder.
// Login response, cookie claim oluşturma ve /me endpointinde kullanılır.
public sealed record UserInfoDto(int Id, string FullName, string Email, string Role);
// AuthResponseDto, başarılı API giriş/kayıt cevabında dönen token ve kullanıcı özetini taşır.
// AuthController login/register endpointlerinde kullanılır.
public sealed record AuthResponseDto(string Token, DateTime ExpiresAt, UserInfoDto User);

// LoginRequest, kullanıcı giriş formu veya API login isteğini temsil eder.
// E-posta ve şifre validation kuralları bu DTO üzerinde tanımlıdır.
public sealed record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

// RegisterRequest, müşteri kayıt isteğinde gelen kullanıcı bilgilerini temsil eder.
// AuthService yeni Musteri hesabı oluştururken bu DTO'yu kullanır.
public sealed record RegisterRequest(
    [Required] string FirstName,
    [Required] string LastName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    string? PhoneNumber);

// CreateEmployeeRequest, Admin panelinden personel hesabı oluşturmak için kullanılan DTO'dur.
// Danışman, Usta veya Admin rolleriyle çalışan kaydı açılmasını sağlar.
public sealed record CreateEmployeeRequest(
    [Required] string FirstName,
    [Required] string LastName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    string? PhoneNumber,
    [Required] string Role);

// UpdateUserRequest, kullanıcı profil ve rol güncelleme verilerini taşır.
// Admin kullanıcı yönetimi API akışında kullanılır.
public sealed record UpdateUserRequest(
    [Required] string FirstName,
    [Required] string LastName,
    [EmailAddress] string Email,
    string? PhoneNumber,
    string? Role);

// UserDto, kullanıcı listesinin dış katmanlara dönen güvenli temsilidir.
// PasswordHash alanını dışarı çıkarmadan admin ekranı ve API için veri sağlar.
public sealed record UserDto(
    int Id,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Role,
    bool IsActive,
    DateTime CreatedAt);

// RoleDto, sistem rollerinin id ve ad bilgisini taşır.
// Rol listesi ve personel oluşturma formu için kullanılır.
public sealed record RoleDto(int Id, string Name);

// VehicleDto, araç listeleme ve detay ekranlarında kullanılan veri modelidir.
// Müşteri araçları ve admin/danışman araç sorgularında döndürülür.
public sealed record VehicleDto(
    string Vin,
    string Plate,
    string Model,
    int ModelYear,
    int CustomerId,
    string CustomerName,
    bool IsActive,
    DateTime CreatedAt);

// VehicleModelDto, aktif Mercedes model listesini UI katmanına taşır.
// Customer/vehicles model dropdown verisi bu DTO ile hazırlanır.
public sealed record VehicleModelDto(
    int Id,
    string Brand,
    string ModelName,
    bool IsActive,
    DateTime CreatedDate);

// CreateVehicleRequest, yeni araç ekleme isteğinde gelen verileri temsil eder.
// VIN, plaka, model ve model yılı validation kurallarını içerir.
public sealed record CreateVehicleRequest(
    [Required, StringLength(17, MinimumLength = 17)] string Vin,
    [Required] string Plate,
    [Required] string Model,
    [Range(1990, 2100)] int ModelYear,
    int? CustomerId);

// UpdateVehicleRequest, araç güncelleme isteğinde gelen verileri taşır.
// Admin/Danışman veya müşteri araç düzenleme senaryolarında kullanılır.
public sealed record UpdateVehicleRequest(
    [Required] string Plate,
    [Required] string Model,
    [Range(1990, 2100)] int ModelYear,
    bool IsActive,
    int? CustomerId);

// AppointmentDto, randevu listeleme ve detay ekranlarında kullanılan veri modelidir.
// Araç plakası, müşteri adı ve randevu durumunu birlikte taşır.
public sealed record AppointmentDto(
    int Id,
    string VehicleVin,
    string Plate,
    int CustomerId,
    string CustomerName,
    DateOnly AppointmentDate,
    TimeOnly AppointmentTime,
    string? Description,
    AppointmentStatus Status,
    DateTime CreatedAt);

// CreateAppointmentRequest, müşteri randevu oluşturma formundan gelen verileri temsil eder.
// Araç VIN, tarih, saat ve açıklama bilgilerini servis katmanına taşır.
public sealed record CreateAppointmentRequest(
    [Required, StringLength(17, MinimumLength = 17)] string VehicleVin,
    DateOnly AppointmentDate,
    TimeOnly AppointmentTime,
    string? Description);

// AppointmentDecisionRequest, randevu red gibi karar işlemlerinde opsiyonel nedeni taşır.
// AppointmentsController reject endpointinde kullanılır.
public sealed record AppointmentDecisionRequest(string? Reason);

// WorkOrderDto, iş emri detaylarını hizmet ve parça kalemleriyle birlikte taşır.
// Danışman, usta ve müşteri servis geçmişi ekranlarında kullanılır.
public sealed record WorkOrderDto(
    int Id,
    string WorkOrderNo,
    int AppointmentId,
    string VehicleVin,
    string Plate,
    string VehicleModel,
    int CustomerId,
    string CustomerName,
    int AdvisorId,
    string AdvisorName,
    int? TechnicianId,
    string? TechnicianName,
    WorkOrderStatus Status,
    string? FaultDescription,
    string? TechnicalNotes,
    decimal LaborTotal,
    decimal PartsTotal,
    decimal TotalAmount,
    bool IsLocked,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    DateTime? ClosedAt,
    IReadOnlyList<WorkOrderServiceDto> Services,
    IReadOnlyList<PartUsageDto> Parts);

// CreateWorkOrderRequest, randevudan iş emri oluştururken arıza açıklamasını taşır.
// Danışman iş emri oluşturma formu tarafından kullanılır.
public sealed record CreateWorkOrderRequest(string? FaultDescription);
// AssignTechnicianRequest, iş emrine atanacak teknisyen id bilgisini taşır.
// API tarafında teknisyen atama endpointi için kullanılır.
public sealed record AssignTechnicianRequest(int TechnicianId);
// UpdateTechnicalNotesRequest, ustanın iş emrine yazdığı teknik notları taşır.
// Usta paneli ve API notes endpointinde kullanılır.
public sealed record UpdateTechnicalNotesRequest([Required] string TechnicalNotes);
// AddWorkOrderServiceRequest, iş emrine eklenecek hizmet ve miktar bilgisini taşır.
// Danışman hizmet ekleme akışında kullanılır.
public sealed record AddWorkOrderServiceRequest(int ServiceId, [Range(1, 100)] int Quantity);
// AddPartUsageRequest, iş emrine eklenecek yedek parça kullanım bilgisini temsil eder.
// Stok yetersizliğinde tedarik talebi açma seçeneğini de taşır.
public sealed record AddPartUsageRequest(int SparePartId, [Range(1, 1000)] int Quantity, bool CreateProcurementRequestIfInsufficient = false);

// WorkOrderServiceDto, iş emrindeki hizmet detay satırını dış katmanlara taşır.
// Fatura ve iş emri detay ekranlarında kullanılır.
public sealed record WorkOrderServiceDto(
    int Id,
    int ServiceId,
    string ServiceName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

// ServiceDto, hizmet katalog kayıtlarının liste ve seçim ekranlarındaki temsilidir.
// Admin hizmet yönetimi ve danışman iş emri hizmet seçimi için kullanılır.
public sealed record ServiceDto(
    int Id,
    string ServiceName,
    string? Description,
    decimal BasePrice,
    int EstimatedMinutes,
    bool IsActive);

// UpsertServiceRequest, hizmet ekleme ve güncelleme formlarındaki verileri taşır.
// ServiceCatalogService tarafından katalog kayıtlarını kaydetmek için kullanılır.
public sealed record UpsertServiceRequest(
    [Required] string ServiceName,
    string? Description,
    [Range(0, 999999)] decimal BasePrice,
    [Range(1, 10000)] int EstimatedMinutes,
    bool IsActive = true);

// SparePartDto, yedek parça stok kayıtlarını UI ve API katmanına taşır.
// Kritik stok bilgisi hesaplanmış alan olarak bu DTO içinde döner.
public sealed record SparePartDto(
    int Id,
    string PartName,
    string? PartCode,
    int StockQuantity,
    decimal UnitPrice,
    int CriticalThreshold,
    bool IsCriticalStock,
    bool IsActive,
    DateTime CreatedAt);

// UpsertSparePartRequest, yedek parça ekleme ve düzenleme verilerini temsil eder.
// Admin stok yönetimi formlarında validation için kullanılır.
public sealed record UpsertSparePartRequest(
    [Required] string PartName,
    [Required] string PartCode,
    [Range(0, int.MaxValue)] int StockQuantity,
    [Range(0, 999999)] decimal UnitPrice,
    [Range(1, 9999)] int CriticalThreshold,
    bool IsActive = true);

// IncreaseStockRequest, stok artırma endpointine gönderilen miktar bilgisini taşır.
// Pozitif miktar validation kuralını üzerinde barındırır.
public sealed record IncreaseStockRequest([Range(1, 100000)] int Quantity);

// PartUsageDto, iş emrinde kullanılan yedek parça satırını temsil eder.
// Usta paneli, iş emri detayları ve fatura kalemlerinde kullanılır.
public sealed record PartUsageDto(
    int Id,
    int SparePartId,
    string PartName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal,
    DateTime CreatedAt,
    int UsedByTechnicianId,
    string UsedByTechnicianName);

// InvoiceDto, fatura başlığı ve kalem detaylarını birlikte taşıyan response modelidir.
// Müşteri ve danışman fatura detay ekranlarında kullanılır.
public sealed record InvoiceDto(
    int Id,
    string InvoiceNo,
    int WorkOrderId,
    string WorkOrderNo,
    string CustomerName,
    string VehicleVin,
    string Plate,
    DateTime IssueDate,
    decimal SubTotal,
    decimal VatRate,
    decimal VatAmount,
    decimal GrandTotal,
    bool IsFinalized,
    string CreatedByAdvisorName,
    IReadOnlyList<WorkOrderServiceDto> Services,
    IReadOnlyList<PartUsageDto> Parts);

// ProcurementRequestDto, tedarik talebi kayıtlarını dış katmanlara taşır.
// Stok yetersizliği akışlarında raporlama veya görüntüleme için kullanılabilir.
public sealed record ProcurementRequestDto(
    int Id,
    int SparePartId,
    string PartName,
    int? WorkOrderId,
    int RequestedQuantity,
    ProcurementRequestStatus Status,
    DateTime CreatedAt,
    string CreatedByUserName);

// DashboardDto, admin dashboard üzerinde gösterilen metrik ve özet listeleri taşır.
// ReportService aggregate sorgularının birleşik sonucudur.
public sealed record DashboardDto(
    int TotalWorkOrdersThisMonth,
    decimal TotalRevenueThisMonth,
    int CriticalStockCount,
    int PendingAppointmentsCount,
    IReadOnlyList<MonthlyServiceVolumeDto> MonthlyServiceVolume,
    IReadOnlyList<TopUsedPartDto> TopUsedParts,
    IReadOnlyList<WorkOrderSummaryDto> RecentWorkOrders,
    IReadOnlyList<InvoiceSummaryDto> RecentInvoices);

// MonthlyServiceVolumeDto, ay bazında iş emri hacmi raporunu temsil eder.
// Dashboard grafik verisi olarak kullanılır.
public sealed record MonthlyServiceVolumeDto(int Year, int Month, int Count);
// TopUsedPartDto, en çok kullanılan yedek parça rapor satırını temsil eder.
// Admin dashboard parça kullanım tablosunda kullanılır.
public sealed record TopUsedPartDto(string PartName, int Quantity, decimal TotalAmount);
// RevenueDto, ay bazında fatura gelirlerini taşır.
// Admin gelir raporu endpointinde kullanılır.
public sealed record RevenueDto(int Year, int Month, decimal Revenue);
// TechnicianPerformanceDto, ustaların tamamladığı iş emri sayısını temsil eder.
// Admin teknisyen performans raporu için kullanılır.
public sealed record TechnicianPerformanceDto(int TechnicianId, string TechnicianName, int CompletedWorkOrders);
// WorkOrderSummaryDto, dashboard üzerindeki son iş emri özet satırını taşır.
// Admin dashboard recent work orders tablosunda kullanılır.
public sealed record WorkOrderSummaryDto(int Id, string WorkOrderNo, string CustomerName, WorkOrderStatus Status, DateTime CreatedAt, decimal TotalAmount);
// InvoiceSummaryDto, dashboard üzerindeki son fatura özet satırını taşır.
// Admin dashboard recent invoices tablosunda kullanılır.
public sealed record InvoiceSummaryDto(int Id, string InvoiceNo, string CustomerName, DateTime IssueDate, decimal GrandTotal);

// IAuthService, kimlik doğrulama servisinin uygulama katmanı sözleşmesini tanımlar.
// API ve MVC auth controllerları bu interface üzerinden çalışır.
public interface IAuthService
{
    Task<AuthResponseDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponseDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<UserInfoDto> GetMeAsync(int userId, CancellationToken cancellationToken = default);
}

// IUserService, kullanıcı ve rol yönetimi işlemlerinin servis sözleşmesini tanımlar.
// Admin paneli ve kullanıcı API endpointleri tarafından kullanılır.
public interface IUserService
{
    Task<IReadOnlyList<UserDto>> GetUsersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserDto>> GetAvailableTechniciansAsync(CancellationToken cancellationToken = default);
    Task<UserDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<UserDto> CreateEmployeeAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default);
    Task<UserDto> UpdateAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default);
}

// IVehicleService, araç yönetimi ve sahiplik kontrollerinin servis sözleşmesini tanımlar.
// Customer vehicle ekranı ve vehicle API controllerı bu interface'i kullanır.
public interface IVehicleService
{
    Task<IReadOnlyList<VehicleDto>> GetVehiclesAsync(CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<VehicleDto> GetByVinAsync(string vin, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<VehicleDto> CreateAsync(CreateVehicleRequest request, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<VehicleDto> UpdateAsync(string vin, UpdateVehicleRequest request, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task SetActiveAsync(string vin, bool isActive, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task DeleteAsync(string vin, CurrentUserContext user, CancellationToken cancellationToken = default);
}

// IVehicleModelService, aktif araç modeli listesini sağlayan servis sözleşmesidir.
// Araç ekleme dropdown verisini hazırlamak için kullanılır.
public interface IVehicleModelService
{
    Task<IReadOnlyList<VehicleModelDto>> GetActiveModelsAsync(CancellationToken cancellationToken = default);
}

// IAppointmentService, randevu oluşturma ve onay akışlarının servis sözleşmesini tanımlar.
// Customer ve Advisor controllerları bu interface üzerinden randevu işlemi yapar.
public interface IAppointmentService
{
    Task<IReadOnlyList<AppointmentDto>> GetAppointmentsAsync(CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<AppointmentDto> GetByIdAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TimeOnly>> GetAvailableSlotsAsync(DateOnly date, CancellationToken cancellationToken = default);
    Task<AppointmentDto> CreateAsync(CreateAppointmentRequest request, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<AppointmentDto> ApproveAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<AppointmentDto> RejectAsync(int id, CurrentUserContext user, string? reason = null, CancellationToken cancellationToken = default);
    Task<AppointmentDto> CancelAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default);
}

// IWorkOrderService, iş emri yaşam döngüsü işlemlerinin servis sözleşmesini tanımlar.
// Danışman ve usta panelleri bu interface üzerinden iş emri yönetir.
public interface IWorkOrderService
{
    Task<IReadOnlyList<WorkOrderDto>> GetWorkOrdersAsync(CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<WorkOrderDto> GetByIdAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<WorkOrderDto> CreateFromAppointmentAsync(int appointmentId, CreateWorkOrderRequest request, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<WorkOrderDto> AssignTechnicianAsync(int id, int technicianId, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<WorkOrderDto> StartAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<WorkOrderDto> UpdateNotesAsync(int id, UpdateTechnicalNotesRequest request, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<WorkOrderDto> AddServiceAsync(int id, AddWorkOrderServiceRequest request, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<WorkOrderDto> AddPartAsync(int id, AddPartUsageRequest request, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<WorkOrderDto> CompleteAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<WorkOrderDto> CloseAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default);
}

// IServiceCatalogService, hizmet katalog yönetiminin servis sözleşmesini tanımlar.
// Admin hizmet ekranı ve danışman iş emri hizmet seçimi için kullanılır.
public interface IServiceCatalogService
{
    Task<IReadOnlyList<ServiceDto>> GetServicesAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<ServiceDto> CreateAsync(UpsertServiceRequest request, CancellationToken cancellationToken = default);
    Task<ServiceDto> UpdateAsync(int id, UpsertServiceRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

// ISparePartService, yedek parça stok yönetimi işlemlerinin servis sözleşmesini tanımlar.
// Admin stok yönetimi ve usta parça arama akışları bu interface'i kullanır.
public interface ISparePartService
{
    Task<IReadOnlyList<SparePartDto>> GetSparePartsAsync(string? keyword = null, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<SparePartDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SparePartDto>> GetCriticalAsync(CancellationToken cancellationToken = default);
    Task<SparePartDto> CreateAsync(UpsertSparePartRequest request, CancellationToken cancellationToken = default);
    Task<SparePartDto> UpdateAsync(int id, UpsertSparePartRequest request, CancellationToken cancellationToken = default);
    Task<SparePartDto> IncreaseStockAsync(int id, int quantity, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

// IInvoiceService, fatura listeleme ve üretme işlemlerinin servis sözleşmesini tanımlar.
// Danışman fatura kesme ve müşteri fatura görüntüleme akışlarında kullanılır.
public interface IInvoiceService
{
    Task<IReadOnlyList<InvoiceDto>> GetInvoicesAsync(CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<InvoiceDto> GetByIdAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<InvoiceDto> GetByWorkOrderIdAsync(int workOrderId, CurrentUserContext user, CancellationToken cancellationToken = default);
    Task<InvoiceDto> GenerateAsync(int workOrderId, CurrentUserContext user, CancellationToken cancellationToken = default);
}

// IReportService, admin raporları ve dashboard verileri için servis sözleşmesini tanımlar.
// Aggregate sorguların dış katmana kontrollü şekilde açılmasını sağlar.
public interface IReportService
{
    Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MonthlyServiceVolumeDto>> GetMonthlyServiceVolumeAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TopUsedPartDto>> GetTopUsedPartsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RevenueDto>> GetRevenueAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TechnicianPerformanceDto>> GetTechnicianPerformanceAsync(CancellationToken cancellationToken = default);
}

// IPasswordService, parola hashleme ve doğrulama işlemlerinin soyutlamasıdır.
// Auth ve seed işlemlerinde düz şifre saklanmasını engeller.
public interface IPasswordService
{
    string HashPassword(string password);
    bool Verify(string passwordHash, string password);
}

// IJwtTokenService, kullanıcı bilgilerine göre JWT token üretme sözleşmesini tanımlar.
// API login ve register cevaplarında kullanılır.
public interface IJwtTokenService
{
    AuthResponseDto CreateToken(User user);
}

// IRepository, temel EF sorgu ve entity ekleme/güncelleme işlemleri için genel repository sözleşmesidir.
// Katmanlı mimariyi desteklemek için altyapı tarafında uygulanır.
public interface IRepository<T> where T : class
{
    IQueryable<T> Query();
    Task<T?> GetByIdAsync(object[] keyValues, CancellationToken cancellationToken = default);
    Task AddAsync(T entity, CancellationToken cancellationToken = default);
    void Update(T entity);
    void Remove(T entity);
}

// IUnitOfWork, veritabanı değişikliklerini tek noktadan kaydetme sözleşmesidir.
// Repository pattern kullanılan akışlarda SaveChanges işlemini soyutlar.
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
