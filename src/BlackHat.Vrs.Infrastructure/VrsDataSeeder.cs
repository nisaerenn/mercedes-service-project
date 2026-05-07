using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using Microsoft.EntityFrameworkCore;
using ServiceEntity = BlackHat.Vrs.Domain.Service;

namespace BlackHat.Vrs.Infrastructure;

// VrsDataSeeder, uygulama başlangıcında demo roller, kullanıcılar, katalog ve örnek iş akışlarını oluşturur.
// Development ortamında migration sonrası veritabanını kullanılabilir hale getirir.
public static class VrsDataSeeder
{
    // Tüm seed adımlarını doğru sırayla çalıştırır.
    // Rol, kullanıcı, araç modeli, katalog ve demo servis kayıtlarını hazırlar.
    public static async Task SeedAsync(VrsDbContext dbContext, IPasswordService passwordService, CancellationToken cancellationToken = default)
    {
        await SeedRolesAsync(dbContext, cancellationToken);
        await SeedUsersAsync(dbContext, passwordService, cancellationToken);
        await SeedVehicleModelsAsync(dbContext, cancellationToken);
        await SeedCatalogAsync(dbContext, cancellationToken);
        await SeedDemoWorkflowAsync(dbContext, cancellationToken);
    }

    // Sistemde gerekli dört rolü yoksa oluşturur.
    // Authorization ve kullanıcı seed işlemlerinin temel verisini hazırlar.
    private static async Task SeedRolesAsync(VrsDbContext dbContext, CancellationToken cancellationToken)
    {
        var roleNames = new[] { RoleNames.Admin, RoleNames.Danisman, RoleNames.Usta, RoleNames.Musteri };
        foreach (var roleName in roleNames)
        {
            if (!await dbContext.Roles.AnyAsync(x => x.Name == roleName, cancellationToken))
            {
                dbContext.Roles.Add(new Role { Name = roleName });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // Demo Admin, Danışman, Usta ve Müşteri kullanıcılarını oluşturur.
    // Parolalar PasswordService ile hashlenerek kaydedilir.
    private static async Task SeedUsersAsync(VrsDbContext dbContext, IPasswordService passwordService, CancellationToken cancellationToken)
    {
        var roles = await dbContext.Roles.ToDictionaryAsync(x => x.Name, x => x.Id, cancellationToken);

        await EnsureUserAsync("Nariman", "Hüseynov", "admin@blackhat.local", "Admin123!", RoleNames.Admin);
        await EnsureUserAsync("Eren", "Yıldız", "danisman@blackhat.local", "Danisman123!", RoleNames.Danisman);
        await EnsureUserAsync("Eren", "Kuzu", "usta1@blackhat.local", "Usta123!", RoleNames.Usta);
        await EnsureUserAsync("Yunus Emre", "Keyif", "usta2@blackhat.local", "Usta123!", RoleNames.Usta);
        await EnsureUserAsync("Fahri", "Temel", "musteri@blackhat.local", "Musteri123!", RoleNames.Musteri);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Belirli demo kullanıcısı yoksa rolüyle birlikte veritabanına ekler.
        // Seed işleminin tekrar çalışmasında duplicate kayıt oluşmasını engeller.
        async Task EnsureUserAsync(string firstName, string lastName, string email, string password, string roleName)
        {
            var normalizedEmail = email.ToLowerInvariant();
            if (await dbContext.Users.AnyAsync(x => x.Email == normalizedEmail, cancellationToken))
            {
                return;
            }

            dbContext.Users.Add(new User
            {
                FirstName = firstName,
                LastName = lastName,
                Email = normalizedEmail,
                PasswordHash = passwordService.HashPassword(password),
                RoleId = roles[roleName],
                PhoneNumber = "05550000000",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });
        }
    }

    // Araç ekleme dropdown'ında kullanılan Mercedes model listesini oluşturur.
    // Daha önce eklenmiş modeller varsa duplicate kayıt yazmaz.
    private static async Task SeedVehicleModelsAsync(VrsDbContext dbContext, CancellationToken cancellationToken)
    {
        var models = new[]
        {
            "A Serisi", "B Serisi", "C Serisi", "E Serisi", "S Serisi",
            "CLA", "CLS", "GLA", "GLB", "GLC", "GLE", "GLS", "G Serisi",
            "EQC", "EQA", "EQB", "EQE", "EQS", "Vito", "Sprinter", "V Serisi"
        };

        foreach (var model in models)
        {
            if (!await dbContext.VehicleModels.AnyAsync(x => x.Brand == "Mercedes-Benz" && x.ModelName == model, cancellationToken))
            {
                dbContext.VehicleModels.Add(new VehicleModel
                {
                    Brand = "Mercedes-Benz",
                    ModelName = model,
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }


    // Demo hizmet ve yedek parça katalog kayıtlarını oluşturur.
    // Dashboard ve iş emri akışının boş başlamamasını sağlar.
    private static async Task SeedCatalogAsync(VrsDbContext dbContext, CancellationToken cancellationToken)
    {
        if (!await dbContext.Services.AnyAsync(cancellationToken))
        {
            dbContext.Services.AddRange(
                new ServiceEntity { ServiceName = "Periyodik Bakım", Description = "Mercedes-Benz periyodik bakım paketi", BasePrice = 4500m, EstimatedMinutes = 180, IsActive = true },
                new ServiceEntity { ServiceName = "Fren Bakımı", Description = "Fren sistemi kontrol ve bakım", BasePrice = 3500m, EstimatedMinutes = 120, IsActive = true },
                new ServiceEntity { ServiceName = "Yağ Değişimi", Description = "Motor yağı ve filtre değişimi", BasePrice = 2500m, EstimatedMinutes = 60, IsActive = true },
                new ServiceEntity { ServiceName = "Arıza Tespit", Description = "Diagnostik arıza tespit işlemi", BasePrice = 1500m, EstimatedMinutes = 45, IsActive = true },
                new ServiceEntity { ServiceName = "Klima Bakımı", Description = "Klima gaz ve sistem kontrolü", BasePrice = 3000m, EstimatedMinutes = 90, IsActive = true });
        }

        if (!await dbContext.SpareParts.AnyAsync(cancellationToken))
        {
            dbContext.SpareParts.AddRange(
                new SparePart { PartName = "Fren Balatası Ön", PartCode = "MB-BAL-ON", StockQuantity = 4, UnitPrice = 2200m, CriticalThreshold = 5, IsActive = true, CreatedAt = DateTime.UtcNow },
                new SparePart { PartName = "Yağ Filtresi", PartCode = "MB-YAG-FLT", StockQuantity = 25, UnitPrice = 450m, CriticalThreshold = 5, IsActive = true, CreatedAt = DateTime.UtcNow },
                new SparePart { PartName = "Hava Filtresi", PartCode = "MB-HAVA-FLT", StockQuantity = 18, UnitPrice = 650m, CriticalThreshold = 5, IsActive = true, CreatedAt = DateTime.UtcNow },
                new SparePart { PartName = "Buji Takımı", PartCode = "MB-BUJI", StockQuantity = 6, UnitPrice = 1800m, CriticalThreshold = 5, IsActive = true, CreatedAt = DateTime.UtcNow },
                new SparePart { PartName = "Akü 72Ah", PartCode = "MB-AKU-72", StockQuantity = 3, UnitPrice = 4200m, CriticalThreshold = 5, IsActive = true, CreatedAt = DateTime.UtcNow },
                new SparePart { PartName = "Antifriz", PartCode = "MB-ANTIFRIZ", StockQuantity = 20, UnitPrice = 350m, CriticalThreshold = 5, IsActive = true, CreatedAt = DateTime.UtcNow });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // Örnek araç, randevu, iş emri, parça kullanımı ve fatura kayıtlarını oluşturur.
    // Admin dashboard ve demo akışların anlamlı veriyle açılmasını sağlar.
    private static async Task SeedDemoWorkflowAsync(VrsDbContext dbContext, CancellationToken cancellationToken)
    {
        var customer = await dbContext.Users.Include(x => x.Role).SingleAsync(x => x.Email == "musteri@blackhat.local", cancellationToken);
        var advisor = await dbContext.Users.SingleAsync(x => x.Email == "danisman@blackhat.local", cancellationToken);
        var technician1 = await dbContext.Users.SingleAsync(x => x.Email == "usta1@blackhat.local", cancellationToken);
        var technician2 = await dbContext.Users.SingleAsync(x => x.Email == "usta2@blackhat.local", cancellationToken);

        const string vin = "W1KZF8DB1MA123456";
        if (!await dbContext.Vehicles.AnyAsync(x => x.Vin == vin, cancellationToken))
        {
            dbContext.Vehicles.Add(new Vehicle
            {
                Vin = vin,
                Plate = "41 VRS 001",
                Model = "E Serisi",
                ModelYear = 2021,
                CustomerId = customer.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-45),
                IsActive = true
            });
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (!await dbContext.Appointments.AnyAsync(cancellationToken))
        {
            var completedAppointment = new Appointment
            {
                VehicleVin = vin,
                CustomerId = customer.Id,
                AppointmentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-8)),
                AppointmentTime = new TimeOnly(10, 0),
                Description = "Periyodik bakım ve yağ değişimi",
                Status = AppointmentStatus.Tamamlandi,
                CreatedAt = DateTime.UtcNow.AddDays(-10)
            };

            var pendingAppointment = new Appointment
            {
                VehicleVin = vin,
                CustomerId = customer.Id,
                AppointmentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(2)),
                AppointmentTime = new TimeOnly(9, 0),
                Description = "Fren kontrolü talebi",
                Status = AppointmentStatus.Beklemede,
                CreatedAt = DateTime.UtcNow.AddHours(-8)
            };

            var approvedAppointment = new Appointment
            {
                VehicleVin = vin,
                CustomerId = customer.Id,
                AppointmentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(3)),
                AppointmentTime = new TimeOnly(14, 0),
                Description = "Klima bakımı",
                Status = AppointmentStatus.Onaylandi,
                CreatedAt = DateTime.UtcNow.AddHours(-4)
            };

            dbContext.Appointments.AddRange(completedAppointment, pendingAppointment, approvedAppointment);
            await dbContext.SaveChangesAsync(cancellationToken);

            var periodicService = await dbContext.Services.SingleAsync(x => x.ServiceName == "Periyodik Bakım", cancellationToken);
            var oilService = await dbContext.Services.SingleAsync(x => x.ServiceName == "Yağ Değişimi", cancellationToken);
            var oilFilter = await dbContext.SpareParts.SingleAsync(x => x.PartName == "Yağ Filtresi", cancellationToken);
            var antifreeze = await dbContext.SpareParts.SingleAsync(x => x.PartName == "Antifriz", cancellationToken);

            var workOrder = new WorkOrder
            {
                AppointmentId = completedAppointment.Id,
                AdvisorId = advisor.Id,
                TechnicianId = technician1.Id,
                WorkOrderNo = $"VRS-{DateTime.UtcNow.Year}-0001",
                Status = WorkOrderStatus.Faturalandi,
                FaultDescription = "Bakım periyodu geldi.",
                TechnicalNotes = "Araç bakımı tamamlandı. Diagnostik kontrolde kritik hata görülmedi.",
                CreatedAt = DateTime.UtcNow.AddDays(-8),
                CompletedAt = DateTime.UtcNow.AddDays(-7),
                LaborTotal = periodicService.BasePrice + oilService.BasePrice,
                PartsTotal = oilFilter.UnitPrice + (2 * antifreeze.UnitPrice),
                IsLocked = true
            };
            workOrder.TotalAmount = workOrder.LaborTotal + workOrder.PartsTotal;
            dbContext.WorkOrders.Add(workOrder);
            await dbContext.SaveChangesAsync(cancellationToken);

            dbContext.WorkOrderServices.AddRange(
                new WorkOrderService { WorkOrderId = workOrder.Id, ServiceId = periodicService.Id, Quantity = 1, UnitPrice = periodicService.BasePrice, LineTotal = periodicService.BasePrice, CreatedAt = DateTime.UtcNow.AddDays(-8) },
                new WorkOrderService { WorkOrderId = workOrder.Id, ServiceId = oilService.Id, Quantity = 1, UnitPrice = oilService.BasePrice, LineTotal = oilService.BasePrice, CreatedAt = DateTime.UtcNow.AddDays(-8) });

            dbContext.PartUsages.AddRange(
                new PartUsage { WorkOrderId = workOrder.Id, SparePartId = oilFilter.Id, Quantity = 1, UnitPrice = oilFilter.UnitPrice, LineTotal = oilFilter.UnitPrice, UsedByTechnicianId = technician1.Id, CreatedAt = DateTime.UtcNow.AddDays(-8) },
                new PartUsage { WorkOrderId = workOrder.Id, SparePartId = antifreeze.Id, Quantity = 2, UnitPrice = antifreeze.UnitPrice, LineTotal = 2 * antifreeze.UnitPrice, UsedByTechnicianId = technician1.Id, CreatedAt = DateTime.UtcNow.AddDays(-8) });

            dbContext.Invoices.Add(new Invoice
            {
                InvoiceNo = $"FTR-{DateTime.UtcNow.Year}-0001",
                WorkOrderId = workOrder.Id,
                IssueDate = DateTime.UtcNow.AddDays(-7),
                SubTotal = workOrder.TotalAmount,
                VatRate = 20m,
                VatAmount = Math.Round(workOrder.TotalAmount * 0.20m, 2),
                GrandTotal = Math.Round(workOrder.TotalAmount * 1.20m, 2),
                IsFinalized = true,
                CreatedByAdvisorId = advisor.Id
            });

            var activeAppointment = new Appointment
            {
                VehicleVin = vin,
                CustomerId = customer.Id,
                AppointmentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-1)),
                AppointmentTime = new TimeOnly(15, 0),
                Description = "Arıza tespit",
                Status = AppointmentStatus.IsEmrineDonustu,
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            };
            dbContext.Appointments.Add(activeAppointment);
            await dbContext.SaveChangesAsync(cancellationToken);

            dbContext.WorkOrders.Add(new WorkOrder
            {
                AppointmentId = activeAppointment.Id,
                AdvisorId = advisor.Id,
                TechnicianId = technician2.Id,
                WorkOrderNo = $"VRS-{DateTime.UtcNow.Year}-0002",
                Status = WorkOrderStatus.Islemde,
                FaultDescription = "Müşteri motor arıza lambası bildirimi yaptı.",
                TechnicalNotes = "Diagnostik tarama devam ediyor.",
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            });

            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
