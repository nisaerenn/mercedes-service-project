namespace BlackHat.Vrs.Domain;

// RoleNames, sistemde kullanılan sabit rol adlarını merkezi olarak tutar.
// Controller authorization ve servis rol kontrollerinde string tekrarını azaltır.
public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Danisman = "Danisman";
    public const string Usta = "Usta";
    public const string Musteri = "Musteri";
}

// ServiceRules, randevu saatleri, VIN uzunluğu ve aktif iş emri durumları gibi temel iş kurallarını içerir.
// Servis katmanındaki doğrulama ve uygunluk kontrollerinde kullanılır.
public static class ServiceRules
{
    public static readonly TimeOnly[] AppointmentSlots =
    [
        new(9, 0),
        new(10, 0),
        new(11, 0),
        new(13, 0),
        new(14, 0),
        new(15, 0),
        new(16, 0)
    ];

    public const int AppointmentSlotCapacity = 1;
    public const int VinLength = 17;

    public static readonly WorkOrderStatus[] ActiveTechnicianStatuses =
    [
        WorkOrderStatus.UstaAtandi,
        WorkOrderStatus.Islemde,
        WorkOrderStatus.ParcaBekliyor
    ];
}

// AppointmentStatus, randevunun yaşam döngüsündeki durumlarını temsil eder.
// Randevu oluşturma, onay, iptal ve iş emrine dönüşüm akışlarında kullanılır.
public enum AppointmentStatus
{
    Beklemede = 1,
    Onaylandi = 2,
    Reddedildi = 3,
    Iptal = 4,
    IsEmrineDonustu = 5,
    Tamamlandi = 6
}

// WorkOrderStatus, iş emrinin operasyonel durumlarını temsil eder.
// Usta atama, işlem, tamamlama, faturalama ve kapatma akışlarında kullanılır.
public enum WorkOrderStatus
{
    Acildi = 1,
    UstaAtandi = 2,
    Islemde = 3,
    ParcaBekliyor = 4,
    Tamamlandi = 5,
    Faturalandi = 6,
    Kapatildi = 7
}

// ProcurementRequestStatus, yetersiz stok durumunda açılan tedarik talebinin durumunu belirtir.
// Parça kullanımı ve stok yönetimi süreçlerinde kullanılır.
public enum ProcurementRequestStatus
{
    Beklemede = 1,
    SiparisVerildi = 2,
    Tamamlandi = 3,
    Iptal = 4
}

// Role entity'si sistemdeki yetki rollerini temsil eder.
// Kullanıcı kayıtları ve role-based authorization kontrolleri bu tabloya bağlıdır.
public sealed class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public ICollection<User> Users { get; set; } = new List<User>();
}

// User entity'si sisteme giriş yapabilen kullanıcıları temsil eder.
// Admin, Danışman, Usta ve Müşteri hesapları bu model üzerinden yönetilir.
public sealed class User
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string FullName => $"{FirstName} {LastName}".Trim();

    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
}

