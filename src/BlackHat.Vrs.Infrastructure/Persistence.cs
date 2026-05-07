using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BlackHat.Vrs.Infrastructure;

// VrsDbContext, EF Core entity setlerini ve tablo ilişkilerini yöneten ana veritabanı context sınıfıdır.
// SQL Server/LocalDB bağlantısında domain entitylerini Türkçe tablo adlarıyla eşler.
public sealed class VrsDbContext(DbContextOptions<VrsDbContext> options) : DbContext(options)
{
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<VehicleModel> VehicleModels => Set<VehicleModel>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<WorkOrderService> WorkOrderServices => Set<WorkOrderService>();
    public DbSet<SparePart> SpareParts => Set<SparePart>();
    public DbSet<PartUsage> PartUsages => Set<PartUsage>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<ProcurementRequest> ProcurementRequests => Set<ProcurementRequest>();

    // Entity tablo adları, indexler, ilişkiler ve decimal hassasiyetlerini yapılandırır.
    // Migration üretimi ve runtime EF Core modelinin doğru oluşması için kullanılır.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roller");
            entity.Property(x => x.Name).HasMaxLength(50).IsRequired();
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Kullanicilar");
            entity.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.LastName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(200).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(x => x.PhoneNumber).HasMaxLength(30);
            entity.HasIndex(x => x.Email).IsUnique();
            entity.HasOne(x => x.Role).WithMany(x => x.Users).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Vehicle>(entity =>
        {
            entity.ToTable("Araclar");
            entity.HasKey(x => x.Vin);
            entity.Property(x => x.Vin).HasMaxLength(ServiceRules.VinLength).IsRequired();
            entity.Property(x => x.Plate).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Model).HasMaxLength(120).IsRequired();
            entity.HasIndex(x => x.Plate).IsUnique();
            entity.HasOne(x => x.Customer).WithMany(x => x.Vehicles).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<VehicleModel>(entity =>
        {
            entity.ToTable("VehicleModels");
            entity.Property(x => x.Brand).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ModelName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.CreatedDate).IsRequired();
            entity.HasIndex(x => new { x.Brand, x.ModelName }).IsUnique();
        });

        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.ToTable("Randevular");
            entity.Property(x => x.VehicleVin).HasMaxLength(ServiceRules.VinLength).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.HasOne(x => x.Vehicle).WithMany(x => x.Appointments).HasForeignKey(x => x.VehicleVin).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.AppointmentDate, x.AppointmentTime });
            entity.HasIndex(x => new { x.AppointmentDate, x.AppointmentTime })
                .IsUnique()
                .HasFilter("[Status] <> 'Iptal' AND [Status] <> 'Reddedildi'");
        });

        modelBuilder.Entity<WorkOrder>(entity =>
        {
            entity.ToTable("Is_Emirleri");
            entity.Property(x => x.WorkOrderNo).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(x => x.FaultDescription).HasMaxLength(2000);
            entity.Property(x => x.TechnicalNotes).HasMaxLength(4000);
            entity.Property(x => x.LaborTotal).HasPrecision(18, 2);
            entity.Property(x => x.PartsTotal).HasPrecision(18, 2);
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
            entity.HasIndex(x => x.WorkOrderNo).IsUnique();
            entity.HasIndex(x => x.AppointmentId).IsUnique();
            entity.HasOne(x => x.Appointment).WithOne(x => x.WorkOrder).HasForeignKey<WorkOrder>(x => x.AppointmentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Advisor).WithMany().HasForeignKey(x => x.AdvisorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Technician).WithMany().HasForeignKey(x => x.TechnicianId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Service>(entity =>
        {
            entity.ToTable("Hizmetler");
            entity.Property(x => x.ServiceName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.BasePrice).HasPrecision(18, 2);
        });

        modelBuilder.Entity<WorkOrderService>(entity =>
        {
            entity.ToTable("Is_Detaylari");
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.LineTotal).HasPrecision(18, 2);
            entity.HasOne(x => x.WorkOrder).WithMany(x => x.Services).HasForeignKey(x => x.WorkOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Service).WithMany(x => x.WorkOrderServices).HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SparePart>(entity =>
        {
            entity.ToTable("Yedek_Parcalar");
            entity.Property(x => x.PartName).HasMaxLength(180).IsRequired();
            entity.Property(x => x.PartCode).HasMaxLength(80);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.HasIndex(x => x.PartCode).IsUnique().HasFilter("[PartCode] IS NOT NULL");
            entity.Ignore(x => x.IsCriticalStock);
        });

        modelBuilder.Entity<PartUsage>(entity =>
        {
            entity.ToTable("Parca_Kullanimi");
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.LineTotal).HasPrecision(18, 2);
            entity.HasOne(x => x.WorkOrder).WithMany(x => x.PartUsages).HasForeignKey(x => x.WorkOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.SparePart).WithMany(x => x.PartUsages).HasForeignKey(x => x.SparePartId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.UsedByTechnician).WithMany().HasForeignKey(x => x.UsedByTechnicianId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.ToTable("Faturalar");
            entity.Property(x => x.InvoiceNo).HasMaxLength(30).IsRequired();
            entity.Property(x => x.SubTotal).HasPrecision(18, 2);
            entity.Property(x => x.VatRate).HasPrecision(5, 2);
            entity.Property(x => x.VatAmount).HasPrecision(18, 2);
            entity.Property(x => x.GrandTotal).HasPrecision(18, 2);
            entity.HasIndex(x => x.InvoiceNo).IsUnique();
            entity.HasIndex(x => x.WorkOrderId).IsUnique();
            entity.HasOne(x => x.WorkOrder).WithOne(x => x.Invoice).HasForeignKey<Invoice>(x => x.WorkOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.CreatedByAdvisor).WithMany().HasForeignKey(x => x.CreatedByAdvisorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProcurementRequest>(entity =>
        {
            entity.ToTable("Tedarik_Talepleri");
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.HasOne(x => x.SparePart).WithMany().HasForeignKey(x => x.SparePartId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.WorkOrder).WithMany().HasForeignKey(x => x.WorkOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

// EfRepository, genel repository sözleşmesinin EF Core uygulamasıdır.
// Sorgu, ekleme, güncelleme ve silme işlemlerini DbContext üzerinden yürütür.
public sealed class EfRepository<T>(VrsDbContext dbContext) : IRepository<T> where T : class
{
    // İlgili entity tipi için IQueryable döndürür.
    // Servis katmanında ek filtre ve projection yazmak için kullanılır.
    public IQueryable<T> Query() => dbContext.Set<T>();

    // Entity anahtar değerleriyle tek kayıt arar.
    // Basit id veya composite key okuma senaryolarında kullanılır.
    public async Task<T?> GetByIdAsync(object[] keyValues, CancellationToken cancellationToken = default)
        => await dbContext.Set<T>().FindAsync(keyValues, cancellationToken);

    // Yeni entity kaydını DbContext change tracker'a ekler.
    // SaveChanges çağrısına kadar veritabanına yazılmaz.
    public async Task AddAsync(T entity, CancellationToken cancellationToken = default)
        => await dbContext.Set<T>().AddAsync(entity, cancellationToken);

    // Var olan entity kaydını güncellenecek olarak işaretler.
    // Repository pattern kullanan servislerde update işlemi için kullanılır.
    public void Update(T entity) => dbContext.Set<T>().Update(entity);

    // Entity kaydını silinecek olarak işaretler.
    // Fiziksel silme gereken genel repository senaryoları için kullanılır.
    public void Remove(T entity) => dbContext.Set<T>().Remove(entity);
}

// EfUnitOfWork, DbContext üzerindeki değişiklikleri tek transaction sınırında kaydetmek için kullanılır.
// Repository pattern destek sınıfı olarak uygulama servislerine sunulur.
public sealed class EfUnitOfWork(VrsDbContext dbContext) : IUnitOfWork
{
    // DbContext change tracker'daki değişiklikleri veritabanına yazar.
    // Unit of Work sözleşmesinin EF Core karşılığıdır.
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => dbContext.SaveChangesAsync(cancellationToken);
}

// VrsDbContextFactory, dotnet-ef migration komutlarının DbContext oluşturabilmesi için kullanılır.
// Design-time connection string ile migration üretimi ve database update işlemlerini destekler.
public sealed class VrsDbContextFactory : IDesignTimeDbContextFactory<VrsDbContext>
{
    // EF Core CLI tarafından design-time DbContext instance'ı oluşturmak için çağrılır.
    // LocalDB varsayılan bağlantısını kullanarak migration işlemlerini çalıştırır.
    public VrsDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<VrsDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=BlackHatVrsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True")
            .Options;

        return new VrsDbContext(options);
    }
}
