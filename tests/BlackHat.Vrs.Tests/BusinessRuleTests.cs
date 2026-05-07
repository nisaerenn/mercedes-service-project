using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using BlackHat.Vrs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BlackHat.Vrs.Tests;

// BusinessRuleTests, servis katmanındaki kritik iş kurallarını otomatik olarak doğrular.
// Araç sahipliği, randevu slotu, stok, fatura ve iş emri kilidi senaryolarını kapsar.
public sealed class BusinessRuleTests
{
    [Fact]
    // VIN uzunluğunun tam 17 karakter olma kuralını test eder.
    // VehicleService araç oluşturma validasyonunun çalıştığını doğrular.
    public async Task Vin_must_be_exactly_17_characters()
    {
        await using var db = CreateDb();
        await SeedAsync(db);
        var service = new VehicleService(db);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CreateAsync(new CreateVehicleRequest("SHORTVIN", "34 TST 001", "C-Class", 2022, null), Customer1));
    }

    [Fact]
    // Müşterinin başka müşteriye ait aracı görüntüleyemediğini doğrular.
    // VehicleService sahiplik kontrolünün ForbiddenException ürettiğini test eder.
    public async Task Customer_cannot_access_another_customers_vehicle()
    {
        await using var db = CreateDb();
        await SeedAsync(db);
        var service = new VehicleService(db);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetByVinAsync(Vin2, Customer1));
    }

    [Fact]
    // Müşterinin kendi aracını pasifleştirip tekrar aktifleştirebildiğini test eder.
    // customer/vehicles sayfasındaki butonların kullandığı servis metodunu doğrular.
    public async Task Customer_can_deactivate_and_activate_own_vehicle()
    {
        await using var db = CreateDb();
        await SeedAsync(db);
        var service = new VehicleService(db);

        await service.SetActiveAsync(Vin1, false, Customer1);
        Assert.False((await db.Vehicles.FindAsync(Vin1))!.IsActive);

        await service.SetActiveAsync(Vin1, true, Customer1);
        Assert.True((await db.Vehicles.FindAsync(Vin1))!.IsActive);
    }

    [Fact]
    // Müşterinin başka kullanıcıya ait aracın aktiflik durumunu değiştiremediğini doğrular.
    // Araç sahipliği kontrolünün pasifleştirme/aktifleştirme için de geçerli olduğunu test eder.
    public async Task Customer_cannot_toggle_another_customers_vehicle()
    {
        await using var db = CreateDb();
        await SeedAsync(db);
        var service = new VehicleService(db);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.SetActiveAsync(Vin2, false, Customer1));
    }

    [Fact]
    // Bir ustaya ikinci aktif iş emri atanamayacağını test eder.
    // BR-01 teknisyen aktif iş emri kuralını doğrular.
    public async Task Technician_cannot_have_two_active_work_orders()
    {
        await using var db = CreateDb();
        await SeedAsync(db);
        var service = new WorkOrderWorkflowService(db);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.AssignTechnicianAsync(2, Technician1.Id, Advisor));
    }

    [Fact]
    // Stoktan fazla parça kullanımının stok miktarını negatife düşürmediğini test eder.
    // Parça kullanım servisindeki stok kontrolünü doğrular.
    public async Task Stock_cannot_go_negative()
    {
        await using var db = CreateDb();
        await SeedAsync(db);
        var service = new WorkOrderWorkflowService(db);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.AddPartAsync(1, new AddPartUsageRequest(1, 99), Technician1));

        Assert.Equal(4, (await db.SpareParts.FindAsync(1))!.StockQuantity);
    }

    [Fact]
    // Geçerli parça kullanımında stok miktarının azaldığını doğrular.
    // Transaction içindeki stok düşümü ve kullanım kaydı akışını test eder.
    public async Task Adding_part_usage_decreases_stock()
    {
        await using var db = CreateDb();
        await SeedAsync(db);
        var service = new WorkOrderWorkflowService(db);

        await service.AddPartAsync(1, new AddPartUsageRequest(2, 2), Technician1);

        Assert.Equal(23, (await db.SpareParts.FindAsync(2))!.StockQuantity);
    }

    [Fact]
    // Kritik stok eşiğinin altındaki parçaların raporlandığını test eder.
    // SparePartService kritik stok sorgusunun doğru çalıştığını doğrular.
    public async Task Critical_stock_is_detected_below_threshold()
    {
        await using var db = CreateDb();
        await SeedAsync(db);
        var service = new SparePartService(db);

        var critical = await service.GetCriticalAsync();

        Assert.Contains(critical, x => x.PartName == "Fren Balatasi On");
    }

    [Fact]
    // Tamamlanmış iş emrinden fatura oluşturulabildiğini test eder.
    // InvoiceService KDV ve toplam hesaplama akışını doğrular.
    public async Task Completed_work_order_can_generate_invoice()
    {
        await using var db = CreateDb();
        await SeedAsync(db);
        var invoiceService = new InvoiceService(db);

        var invoice = await invoiceService.GenerateAsync(3, Advisor);

        Assert.True(invoice.GrandTotal > invoice.SubTotal);
    }

    [Fact]
    // Fatura kesildikten sonra iş emrinin kilitlendiğini test eder.
    // Geriye dönük değişiklik yasağı için temel kilit kuralını doğrular.
    public async Task Finalized_invoice_locks_work_order()
    {
        await using var db = CreateDb();
        await SeedAsync(db);
        var invoiceService = new InvoiceService(db);

        await invoiceService.GenerateAsync(3, Advisor);

        Assert.True((await db.WorkOrders.FindAsync(3))!.IsLocked);
    }

    [Fact]
    // Kilitlenmiş iş emrine yeni hizmet eklenemeyeceğini test eder.
    // Faturalandırılmış iş emri üzerinde değişiklik engelini doğrular.
    public async Task Locked_work_order_cannot_be_modified()
    {
        await using var db = CreateDb();
        await SeedAsync(db);
        var invoiceService = new InvoiceService(db);
        var workOrderService = new WorkOrderWorkflowService(db);

        await invoiceService.GenerateAsync(3, Advisor);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            workOrderService.AddServiceAsync(3, new AddWorkOrderServiceRequest(1, 1), Advisor));
    }

    [Fact]
    // Aynı tarih ve saat için kapasite/benzersizlik kuralının çalıştığını test eder.
    // AppointmentService slot doluluk kontrolünü doğrular.
    public async Task Appointment_slot_capacity_cannot_be_exceeded()
    {
        await using var db = CreateDb();
        await SeedAsync(db);
        var service = new AppointmentService(db);
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(5));
        var time = new TimeOnly(9, 0);

        db.Appointments.AddRange(
            new Appointment { Id = 20, CustomerId = 4, VehicleVin = Vin2, AppointmentDate = date, AppointmentTime = time, Status = AppointmentStatus.Beklemede },
            new Appointment { Id = 21, CustomerId = 5, VehicleVin = Vin3, AppointmentDate = date, AppointmentTime = time, Status = AppointmentStatus.Beklemede },
            new Appointment { Id = 22, CustomerId = 5, VehicleVin = Vin4, AppointmentDate = date, AppointmentTime = time, Status = AppointmentStatus.Beklemede });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CreateAsync(new CreateAppointmentRequest(Vin1, date, time, "Capacity test"), Customer1));
    }

    [Fact]
    // Bekleyen randevu onaylanırken slot kontrolünün aynı randevuyu çakışma saymadığını doğrular.
    public async Task Pending_appointment_can_be_approved_without_self_conflict()
    {
        await using var db = CreateDb();
        await SeedAsync(db);
        var service = new AppointmentService(db);
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(4));
        var time = new TimeOnly(14, 0);

        db.Appointments.Add(new Appointment { Id = 30, CustomerId = 4, VehicleVin = Vin1, AppointmentDate = date, AppointmentTime = time, Status = AppointmentStatus.Beklemede });
        await db.SaveChangesAsync();

        var appointment = await service.ApproveAsync(30, Advisor);

        Assert.Equal(AppointmentStatus.Onaylandi, appointment.Status);
    }

    private static readonly CurrentUserContext Admin = new(1, "admin@blackhat.local", RoleNames.Admin);
    private static readonly CurrentUserContext Advisor = new(2, "danisman@blackhat.local", RoleNames.Danisman);
    private static readonly CurrentUserContext Technician1 = new(3, "usta1@blackhat.local", RoleNames.Usta);
    private static readonly CurrentUserContext Customer1 = new(4, "musteri1@blackhat.local", RoleNames.Musteri);

    private const string Vin1 = "W1KZF8DB1MA123456";
    private const string Vin2 = "W1K2130421A654321";
    private const string Vin3 = "W1K2050421A111111";
    private const string Vin4 = "W1K2220421A222222";

    // Her test için izole EF InMemory veritabanı oluşturur.
    // Testlerin birbirinin verisini etkilemesini engeller.
    private static VrsDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<VrsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new VrsDbContext(options);
    }

    // İş kuralı testleri için gerekli minimum rol, kullanıcı, araç ve iş emri verisini hazırlar.
    // Servis metotlarının gerçekçi veriyle çalışmasını sağlar.
    private static async Task SeedAsync(VrsDbContext db)
    {
        db.Roles.AddRange(
            new Role { Id = 1, Name = RoleNames.Admin },
            new Role { Id = 2, Name = RoleNames.Danisman },
            new Role { Id = 3, Name = RoleNames.Usta },
            new Role { Id = 4, Name = RoleNames.Musteri });
        db.Users.AddRange(
            new User { Id = 1, FirstName = "Admin", LastName = "User", Email = Admin.Email, PasswordHash = "x", RoleId = 1, IsActive = true },
            new User { Id = 2, FirstName = "Advisor", LastName = "User", Email = Advisor.Email, PasswordHash = "x", RoleId = 2, IsActive = true },
            new User { Id = 3, FirstName = "Tech", LastName = "One", Email = Technician1.Email, PasswordHash = "x", RoleId = 3, IsActive = true },
            new User { Id = 4, FirstName = "Customer", LastName = "One", Email = Customer1.Email, PasswordHash = "x", RoleId = 4, IsActive = true },
            new User { Id = 5, FirstName = "Customer", LastName = "Two", Email = "musteri2@blackhat.local", PasswordHash = "x", RoleId = 4, IsActive = true });
        db.Vehicles.AddRange(
            new Vehicle { Vin = Vin1, Plate = "34 TST 001", Model = "E-Class", ModelYear = 2021, CustomerId = 4, IsActive = true },
            new Vehicle { Vin = Vin2, Plate = "34 TST 002", Model = "C-Class", ModelYear = 2022, CustomerId = 5, IsActive = true },
            new Vehicle { Vin = Vin3, Plate = "34 TST 003", Model = "A-Class", ModelYear = 2020, CustomerId = 5, IsActive = true },
            new Vehicle { Vin = Vin4, Plate = "34 TST 004", Model = "S-Class", ModelYear = 2023, CustomerId = 5, IsActive = true });
        db.VehicleModels.AddRange(
            new VehicleModel { Id = 1, Brand = "Mercedes-Benz", ModelName = "C-Class", IsActive = true, CreatedDate = DateTime.UtcNow },
            new VehicleModel { Id = 2, Brand = "Mercedes-Benz", ModelName = "E-Class", IsActive = true, CreatedDate = DateTime.UtcNow },
            new VehicleModel { Id = 3, Brand = "Mercedes-Benz", ModelName = "A-Class", IsActive = true, CreatedDate = DateTime.UtcNow },
            new VehicleModel { Id = 4, Brand = "Mercedes-Benz", ModelName = "S-Class", IsActive = true, CreatedDate = DateTime.UtcNow });
        db.Services.AddRange(
            new Service { Id = 1, ServiceName = "Periyodik Bakim", BasePrice = 4500m, EstimatedMinutes = 180, IsActive = true },
            new Service { Id = 2, ServiceName = "Yag Degisimi", BasePrice = 2500m, EstimatedMinutes = 60, IsActive = true });
        db.SpareParts.AddRange(
            new SparePart { Id = 1, PartName = "Fren Balatasi On", StockQuantity = 4, UnitPrice = 2200m, CriticalThreshold = 5, IsActive = true },
            new SparePart { Id = 2, PartName = "Yag Filtresi", StockQuantity = 25, UnitPrice = 450m, CriticalThreshold = 5, IsActive = true });
        db.Appointments.AddRange(
            new Appointment { Id = 1, CustomerId = 4, VehicleVin = Vin1, AppointmentDate = DateOnly.FromDateTime(DateTime.Today), AppointmentTime = new TimeOnly(10, 0), Status = AppointmentStatus.IsEmrineDonustu },
            new Appointment { Id = 2, CustomerId = 4, VehicleVin = Vin1, AppointmentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1)), AppointmentTime = new TimeOnly(11, 0), Status = AppointmentStatus.IsEmrineDonustu },
            new Appointment { Id = 3, CustomerId = 4, VehicleVin = Vin1, AppointmentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-1)), AppointmentTime = new TimeOnly(13, 0), Status = AppointmentStatus.Tamamlandi });
        db.WorkOrders.AddRange(
            new WorkOrder { Id = 1, WorkOrderNo = "VRS-2026-0001", AppointmentId = 1, AdvisorId = 2, TechnicianId = 3, Status = WorkOrderStatus.Islemde, CreatedAt = DateTime.UtcNow },
            new WorkOrder { Id = 2, WorkOrderNo = "VRS-2026-0002", AppointmentId = 2, AdvisorId = 2, Status = WorkOrderStatus.Acildi, CreatedAt = DateTime.UtcNow },
            new WorkOrder { Id = 3, WorkOrderNo = "VRS-2026-0003", AppointmentId = 3, AdvisorId = 2, TechnicianId = 3, Status = WorkOrderStatus.Tamamlandi, LaborTotal = 4500m, PartsTotal = 450m, TotalAmount = 4950m, CreatedAt = DateTime.UtcNow, CompletedAt = DateTime.UtcNow });
        db.WorkOrderServices.Add(new WorkOrderService { Id = 1, WorkOrderId = 3, ServiceId = 1, Quantity = 1, UnitPrice = 4500m, LineTotal = 4500m });
        db.PartUsages.Add(new PartUsage { Id = 1, WorkOrderId = 3, SparePartId = 2, Quantity = 1, UnitPrice = 450m, LineTotal = 450m, UsedByTechnicianId = 3 });
        await db.SaveChangesAsync();
    }
}