// Vehicle entity'si müşterilere ait araç kayıtlarını temsil eder.
// Araç listeleme, randevu oluşturma ve aktif/pasif yönetiminde kullanılır.
public sealed class Vehicle
{
    public string Vin { get; set; } = string.Empty;
    public string Plate { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int ModelYear { get; set; }
    public int CustomerId { get; set; }
    public User Customer { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

// VehicleModel entity'si dropdown içinde gösterilen Mercedes araç modellerini temsil eder.
// Customer/vehicles araç ekleme formunda aktif modellerin listelenmesi için kullanılır.
public sealed class VehicleModel
{
    public int Id { get; set; }
    public string Brand { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}

// Appointment entity'si müşterilerin servis randevu taleplerini temsil eder.
// Slot doluluk, onay/red ve iş emrine dönüştürme akışlarında kullanılır.
public sealed class Appointment
{
    public int Id { get; set; }
    public string VehicleVin { get; set; } = string.Empty;
    public Vehicle Vehicle { get; set; } = null!;
    public int CustomerId { get; set; }
    public User Customer { get; set; } = null!;
    public DateOnly AppointmentDate { get; set; }
    public TimeOnly AppointmentTime { get; set; }
    public string? Description { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Beklemede;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public WorkOrder? WorkOrder { get; set; }
}

// WorkOrder entity'si onaylı randevudan oluşturulan servis iş emrini temsil eder.
// Danışman atama, usta işlem, parça/hizmet ve fatura süreçlerinin merkezindedir.
public sealed class WorkOrder
{
    public int Id { get; set; }
    public string WorkOrderNo { get; set; } = string.Empty;
    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;
    public int AdvisorId { get; set; }
    public User Advisor { get; set; } = null!;
    public int? TechnicianId { get; set; }
    public User? Technician { get; set; }
    public WorkOrderStatus Status { get; set; } = WorkOrderStatus.Acildi;
    public string? FaultDescription { get; set; }
    public string? TechnicalNotes { get; set; }
    public decimal LaborTotal { get; set; }
    public decimal PartsTotal { get; set; }
    public decimal TotalAmount { get; set; }
    public bool IsLocked { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public DateTime? ClosedAt { get; set; }

    public ICollection<WorkOrderService> Services { get; set; } = new List<WorkOrderService>();
    public ICollection<PartUsage> PartUsages { get; set; } = new List<PartUsage>();
    public Invoice? Invoice { get; set; }
}

// Service entity'si iş emirlerine eklenebilen servis/hizmet katalog kalemlerini temsil eder.
// İşçilik fiyatlandırması ve hizmet seçimi bu model üzerinden yapılır.
public sealed class Service
{
    public int Id { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal BasePrice { get; set; }
    public int EstimatedMinutes { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<WorkOrderService> WorkOrderServices { get; set; } = new List<WorkOrderService>();
}

// WorkOrderService entity'si iş emrine eklenen hizmet detay satırını temsil eder.
// Hizmet fiyatı ekleme anında kopyalanır ve işçilik toplamına dahil edilir.
public sealed class WorkOrderService
{
    public int Id { get; set; }
    public int WorkOrderId { get; set; }
    public WorkOrder WorkOrder { get; set; } = null!;
    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// SparePart entity'si stokta tutulan yedek parça kayıtlarını temsil eder.
// Stok yönetimi, kritik stok uyarıları ve parça kullanımı işlemlerinde kullanılır.
public sealed class SparePart
{
    public int Id { get; set; }
    public string PartName { get; set; } = string.Empty;
    public string? PartCode { get; set; }
    public int StockQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public int CriticalThreshold { get; set; } = 5;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsCriticalStock => StockQuantity < 5 || StockQuantity < CriticalThreshold;

    public ICollection<PartUsage> PartUsages { get; set; } = new List<PartUsage>();
}

// PartUsage entity'si bir iş emrinde kullanılan yedek parça satırını temsil eder.
// Stok düşümü ve parça toplamı hesaplama işlemlerinde kullanılır.
public sealed class PartUsage
{
    public int Id { get; set; }
    public int WorkOrderId { get; set; }
    public WorkOrder WorkOrder { get; set; } = null!;
    public int SparePartId { get; set; }
    public SparePart SparePart { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int UsedByTechnicianId { get; set; }
    public User UsedByTechnician { get; set; } = null!;
}

// Invoice entity'si tamamlanmış iş emirlerinden üretilen faturaları temsil eder.
// KDV, genel toplam ve iş emri kilitleme bilgileri bu kayıt üzerinden yönetilir.
public sealed class Invoice
{
    public int Id { get; set; }
    public string InvoiceNo { get; set; } = string.Empty;
    public int WorkOrderId { get; set; }
    public WorkOrder WorkOrder { get; set; } = null!;
    public DateTime IssueDate { get; set; } = DateTime.UtcNow;
    public decimal SubTotal { get; set; }
    public decimal VatRate { get; set; } = 20m;
    public decimal VatAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public bool IsFinalized { get; set; } = true;
    public int CreatedByAdvisorId { get; set; }
    public User CreatedByAdvisor { get; set; } = null!;
}

// ProcurementRequest entity'si stok yetersizliğinde açılan tedarik talebini temsil eder.
// Usta parça kullanımı sırasında isteğe bağlı olarak oluşturulur.
public sealed class ProcurementRequest
{
    public int Id { get; set; }
    public int SparePartId { get; set; }
    public SparePart SparePart { get; set; } = null!;
    public int? WorkOrderId { get; set; }
    public WorkOrder? WorkOrder { get; set; }
    public int RequestedQuantity { get; set; }
    public ProcurementRequestStatus Status { get; set; } = ProcurementRequestStatus.Beklemede;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedByUserId { get; set; }
    public User CreatedByUser { get; set; } = null!;
}
