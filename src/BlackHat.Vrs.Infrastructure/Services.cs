using BlackHat.Vrs.Application;
using BlackHat.Vrs.Domain;
using Microsoft.EntityFrameworkCore;
using ServiceEntity = BlackHat.Vrs.Domain.Service;

namespace BlackHat.Vrs.Infrastructure;

// AuthService, API ve MVC giriş/kayıt akışlarında kimlik doğrulama işlemlerini yönetir.
// Parola doğrulama, müşteri kaydı ve JWT üretimi bu servis üzerinden yapılır.
public sealed class AuthService(
    VrsDbContext dbContext,
    IPasswordService passwordService,
    IJwtTokenService jwtTokenService) : IAuthService
{
    // Kullanıcı e-posta ve şifresini doğrulayarak JWT cevabı üretir.
    // API login endpoint'i ve MVC login formu tarafından kullanılır.
    public async Task<AuthResponseDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await dbContext.Users.Include(x => x.Role)
            .SingleOrDefaultAsync(x => x.Email == email, cancellationToken);

        if (user is null || !user.IsActive || !passwordService.Verify(user.PasswordHash, request.Password))
        {
            throw new BusinessRuleException("E-posta veya sifre hatali.");
        }

        return jwtTokenService.CreateToken(user);
    }

    // Yeni müşteri hesabı oluşturur ve kullanıcıyı Musteri rolüyle kaydeder.
    // Register ekranı ve auth API kaydı sırasında kullanılır.
    public async Task<AuthResponseDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await dbContext.Users.AnyAsync(x => x.Email == email, cancellationToken))
        {
            throw new BusinessRuleException("Bu e-posta adresi zaten kullaniliyor.");
        }

        var role = await dbContext.Roles.SingleAsync(x => x.Name == RoleNames.Musteri, cancellationToken);
        var user = new User
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            PasswordHash = passwordService.HashPassword(request.Password),
            PhoneNumber = request.PhoneNumber,
            RoleId = role.Id,
            Role = role,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        return jwtTokenService.CreateToken(user);
    }

    // Oturumdaki kullanıcının temel profil ve rol bilgisini döndürür.
    // /api/auth/me endpoint'i tarafından kullanılır.
    public async Task<UserInfoDto> GetMeAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users.Include(x => x.Role).AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new NotFoundException("Kullanici bulunamadi.");

        return new UserInfoDto(user.Id, user.FullName, user.Email, user.Role.Name);
    }
}

// UserService, admin panelindeki kullanıcı ve rol yönetimi işlemlerini yürütür.
// Personel oluşturma, kullanıcı güncelleme ve aktiflik yönetimi bu serviste toplanır.
public sealed class UserService(VrsDbContext dbContext, IPasswordService passwordService) : IUserService
{
    // Sistemdeki kullanıcıları rol bilgileriyle birlikte listeler.
    // Admin kullanıcı yönetimi sayfasında tablo verisi olarak kullanılır.
    public async Task<IReadOnlyList<UserDto>> GetUsersAsync(CancellationToken cancellationToken = default)
        => await dbContext.Users.Include(x => x.Role).AsNoTracking()
            .OrderBy(x => x.FirstName).ThenBy(x => x.LastName)
            .Select(x => new UserDto(x.Id, x.FirstName, x.LastName, x.FullName, x.Email, x.PhoneNumber, x.Role.Name, x.IsActive, x.CreatedAt))
            .ToListAsync(cancellationToken);

    // Tanımlı rolleri salt okunur biçimde listeler.
    // Admin rol sayfası ve personel oluşturma formu için kullanılır.
    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default)
        => await dbContext.Roles.AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new RoleDto(x.Id, x.Name))
            .ToListAsync(cancellationToken);

    // Aktif iş emri olmayan ustaları listeler.
    // Danışman iş emri atama ekranında uygun teknisyen seçimi için kullanılır.
    public async Task<IReadOnlyList<UserDto>> GetAvailableTechniciansAsync(CancellationToken cancellationToken = default)
    {
        var activeStatuses = ServiceRules.ActiveTechnicianStatuses;
        return await dbContext.Users.Include(x => x.Role).AsNoTracking()
            .Where(x => x.IsActive && x.Role.Name == RoleNames.Usta)
            .Where(x => !dbContext.WorkOrders.Any(w => w.TechnicianId == x.Id && activeStatuses.Contains(w.Status)))
            .OrderBy(x => x.FirstName)
            .Select(x => new UserDto(x.Id, x.FirstName, x.LastName, x.FullName, x.Email, x.PhoneNumber, x.Role.Name, x.IsActive, x.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    // Belirli bir kullanıcıyı id değerine göre getirir.
    // Admin detay veya güncelleme işlemlerinde kullanılır.
    public async Task<UserDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users.Include(x => x.Role).AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Kullanici bulunamadi.");

        return ToDto(user);
    }

    // Admin tarafından Danışman, Usta veya Admin rolünde personel hesabı oluşturur.
    // E-posta tekilliğini ve rol geçerliliğini servis katmanında kontrol eder.
    public async Task<UserDto> CreateEmployeeAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Role == RoleNames.Musteri)
        {
            throw new BusinessRuleException("Musteri kullanicilari kayit ekranindan olusturulur.");
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await dbContext.Users.AnyAsync(x => x.Email == email, cancellationToken))
        {
            throw new BusinessRuleException("Bu e-posta adresi zaten kullaniliyor.");
        }

        var role = await dbContext.Roles.SingleOrDefaultAsync(x => x.Name == request.Role, cancellationToken)
            ?? throw new BusinessRuleException("Gecersiz rol.");

        var user = new User
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            PhoneNumber = request.PhoneNumber,
            PasswordHash = passwordService.HashPassword(request.Password),
            RoleId = role.Id,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        user.Role = role;
        return ToDto(user);
    }

    // Kullanıcı profil ve rol bilgilerini günceller.
    // Admin panelindeki kullanıcı düzenleme işlemleri için kullanılır.
    public async Task<UserDto> UpdateAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users.Include(x => x.Role).SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Kullanici bulunamadi.");

        var email = request.Email.Trim().ToLowerInvariant();
        if (await dbContext.Users.AnyAsync(x => x.Id != id && x.Email == email, cancellationToken))
        {
            throw new BusinessRuleException("Bu e-posta adresi zaten kullaniliyor.");
        }

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.Email = email;
        user.PhoneNumber = request.PhoneNumber;

        if (!string.IsNullOrWhiteSpace(request.Role))
        {
            var role = await dbContext.Roles.SingleOrDefaultAsync(x => x.Name == request.Role, cancellationToken)
                ?? throw new BusinessRuleException("Gecersiz rol.");
            user.RoleId = role.Id;
            user.Role = role;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(user);
    }

    // Kullanıcının aktif/pasif durumunu değiştirir.
    // Admin panelindeki kullanıcı aktifleştirme ve pasifleştirme işlemlerinde kullanılır.
    public async Task SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users.FindAsync([id], cancellationToken)
            ?? throw new NotFoundException("Kullanici bulunamadi.");
        user.IsActive = isActive;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // User entity'sini dış katmanlara güvenli şekilde dönen UserDto modeline çevirir.
    // PasswordHash gibi hassas alanların response'a çıkmasını engeller.
    private static UserDto ToDto(User user)
        => new(user.Id, user.FirstName, user.LastName, user.FullName, user.Email, user.PhoneNumber, user.Role.Name, user.IsActive, user.CreatedAt);
}

// VehicleService, müşteri araç kayıtlarıyla ilgili iş kurallarını yönetir.
// Araç listeleme, ekleme, güncelleme ve aktif/pasif işlemleri bu serviste yapılır.
public sealed class VehicleService(VrsDbContext dbContext) : IVehicleService
{
    // Kullanıcının rolüne göre araç listesini getirir.
    // Müşteri yalnızca kendi araçlarını, Admin/Danışman tüm araçları görebilir.
    public async Task<IReadOnlyList<VehicleDto>> GetVehiclesAsync(CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        EnsureVehicleAccessRole(user);
        var query = dbContext.Vehicles.Include(x => x.Customer).AsNoTracking().AsQueryable();
        if (user.IsCustomer)
        {
            query = query.Where(x => x.CustomerId == user.Id);
        }

        return await query.OrderBy(x => x.Plate).Select(x => ToDtoProjection(x)).ToListAsync(cancellationToken);
    }

    // VIN değerine göre araç bilgisini döndürür.
    // Sahiplik kontrolü yaparak müşterinin başka araca erişmesini engeller.
    public async Task<VehicleDto> GetByVinAsync(string vin, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        EnsureVehicleAccessRole(user);
        var vehicle = await dbContext.Vehicles.Include(x => x.Customer).AsNoTracking()
            .SingleOrDefaultAsync(x => x.Vin == vin, cancellationToken)
            ?? throw new NotFoundException("Arac bulunamadi.");

        EnsureVehicleOwnership(vehicle, user);
        return ToDto(vehicle);
    }

    // Yeni araç kaydı oluşturur ve VIN, plaka, model geçerliliğini kontrol eder.
    // Customer/vehicles formu ve araç API endpoint'i tarafından kullanılır.
    public async Task<VehicleDto> CreateAsync(CreateVehicleRequest request, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        EnsureVehicleAccessRole(user);
        ValidateVehicle(request.Vin, request.ModelYear);
        var vin = request.Vin.Trim().ToUpperInvariant();
        var plate = request.Plate.Trim().ToUpperInvariant();

        if (await dbContext.Vehicles.AnyAsync(x => x.Vin == vin, cancellationToken))
        {
            throw new BusinessRuleException("Bu VIN ile kayitli arac zaten var.");
        }

        if (await dbContext.Vehicles.AnyAsync(x => x.Plate == plate, cancellationToken))
        {
            throw new BusinessRuleException("Bu plaka ile kayitli arac zaten var.");
        }

        var customerId = user.IsCustomer ? user.Id : request.CustomerId
            ?? throw new BusinessRuleException("Musteri secilmelidir.");

        await EnsureCustomerAsync(customerId, cancellationToken);
        await EnsureVehicleModelAsync(request.Model, cancellationToken);

        var vehicle = new Vehicle
        {
            Vin = vin,
            Plate = plate,
            Model = request.Model.Trim(),
            ModelYear = request.ModelYear,
            CustomerId = customerId,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        dbContext.Vehicles.Add(vehicle);
        await dbContext.SaveChangesAsync(cancellationToken);
        await dbContext.Entry(vehicle).Reference(x => x.Customer).LoadAsync(cancellationToken);
        return ToDto(vehicle);
    }

    // Mevcut araç bilgilerini günceller ve yetki/sahiplik kontrolü yapar.
    // Araç modelinin tanımlı aktif Mercedes modeli olmasını doğrular.
    public async Task<VehicleDto> UpdateAsync(string vin, UpdateVehicleRequest request, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        EnsureVehicleAccessRole(user);
        var vehicle = await dbContext.Vehicles.Include(x => x.Customer)
            .SingleOrDefaultAsync(x => x.Vin == vin, cancellationToken)
            ?? throw new NotFoundException("Arac bulunamadi.");

        EnsureVehicleOwnership(vehicle, user);
        ValidateVehicle(vehicle.Vin, request.ModelYear);
        await EnsureVehicleModelAsync(request.Model, cancellationToken);
        var plate = request.Plate.Trim().ToUpperInvariant();

        if (await dbContext.Vehicles.AnyAsync(x => x.Vin != vin && x.Plate == plate, cancellationToken))
        {
            throw new BusinessRuleException("Bu plaka ile kayitli arac zaten var.");
        }

        vehicle.Plate = plate;
        vehicle.Model = request.Model.Trim();
        vehicle.ModelYear = request.ModelYear;
        vehicle.IsActive = request.IsActive;

        if (!user.IsCustomer && request.CustomerId.HasValue && request.CustomerId.Value != vehicle.CustomerId)
        {
            await EnsureCustomerAsync(request.CustomerId.Value, cancellationToken);
            vehicle.CustomerId = request.CustomerId.Value;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await dbContext.Entry(vehicle).Reference(x => x.Customer).LoadAsync(cancellationToken);
        return ToDto(vehicle);
    }

    // Araç silme isteğini soft delete mantığıyla pasifleştirmeye yönlendirir.
    // API delete endpoint'iyle geriye dönük uyumluluk için kullanılır.
    public async Task DeleteAsync(string vin, CurrentUserContext user, CancellationToken cancellationToken = default)
        => await SetActiveAsync(vin, false, user, cancellationToken);

    // Aracın aktif/pasif durumunu değiştirir ve kullanıcının araç sahibi olmasını kontrol eder.
    // Customer/vehicles sayfasındaki Aktifleştir/Pasifleştir butonları bu metodu kullanır.
    public async Task SetActiveAsync(string vin, bool isActive, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        EnsureVehicleAccessRole(user);
        var vehicle = await dbContext.Vehicles.SingleOrDefaultAsync(x => x.Vin == vin, cancellationToken)
            ?? throw new NotFoundException("Arac bulunamadi.");
        EnsureVehicleOwnership(vehicle, user);

        if (vehicle.IsActive == isActive)
        {
            throw new BusinessRuleException(isActive
                ? "Arac zaten aktif durumda."
                : "Arac zaten pasif durumda.");
        }

        vehicle.IsActive = isActive;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // Seçilen customer id değerinin aktif Musteri kullanıcısına ait olduğunu doğrular.
    // Admin/Danışman adına araç oluşturma veya güncelleme işlemlerinde kullanılır.
    private async Task EnsureCustomerAsync(int customerId, CancellationToken cancellationToken)
    {
        var exists = await dbContext.Users.Include(x => x.Role)
            .AnyAsync(x => x.Id == customerId && x.Role.Name == RoleNames.Musteri && x.IsActive, cancellationToken);
        if (!exists)
        {
            throw new BusinessRuleException("Gecerli bir musteri secilmelidir.");
        }
    }

    // Araç modelinin VehicleModels tablosundaki aktif Mercedes modellerinden biri olduğunu kontrol eder.
    // Araç ekleme ve güncelleme sırasında dropdown dışı değerleri engeller.
    private async Task EnsureVehicleModelAsync(string modelName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(modelName))
        {
            throw new BusinessRuleException("Arac modeli secilmelidir.");
        }

        var exists = await dbContext.VehicleModels.AsNoTracking()
            .AnyAsync(x => x.IsActive && x.ModelName == modelName.Trim(), cancellationToken);
        if (!exists)
        {
            throw new BusinessRuleException("Gecerli bir Mercedes arac modeli secilmelidir.");
        }
    }

    // Araç işlemleri için rol bazlı erişim kontrolü yapar.
    // Admin, Danışman ve Müşteri dışındaki rolleri engeller.
    private static void EnsureVehicleAccessRole(CurrentUserContext user)
    {
        if (!user.IsAdminOrAdvisor && !user.IsCustomer)
        {
            throw new ForbiddenException("Araclara erisim yetkiniz yok.");
        }
    }

    // Müşterinin yalnızca kendi aracına erişmesini sağlar.
    // Başka müşteriye ait araçlarda ForbiddenException üretir.
    private static void EnsureVehicleOwnership(Vehicle vehicle, CurrentUserContext user)
    {
        if (user.IsCustomer && vehicle.CustomerId != user.Id)
        {
            throw new ForbiddenException("Baska bir musterinin aracina erisemezsiniz.");
        }
    }

    // VIN uzunluğu ve model yılı gibi temel araç validasyonlarını uygular.
    // Araç ekleme ve güncelleme iş kurallarının merkezi kontrolüdür.
    private static void ValidateVehicle(string vin, int modelYear)
    {
        if (vin.Trim().Length != ServiceRules.VinLength)
        {
            throw new BusinessRuleException("VIN/sasi no tam olarak 17 karakter olmalidir.");
        }

        if (modelYear < 1990 || modelYear > DateTime.UtcNow.Year + 1)
        {
            throw new BusinessRuleException("Model yili gecersiz.");
        }
    }

    // EF projection içinde Vehicle entity'sini DTO'ya dönüştürmek için kullanılır.
    // Liste sorgularında ortak dönüşüm mantığını korur.
    private static VehicleDto ToDtoProjection(Vehicle vehicle) => ToDto(vehicle);

    // Vehicle entity'sini ekran ve API katmanında kullanılan VehicleDto modeline çevirir.
    // Customer adı ve aktiflik bilgisi gibi liste alanlarını hazırlar.
    private static VehicleDto ToDto(Vehicle vehicle)
        => new(vehicle.Vin, vehicle.Plate, vehicle.Model, vehicle.ModelYear, vehicle.CustomerId, vehicle.Customer.FullName, vehicle.IsActive, vehicle.CreatedAt);
}

// VehicleModelService, araç ekleme ekranında kullanılan Mercedes model listesini sağlar.
// VehicleModels tablosundaki aktif modelleri ViewModel ve dropdown için hazırlar.
public sealed class VehicleModelService(VrsDbContext dbContext) : IVehicleModelService
{
    // Aktif Mercedes araç modellerini alfabetik sırayla getirir.
    // Customer/vehicles sayfasındaki model select box verisini oluşturur.
    public async Task<IReadOnlyList<VehicleModelDto>> GetActiveModelsAsync(CancellationToken cancellationToken = default)
        => await dbContext.VehicleModels.AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.ModelName)
            .Select(x => new VehicleModelDto(x.Id, x.Brand, x.ModelName, x.IsActive, x.CreatedDate))
            .ToListAsync(cancellationToken);
}

// AppointmentService, randevu oluşturma ve onay süreçlerindeki iş kurallarını yönetir.
// Müşteri randevu akışı, danışman onayı ve uygun saat sorguları bu servisten beslenir.
public sealed class AppointmentService(VrsDbContext dbContext) : IAppointmentService
{
    // Randevu slotunu dolu kabul eden durumları tanımlar.
    // Uygun saat hesaplama ve veritabanı çakışma kontrolünde kullanılır.
    private static readonly AppointmentStatus[] BlockingAppointmentStatuses =
    [
        AppointmentStatus.Beklemede,
        AppointmentStatus.Onaylandi,
        AppointmentStatus.IsEmrineDonustu,
        AppointmentStatus.Tamamlandi
    ];

    // Kullanıcının rolüne göre randevuları listeler.
    // Müşteri kendi randevularını, Danışman/Admin tüm randevuları, Usta atanmış iş emirlerini görür.
    public async Task<IReadOnlyList<AppointmentDto>> GetAppointmentsAsync(CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        var query = AppointmentGraph().AsNoTracking();
        if (user.IsCustomer)
        {
            query = query.Where(x => x.CustomerId == user.Id);
        }
        else if (user.IsTechnician)
        {
            query = query.Where(x => x.WorkOrder != null && x.WorkOrder.TechnicianId == user.Id);
        }
        else if (!user.IsAdminOrAdvisor)
        {
            throw new ForbiddenException("Randevulara erisim yetkiniz yok.");
        }

        return await query.OrderByDescending(x => x.AppointmentDate).ThenBy(x => x.AppointmentTime)
            .Select(x => ToDtoProjection(x))
            .ToListAsync(cancellationToken);
    }

    // Belirli randevuyu id ile getirir ve görüntüleme yetkisini kontrol eder.
    // API detay endpoint'i ve randevu işlem akışları tarafından kullanılır.
    public async Task<AppointmentDto> GetByIdAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        var appointment = await AppointmentGraph().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Randevu bulunamadi.");

        EnsureCanView(appointment, user);
        return ToDto(appointment);
    }

    // Seçilen tarihte boş olan randevu saatlerini döndürür.
    // Customer randevu ekranındaki AJAX/fetch saat listesini besler.
    public async Task<IReadOnlyList<TimeOnly>> GetAvailableSlotsAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var bookedTimes = await dbContext.Appointments.AsNoTracking()
            .Where(x => x.AppointmentDate == date && BlockingAppointmentStatuses.Contains(x.Status))
            .Select(x => x.AppointmentTime)
            .ToListAsync(cancellationToken);

        return ServiceRules.AppointmentSlots
            .Where(slot => !bookedTimes.Contains(slot))
            .ToList();
    }

    // Müşterinin kendi aracı için yeni randevu talebi oluşturur.
    // Tarih, saat, araç sahipliği ve slot doluluk kontrollerini uygular.
    public async Task<AppointmentDto> CreateAsync(CreateAppointmentRequest request, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        if (!user.IsCustomer)
        {
            throw new ForbiddenException("Randevuyu sadece musteri olusturabilir.");
        }

        if (request.AppointmentDate < DateOnly.FromDateTime(DateTime.Today))
        {
            throw new BusinessRuleException("Gecmis tarihli randevu olusturulamaz.");
        }

        if (!ServiceRules.AppointmentSlots.Contains(request.AppointmentTime))
        {
            throw new BusinessRuleException("Secilen saat gecersiz.");
        }

        var vehicleVin = request.VehicleVin.Trim().ToUpperInvariant();
        var vehicle = await dbContext.Vehicles.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Vin == vehicleVin && x.IsActive, cancellationToken)
            ?? throw new NotFoundException("Arac bulunamadi.");

        if (vehicle.CustomerId != user.Id)
        {
            throw new ForbiddenException("Sadece kendi araciniz icin randevu alabilirsiniz.");
        }

        await EnsureSlotCapacityAsync(request.AppointmentDate, request.AppointmentTime, cancellationToken);

        var appointment = new Appointment
        {
            VehicleVin = vehicleVin,
            CustomerId = user.Id,
            AppointmentDate = request.AppointmentDate,
            AppointmentTime = request.AppointmentTime,
            Description = request.Description,
            Status = AppointmentStatus.Beklemede,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Appointments.Add(appointment);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsAppointmentSlotConflict(ex))
        {
            throw new BusinessRuleException("Secilen tarih ve saat dolu. Lutfen uygun bir randevu saati secin.");
        }

        appointment = await AppointmentGraph().SingleAsync(x => x.Id == appointment.Id, cancellationToken);
        return ToDto(appointment);
    }

    // Bekleyen randevuyu Danışman/Admin onayıyla Onaylandı durumuna geçirir.
    // Danışman randevu panelindeki onay butonu tarafından kullanılır.
    public async Task<AppointmentDto> ApproveAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        EnsureAdvisor(user);
        var appointment = await AppointmentGraph().SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Randevu bulunamadi.");

        if (appointment.Status != AppointmentStatus.Beklemede)
        {
            throw new BusinessRuleException("Sadece bekleyen randevular onaylanabilir.");
        }

        await EnsureSlotCapacityAsync(appointment.AppointmentDate, appointment.AppointmentTime, cancellationToken, appointment.Id);
        appointment.Status = AppointmentStatus.Onaylandi;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(appointment);
    }

    // Randevuyu Danışman/Admin tarafından reddeder ve isteğe bağlı red nedeni ekler.
    // Danışman randevu panelindeki red formu bu metodu çağırır.
    public async Task<AppointmentDto> RejectAsync(int id, CurrentUserContext user, string? reason = null, CancellationToken cancellationToken = default)
    {
        EnsureAdvisor(user);
        var appointment = await AppointmentGraph().SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Randevu bulunamadi.");

        if (appointment.Status != AppointmentStatus.Beklemede && appointment.Status != AppointmentStatus.Onaylandi)
        {
            throw new BusinessRuleException("Bu randevu reddedilemez.");
        }

        appointment.Status = AppointmentStatus.Reddedildi;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            appointment.Description = $"{appointment.Description} | Red nedeni: {reason}".Trim(' ', '|');
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(appointment);
    }

    // Bekleyen randevuyu iptal eder ve müşteri sahiplik kontrolü yapar.
    // Customer/appointments sayfasındaki iptal işlemi için kullanılır.
    public async Task<AppointmentDto> CancelAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        var appointment = await AppointmentGraph().SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Randevu bulunamadi.");

        if (user.IsCustomer && appointment.CustomerId != user.Id)
        {
            throw new ForbiddenException("Baska bir musterinin randevusunu iptal edemezsiniz.");
        }

        if (!user.IsCustomer && !user.IsAdminOrAdvisor)
        {
            throw new ForbiddenException("Randevu iptal yetkiniz yok.");
        }

        if (appointment.Status != AppointmentStatus.Beklemede)
        {
            throw new BusinessRuleException("Sadece bekleyen randevular iptal edilebilir.");
        }

        appointment.Status = AppointmentStatus.Iptal;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(appointment);
    }

    // Seçilen tarih ve saatte başka aktif randevu olup olmadığını kontrol eder.
    // Aynı slotta ikinci randevu oluşmasını servis katmanında engeller.
    private async Task EnsureSlotCapacityAsync(DateOnly date, TimeOnly time, CancellationToken cancellationToken, int? ignoredAppointmentId = null)
    {
        var exists = await dbContext.Appointments.AnyAsync(x =>
            x.AppointmentDate == date &&
            x.AppointmentTime == time &&
            (!ignoredAppointmentId.HasValue || x.Id != ignoredAppointmentId.Value) &&
            BlockingAppointmentStatuses.Contains(x.Status), cancellationToken);

        if (exists)
        {
            throw new BusinessRuleException("Secilen tarih ve saat dolu. Lutfen uygun bir randevu saati secin.");
        }
    }

    private static bool IsAppointmentSlotConflict(DbUpdateException exception)
    {
        var message = $"{exception.Message} {exception.InnerException?.Message}";
        return message.Contains("IX_Randevular_AppointmentDate_AppointmentTime", StringComparison.OrdinalIgnoreCase) ||
            (message.Contains("Randevular", StringComparison.OrdinalIgnoreCase) &&
             message.Contains("AppointmentDate", StringComparison.OrdinalIgnoreCase) &&
             message.Contains("AppointmentTime", StringComparison.OrdinalIgnoreCase) &&
             (message.Contains("duplicate", StringComparison.OrdinalIgnoreCase) ||
              message.Contains("unique", StringComparison.OrdinalIgnoreCase) ||
              message.Contains("benzersiz", StringComparison.OrdinalIgnoreCase)));
    }

    // Appointment sorguları için araç, müşteri ve iş emri ilişkilerini dahil eder.
    // Liste ve detay dönüşümlerinde gerekli navigation verilerini hazırlar.
    private IQueryable<Appointment> AppointmentGraph()
        => dbContext.Appointments
            .Include(x => x.Vehicle)
            .Include(x => x.Customer)
            .Include(x => x.WorkOrder);

    // Randevu onay/red gibi danışman yetkisi gerektiren işlemleri kontrol eder.
    // Admin ve Danışman dışındaki rolleri engeller.
    private static void EnsureAdvisor(CurrentUserContext user)
    {
        if (!user.IsAdminOrAdvisor)
        {
            throw new ForbiddenException("Bu islem icin danisman veya admin yetkisi gerekir.");
        }
    }

    // Randevunun mevcut kullanıcı tarafından görüntülenip görüntülenemeyeceğini kontrol eder.
    // Müşteri veri izolasyonunu ve usta atama sınırını korur.
    private static void EnsureCanView(Appointment appointment, CurrentUserContext user)
    {
        if (user.IsAdminOrAdvisor)
        {
            return;
        }

        if (user.IsCustomer && appointment.CustomerId == user.Id)
        {
            return;
        }

        if (user.IsTechnician && appointment.WorkOrder?.TechnicianId == user.Id)
        {
            return;
        }

        throw new ForbiddenException("Bu randevuya erisim yetkiniz yok.");
    }

    // EF sorgularında Appointment entity'sini DTO'ya dönüştürmek için kullanılır.
    // Liste sorgularındaki ortak mapping davranışını korur.
    private static AppointmentDto ToDtoProjection(Appointment appointment) => ToDto(appointment);

    // Appointment entity'sini API ve MVC ekranlarının kullandığı AppointmentDto modeline çevirir.
    // Araç plakası ve müşteri adı gibi ek alanları doldurur.
    private static AppointmentDto ToDto(Appointment appointment)
        => new(appointment.Id, appointment.VehicleVin, appointment.Vehicle.Plate, appointment.CustomerId, appointment.Customer.FullName,
            appointment.AppointmentDate, appointment.AppointmentTime, appointment.Description, appointment.Status, appointment.CreatedAt);
}

// WorkOrderWorkflowService, iş emri yaşam döngüsünü ve servis/paça ekleme kurallarını yönetir.
// Danışman ve usta panellerindeki iş emri akışlarının ana servisidir.
public sealed class WorkOrderWorkflowService(VrsDbContext dbContext) : IWorkOrderService
{
    // Kullanıcının rolüne göre iş emirlerini listeler.
    // Müşteri kendi servis geçmişini, usta atanmış işlerini, Admin/Danışman tüm kayıtları görür.
    public async Task<IReadOnlyList<WorkOrderDto>> GetWorkOrdersAsync(CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        var query = WorkOrderGraph().AsNoTracking();
        if (user.IsCustomer)
        {
            query = query.Where(x => x.Appointment.CustomerId == user.Id);
        }
        else if (user.IsTechnician)
        {
            query = query.Where(x => x.TechnicianId == user.Id);
        }
        else if (!user.IsAdminOrAdvisor)
        {
            throw new ForbiddenException("Is emirlerine erisim yetkiniz yok.");
        }

        return await query.OrderByDescending(x => x.CreatedAt).Select(x => ToDtoProjection(x)).ToListAsync(cancellationToken);
    }

    // Belirli iş emrini detay ilişkileriyle getirir ve görüntüleme yetkisini denetler.
    // Usta detay paneli ve API detay endpoint'i tarafından kullanılır.
    public async Task<WorkOrderDto> GetByIdAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        var workOrder = await WorkOrderGraph().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Is emri bulunamadi.");

        EnsureCanView(workOrder, user);
        return ToDto(workOrder);
    }

    // Onaylı randevudan tekil iş emri oluşturur ve randevu durumunu günceller.
    // Danışman panelinde randevuyu iş emrine dönüştürme işleminde transaction kullanır.
    public async Task<WorkOrderDto> CreateFromAppointmentAsync(int appointmentId, CreateWorkOrderRequest request, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        EnsureAdvisor(user);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var appointment = await dbContext.Appointments.Include(x => x.WorkOrder)
            .SingleOrDefaultAsync(x => x.Id == appointmentId, cancellationToken)
            ?? throw new NotFoundException("Randevu bulunamadi.");

        if (appointment.Status != AppointmentStatus.Onaylandi)
        {
            throw new BusinessRuleException("Is emri sadece onayli randevudan olusturulabilir.");
        }

        if (appointment.WorkOrder is not null)
        {
            throw new BusinessRuleException("Bu randevu icin zaten is emri olusturulmus.");
        }

        var workOrder = new WorkOrder
        {
            AppointmentId = appointment.Id,
            AdvisorId = user.Id,
            WorkOrderNo = await NextWorkOrderNoAsync(cancellationToken),
            FaultDescription = request.FaultDescription,
            Status = WorkOrderStatus.Acildi,
            CreatedAt = DateTime.UtcNow
        };

        appointment.Status = AppointmentStatus.IsEmrineDonustu;
        dbContext.WorkOrders.Add(workOrder);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToDto(await LoadWorkOrderAsync(workOrder.Id, cancellationToken));
    }

    // İş emrine uygun bir usta atar ve ustanın aktif iş emri olup olmadığını kontrol eder.
    // Danışman iş emri ekranındaki teknisyen atama formu tarafından kullanılır.
    public async Task<WorkOrderDto> AssignTechnicianAsync(int id, int technicianId, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        EnsureAdvisor(user);
        var workOrder = await dbContext.WorkOrders.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Is emri bulunamadi.");
        EnsureNotLocked(workOrder);

        var technician = await dbContext.Users.Include(x => x.Role)
            .SingleOrDefaultAsync(x => x.Id == technicianId && x.IsActive, cancellationToken)
            ?? throw new NotFoundException("Usta bulunamadi.");

        if (technician.Role.Name != RoleNames.Usta)
        {
            throw new BusinessRuleException("Secilen kullanici usta rolunde degil.");
        }

        var activeStatuses = ServiceRules.ActiveTechnicianStatuses;
        var hasActive = await dbContext.WorkOrders.AnyAsync(x =>
            x.Id != id && x.TechnicianId == technicianId && activeStatuses.Contains(x.Status), cancellationToken);

        if (hasActive)
        {
            throw new BusinessRuleException("Ustanin zaten aktif bir is emri var.");
        }

        workOrder.TechnicianId = technicianId;
        workOrder.Status = WorkOrderStatus.UstaAtandi;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(await LoadWorkOrderAsync(id, cancellationToken));
    }

    // Atanmış ustanın iş emrini işlemde durumuna almasını sağlar.
    // Usta panelindeki iş başlatma butonu bu metodu çağırır.
    public async Task<WorkOrderDto> StartAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        var workOrder = await dbContext.WorkOrders.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Is emri bulunamadi.");
        EnsureAssignedTechnician(workOrder, user);
        EnsureNotLocked(workOrder);

        if (workOrder.Status != WorkOrderStatus.UstaAtandi)
        {
            throw new BusinessRuleException("Sadece usta atanmis is emri baslatilabilir.");
        }

        workOrder.Status = WorkOrderStatus.Islemde;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(await LoadWorkOrderAsync(id, cancellationToken));
    }

    // Atanmış ustanın teknik notları güncellemesini sağlar.
    // Kilitli iş emirlerinde geriye dönük değişikliği engeller.
    public async Task<WorkOrderDto> UpdateNotesAsync(int id, UpdateTechnicalNotesRequest request, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        var workOrder = await dbContext.WorkOrders.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Is emri bulunamadi.");
        EnsureAssignedTechnician(workOrder, user);
        EnsureNotLocked(workOrder);

        workOrder.TechnicalNotes = request.TechnicalNotes;
        if (workOrder.Status == WorkOrderStatus.UstaAtandi)
        {
            workOrder.Status = WorkOrderStatus.Islemde;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(await LoadWorkOrderAsync(id, cancellationToken));
    }

    // İş emrine hizmet kalemi ekler ve hizmet fiyatını o anki katalog fiyatından kopyalar.
    // Danışman iş emri ekranındaki hizmet ekleme işlemi için kullanılır.
    public async Task<WorkOrderDto> AddServiceAsync(int id, AddWorkOrderServiceRequest request, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        EnsureAdvisor(user);
        var workOrder = await dbContext.WorkOrders.Include(x => x.Services).SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Is emri bulunamadi.");
        EnsureNotLocked(workOrder);

        var service = await dbContext.Services.SingleOrDefaultAsync(x => x.Id == request.ServiceId && x.IsActive, cancellationToken)
            ?? throw new NotFoundException("Hizmet bulunamadi.");

        if (request.Quantity <= 0)
        {
            throw new BusinessRuleException("Hizmet adedi pozitif olmalidir.");
        }

        var line = new WorkOrderService
        {
            WorkOrderId = id,
            ServiceId = service.Id,
            Quantity = request.Quantity,
            UnitPrice = service.BasePrice,
            LineTotal = service.BasePrice * request.Quantity,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.WorkOrderServices.Add(line);
        await dbContext.SaveChangesAsync(cancellationToken);
        await RecalculateTotalsAsync(id, cancellationToken);
        return ToDto(await LoadWorkOrderAsync(id, cancellationToken));
    }

    // İş emrine yedek parça kullanımı ekler ve stok düşümünü transaction içinde yapar.
    // Stok yetersizse isteğe bağlı tedarik talebi oluşturur.
    public async Task<WorkOrderDto> AddPartAsync(int id, AddPartUsageRequest request, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var workOrder = await dbContext.WorkOrders.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Is emri bulunamadi.");

        if (!user.IsAdminOrAdvisor)
        {
            EnsureAssignedTechnician(workOrder, user);
        }

        EnsureNotLocked(workOrder);

        if (request.Quantity <= 0)
        {
            throw new BusinessRuleException("Parca adedi pozitif olmalidir.");
        }

        var part = await dbContext.SpareParts.SingleOrDefaultAsync(x => x.Id == request.SparePartId && x.IsActive, cancellationToken)
            ?? throw new NotFoundException("Yedek parca bulunamadi.");

        if (part.StockQuantity < request.Quantity)
        {
            if (request.CreateProcurementRequestIfInsufficient)
            {
                dbContext.ProcurementRequests.Add(new ProcurementRequest
                {
                    SparePartId = part.Id,
                    WorkOrderId = id,
                    RequestedQuantity = request.Quantity - part.StockQuantity,
                    Status = ProcurementRequestStatus.Beklemede,
                    CreatedAt = DateTime.UtcNow,
                    CreatedByUserId = user.Id
                });
                workOrder.Status = WorkOrderStatus.ParcaBekliyor;
                await dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return ToDto(await LoadWorkOrderAsync(id, cancellationToken));
            }

            throw new BusinessRuleException("Yetersiz stok. Stok azaltma islemi yapilmadi.");
        }

        part.StockQuantity -= request.Quantity;
        dbContext.PartUsages.Add(new PartUsage
        {
            WorkOrderId = id,
            SparePartId = part.Id,
            Quantity = request.Quantity,
            UnitPrice = part.UnitPrice,
            LineTotal = part.UnitPrice * request.Quantity,
            CreatedAt = DateTime.UtcNow,
            UsedByTechnicianId = user.Id
        });

        if (workOrder.Status == WorkOrderStatus.UstaAtandi)
        {
            workOrder.Status = WorkOrderStatus.Islemde;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await RecalculateTotalsAsync(id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToDto(await LoadWorkOrderAsync(id, cancellationToken));
    }

    // Atanmış ustanın iş emrini tamamlandı durumuna almasını sağlar.
    // Randevu durumunu da tamamlandı olarak günceller.
    public async Task<WorkOrderDto> CompleteAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        var workOrder = await dbContext.WorkOrders.Include(x => x.Appointment).SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Is emri bulunamadi.");
        EnsureAssignedTechnician(workOrder, user);
        EnsureNotLocked(workOrder);

        workOrder.Status = WorkOrderStatus.Tamamlandi;
        workOrder.CompletedAt = DateTime.UtcNow;
        workOrder.Appointment.Status = AppointmentStatus.Tamamlandi;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(await LoadWorkOrderAsync(id, cancellationToken));
    }

    // Danışman/Admin tarafından tamamlanmış iş emrini kapatır.
    // Faturalandırılmış veya kilitli kayıtların değiştirilmesini engeller.
    public async Task<WorkOrderDto> CloseAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        EnsureAdvisor(user);
        var workOrder = await dbContext.WorkOrders.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Is emri bulunamadi.");
        EnsureNotLocked(workOrder);

        if (workOrder.Status != WorkOrderStatus.Tamamlandi)
        {
            throw new BusinessRuleException("Sadece tamamlanmis ve faturalandirilmamis is emri kapatilabilir.");
        }

        workOrder.Status = WorkOrderStatus.Kapatildi;
        workOrder.ClosedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(await LoadWorkOrderAsync(id, cancellationToken));
    }

    // İş emri sorgularında randevu, araç, müşteri, hizmet ve parça ilişkilerini yükler.
    // Detay ekranları ve DTO dönüşümleri için gerekli grafiği hazırlar.
    private IQueryable<WorkOrder> WorkOrderGraph()
        => dbContext.WorkOrders
            .Include(x => x.Appointment).ThenInclude(x => x.Vehicle)
            .Include(x => x.Appointment).ThenInclude(x => x.Customer)
            .Include(x => x.Advisor)
            .Include(x => x.Technician)
            .Include(x => x.Services).ThenInclude(x => x.Service)
            .Include(x => x.PartUsages).ThenInclude(x => x.SparePart)
            .Include(x => x.PartUsages).ThenInclude(x => x.UsedByTechnician)
            .AsSplitQuery();

    // İş emrini detay grafiğiyle yeniden yükler.
    // Güncelleme sonrası güncel DTO üretmek için kullanılır.
    private async Task<WorkOrder> LoadWorkOrderAsync(int id, CancellationToken cancellationToken)
        => await WorkOrderGraph().SingleAsync(x => x.Id == id, cancellationToken);

    // Yıla göre sıradaki iş emri numarasını üretir.
    // Yeni iş emri oluşturma sırasında VRS-yyyy-0001 formatını sağlar.
    private async Task<string> NextWorkOrderNoAsync(CancellationToken cancellationToken)
    {
        var year = DateTime.UtcNow.Year;
        var count = await dbContext.WorkOrders.CountAsync(x => x.CreatedAt.Year == year, cancellationToken) + 1;
        return $"VRS-{year}-{count:0000}";
    }

    // İş emrinin hizmet ve parça toplamlarını yeniden hesaplar.
    // Hizmet veya parça eklendikten sonra finansal alanları güncel tutar.
    private async Task RecalculateTotalsAsync(int workOrderId, CancellationToken cancellationToken)
    {
        var workOrder = await dbContext.WorkOrders.SingleAsync(x => x.Id == workOrderId, cancellationToken);
        workOrder.LaborTotal = await dbContext.WorkOrderServices
            .Where(x => x.WorkOrderId == workOrderId)
            .SumAsync(x => x.LineTotal, cancellationToken);
        workOrder.PartsTotal = await dbContext.PartUsages
            .Where(x => x.WorkOrderId == workOrderId)
            .SumAsync(x => x.LineTotal, cancellationToken);
        workOrder.TotalAmount = workOrder.LaborTotal + workOrder.PartsTotal;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // İş emri yönetimi için Danışman/Admin rol kontrolü yapar.
    // Yetkisiz rol geldiğinde ForbiddenException üretir.
    private static void EnsureAdvisor(CurrentUserContext user)
    {
        if (!user.IsAdminOrAdvisor)
        {
            throw new ForbiddenException("Bu islem icin danisman veya admin yetkisi gerekir.");
        }
    }

    // İş emrinin mevcut kullanıcı tarafından görüntülenebilir olup olmadığını kontrol eder.
    // Müşteri, usta ve yönetici veri sınırlarını korur.
    private static void EnsureCanView(WorkOrder workOrder, CurrentUserContext user)
    {
        if (user.IsAdminOrAdvisor ||
            (user.IsCustomer && workOrder.Appointment.CustomerId == user.Id) ||
            (user.IsTechnician && workOrder.TechnicianId == user.Id))
        {
            return;
        }

        throw new ForbiddenException("Bu is emrine erisim yetkiniz yok.");
    }

    // İş emrinde işlem yapacak kullanıcının atanmış usta olduğunu doğrular.
    // Usta panelindeki not, parça ve tamamlama işlemlerinde kullanılır.
    private static void EnsureAssignedTechnician(WorkOrder workOrder, CurrentUserContext user)
    {
        if (!user.IsTechnician || workOrder.TechnicianId != user.Id)
        {
            throw new ForbiddenException("Is emrini sadece atanmis usta guncelleyebilir.");
        }
    }

    // Faturası kesilmiş veya kilitlenmiş iş emirlerinde değişiklik yapılmasını engeller.
    // Parça, hizmet, atama ve not güncelleme öncesinde kullanılır.
    private static void EnsureNotLocked(WorkOrder workOrder)
    {
        if (workOrder.IsLocked)
        {
            throw new BusinessRuleException("Faturasi kesilmis/kitlenmis is emri uzerinde degisiklik yapilamaz.");
        }
    }

    // EF projection içinde WorkOrder entity'sini DTO'ya dönüştürmek için kullanılır.
    // Liste ve detay mapping kodunu tek noktada toplar.
    private static WorkOrderDto ToDtoProjection(WorkOrder workOrder) => ToDto(workOrder);

    // WorkOrder entity'sini hizmet ve parça detaylarıyla birlikte WorkOrderDto'ya çevirir.
    // Web panelleri ve API response modelleri bu DTO'yu kullanır.
    private static WorkOrderDto ToDto(WorkOrder workOrder)
        => new(
            workOrder.Id,
            workOrder.WorkOrderNo,
            workOrder.AppointmentId,
            workOrder.Appointment.VehicleVin,
            workOrder.Appointment.Vehicle.Plate,
            workOrder.Appointment.Vehicle.Model,
            workOrder.Appointment.CustomerId,
            workOrder.Appointment.Customer.FullName,
            workOrder.AdvisorId,
            workOrder.Advisor.FullName,
            workOrder.TechnicianId,
            workOrder.Technician?.FullName,
            workOrder.Status,
            workOrder.FaultDescription,
            workOrder.TechnicalNotes,
            workOrder.LaborTotal,
            workOrder.PartsTotal,
            workOrder.TotalAmount,
            workOrder.IsLocked,
            workOrder.CreatedAt,
            workOrder.CompletedAt,
            workOrder.ClosedAt,
            workOrder.Services.OrderBy(x => x.Id).Select(x => new WorkOrderServiceDto(x.Id, x.ServiceId, x.Service.ServiceName, x.Quantity, x.UnitPrice, x.LineTotal)).ToList(),
            workOrder.PartUsages.OrderBy(x => x.Id).Select(x => new PartUsageDto(x.Id, x.SparePartId, x.SparePart.PartName, x.Quantity, x.UnitPrice, x.LineTotal, x.CreatedAt, x.UsedByTechnicianId, x.UsedByTechnician.FullName)).ToList());
}

// ServiceCatalogService, iş emirlerine eklenen hizmet katalog kayıtlarını yönetir.
// Admin/Danışman hizmet listeleme ve Admin hizmet yönetimi ekranlarında kullanılır.
public sealed class ServiceCatalogService(VrsDbContext dbContext) : IServiceCatalogService
{
    // Aktif veya tüm hizmetleri katalog listesinden getirir.
    // Hizmet seçimi ve admin hizmet yönetimi ekranlarını besler.
    public async Task<IReadOnlyList<ServiceDto>> GetServicesAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Services.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(x => x.IsActive);
        }

        return await query.OrderBy(x => x.ServiceName)
            .Select(x => new ServiceDto(x.Id, x.ServiceName, x.Description, x.BasePrice, x.EstimatedMinutes, x.IsActive))
            .ToListAsync(cancellationToken);
    }

    // Yeni hizmet kataloğu kaydı oluşturur.
    // Admin hizmet ekleme formu tarafından kullanılır.
    public async Task<ServiceDto> CreateAsync(UpsertServiceRequest request, CancellationToken cancellationToken = default)
    {
        var service = new ServiceEntity
        {
            ServiceName = request.ServiceName.Trim(),
            Description = request.Description,
            BasePrice = request.BasePrice,
            EstimatedMinutes = request.EstimatedMinutes,
            IsActive = request.IsActive
        };

        dbContext.Services.Add(service);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(service);
    }

    // Mevcut hizmetin ad, açıklama, fiyat ve süre bilgisini günceller.
    // Admin hizmet düzenleme işlemleri için kullanılır.
    public async Task<ServiceDto> UpdateAsync(int id, UpsertServiceRequest request, CancellationToken cancellationToken = default)
    {
        var service = await dbContext.Services.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Hizmet bulunamadi.");

        service.ServiceName = request.ServiceName.Trim();
        service.Description = request.Description;
        service.BasePrice = request.BasePrice;
        service.EstimatedMinutes = request.EstimatedMinutes;
        service.IsActive = request.IsActive;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(service);
    }

    // Hizmeti fiziksel silmek yerine pasif hale getirir.
    // Admin hizmet pasifleştirme butonu tarafından kullanılır.
    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var service = await dbContext.Services.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Hizmet bulunamadi.");
        service.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // Service entity'sini katalog ekranları için ServiceDto modeline dönüştürür.
    // Entity'nin doğrudan dış katmanlara açılmasını engeller.
    private static ServiceDto ToDto(ServiceEntity service)
        => new(service.Id, service.ServiceName, service.Description, service.BasePrice, service.EstimatedMinutes, service.IsActive);
}

// SparePartService, yedek parça katalog ve stok yönetimi işlemlerini yürütür.
// Admin stok yönetimi ve usta parça arama akışlarında kullanılır.
public sealed class SparePartService(VrsDbContext dbContext) : ISparePartService
{
    // Yedek parçaları isteğe bağlı arama kelimesi ve aktiflik filtresiyle listeler.
    // Admin stok ekranı ve usta parça arama alanı bu metodu kullanır.
    public async Task<IReadOnlyList<SparePartDto>> GetSparePartsAsync(string? keyword = null, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = dbContext.SpareParts.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(x => x.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var normalized = keyword.Trim();
            query = query.Where(x => x.PartName.Contains(normalized) || (x.PartCode != null && x.PartCode.Contains(normalized)));
        }

        var parts = await query.OrderBy(x => x.PartName).ToListAsync(cancellationToken);
        return parts.Select(ToDto).ToList();
    }

    // Tek bir yedek parçayı id değerine göre getirir.
    // Admin yedek parça düzenleme sayfası için kullanılır.
    public async Task<SparePartDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var part = await dbContext.SpareParts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Yedek parca bulunamadi.");
        return ToDto(part);
    }

    // Kritik stok seviyesindeki parçaları listeler.
    // Admin dashboard ve stok uyarıları için kullanılır.
    public async Task<IReadOnlyList<SparePartDto>> GetCriticalAsync(CancellationToken cancellationToken = default)
    {
        var parts = await dbContext.SpareParts.AsNoTracking()
            .Where(x => x.IsActive && (x.StockQuantity < 5 || x.StockQuantity < x.CriticalThreshold))
            .OrderBy(x => x.StockQuantity)
            .ToListAsync(cancellationToken);
        return parts.Select(ToDto).ToList();
    }

    // Yeni yedek parça kaydı oluşturur ve kod tekilliğini kontrol eder.
    // Admin spareparts ekranındaki parça ekleme formu tarafından kullanılır.
    public async Task<SparePartDto> CreateAsync(UpsertSparePartRequest request, CancellationToken cancellationToken = default)
    {
        ValidateSparePartRequest(request);
        await EnsurePartCodeUniqueAsync(null, request.PartCode, cancellationToken);
        var part = new SparePart
        {
            PartName = request.PartName.Trim(),
            PartCode = NormalizePartCode(request.PartCode),
            StockQuantity = request.StockQuantity,
            UnitPrice = request.UnitPrice,
            CriticalThreshold = request.CriticalThreshold,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        if (part.StockQuantity < 0)
        {
            throw new BusinessRuleException("Stok negatif olamaz.");
        }

        dbContext.SpareParts.Add(part);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(part);
    }

    // Yedek parça ad, kod, stok, fiyat ve eşik değerini günceller.
    // Admin düzenleme sayfasında validation ve kod tekilliği kontrollerini uygular.
    public async Task<SparePartDto> UpdateAsync(int id, UpsertSparePartRequest request, CancellationToken cancellationToken = default)
    {
        ValidateSparePartRequest(request);
        var part = await dbContext.SpareParts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Yedek parca bulunamadi.");

        await EnsurePartCodeUniqueAsync(id, request.PartCode, cancellationToken);
        part.PartName = request.PartName.Trim();
        part.PartCode = NormalizePartCode(request.PartCode);
        part.StockQuantity = request.StockQuantity;
        part.UnitPrice = request.UnitPrice;
        part.CriticalThreshold = request.CriticalThreshold;
        part.IsActive = request.IsActive;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(part);
    }

    // Yedek parçanın stok miktarını pozitif bir miktar kadar artırır.
    // Admin stok artırma formu tarafından kullanılır.
    public async Task<SparePartDto> IncreaseStockAsync(int id, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            throw new BusinessRuleException("Stok artis miktari pozitif olmalidir.");
        }

        var part = await dbContext.SpareParts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Yedek parca bulunamadi.");

        part.StockQuantity += quantity;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(part);
    }

    // Yedek parçayı fiziksel silmek yerine pasif hale getirir.
    // Admin stok yönetimi silme/pasifleştirme işlemleri için kullanılır.
    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var part = await dbContext.SpareParts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Yedek parca bulunamadi.");
        part.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // Parça kodunun başka bir aktif veya pasif kayıt tarafından kullanılmadığını kontrol eder.
    // Parça ekleme ve güncelleme işlemlerinde benzersizliği sağlar.
    private async Task EnsurePartCodeUniqueAsync(int? id, string? partCode, CancellationToken cancellationToken)
    {
        var normalized = NormalizePartCode(partCode);
        if (normalized is null)
        {
            return;
        }

        var exists = await dbContext.SpareParts.AnyAsync(x => x.PartCode == normalized && (!id.HasValue || x.Id != id.Value), cancellationToken);
        if (exists)
        {
            throw new BusinessRuleException("Bu parca kodu zaten kullaniliyor.");
        }
    }

    // Parça kodunu boşsa null, doluysa büyük harfli standart formata çevirir.
    // Kod karşılaştırmalarında tutarlı veri kullanılmasını sağlar.
    private static string? NormalizePartCode(string? partCode)
        => string.IsNullOrWhiteSpace(partCode) ? null : partCode.Trim().ToUpperInvariant();

    // Yedek parça form verilerinin zorunlu ve negatif değer kurallarını doğrular.
    // Admin parça ekleme ve düzenleme işlemlerinde anlaşılır validation hatası üretir.
    private static void ValidateSparePartRequest(UpsertSparePartRequest request)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(request.PartName))
        {
            errors.Add("Parca adi bos olamaz.");
        }

        if (string.IsNullOrWhiteSpace(request.PartCode))
        {
            errors.Add("Parca kodu bos olamaz.");
        }

        if (request.StockQuantity < 0)
        {
            errors.Add("Stok negatif olamaz.");
        }

        if (request.UnitPrice < 0)
        {
            errors.Add("Fiyat negatif olamaz.");
        }

        if (request.CriticalThreshold < 0)
        {
            errors.Add("Stok esik degeri negatif olamaz.");
        }

        if (errors.Count > 0)
        {
            throw new AppValidationException("Yedek parca bilgileri gecersiz.", errors);
        }
    }

    // SparePart entity'sini stok ekranları ve API response için SparePartDto'ya dönüştürür.
    // Kritik stok bilgisini hesaplanmış alan olarak ekler.
    private static SparePartDto ToDto(SparePart part)
        => new(part.Id, part.PartName, part.PartCode, part.StockQuantity, part.UnitPrice, part.CriticalThreshold,
            part.StockQuantity < 5 || part.StockQuantity < part.CriticalThreshold, part.IsActive, part.CreatedAt);
}

// InvoiceService, tamamlanan iş emirleri için fatura oluşturma ve görüntüleme işlemlerini yönetir.
// Danışman fatura kesme akışı ve müşteri fatura ekranları bu servisi kullanır.
public sealed class InvoiceService(VrsDbContext dbContext) : IInvoiceService
{
    // Kullanıcı rolüne göre fatura listesini getirir.
    // Müşteri kendi faturalarını, Admin/Danışman tüm faturaları görüntüler.
    public async Task<IReadOnlyList<InvoiceDto>> GetInvoicesAsync(CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        var query = InvoiceGraph().AsNoTracking();
        if (user.IsCustomer)
        {
            query = query.Where(x => x.WorkOrder.Appointment.CustomerId == user.Id);
        }
        else if (user.IsTechnician)
        {
            query = query.Where(x => x.WorkOrder.TechnicianId == user.Id);
        }
        else if (!user.IsAdminOrAdvisor)
        {
            throw new ForbiddenException("Faturalara erisim yetkiniz yok.");
        }

        return await query.OrderByDescending(x => x.IssueDate).Select(x => ToDtoProjection(x)).ToListAsync(cancellationToken);
    }

    // Faturayı id ile getirir ve görüntüleme yetkisini kontrol eder.
    // Fatura detay sayfaları ve API detay endpoint'i tarafından kullanılır.
    public async Task<InvoiceDto> GetByIdAsync(int id, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        var invoice = await InvoiceGraph().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException("Fatura bulunamadi.");
        EnsureCanView(invoice, user);
        return ToDto(invoice);
    }

    // İş emri id değerine bağlı faturayı getirir.
    // İş emri üzerinden fatura sorgulama API akışında kullanılır.
    public async Task<InvoiceDto> GetByWorkOrderIdAsync(int workOrderId, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        var invoice = await InvoiceGraph().AsNoTracking().SingleOrDefaultAsync(x => x.WorkOrderId == workOrderId, cancellationToken)
            ?? throw new NotFoundException("Fatura bulunamadi.");
        EnsureCanView(invoice, user);
        return ToDto(invoice);
    }

    // Tamamlanmış iş emri için fatura oluşturur, KDV hesaplar ve iş emrini kilitler.
    // Danışman/Admin fatura oluşturma işlemi transaction içinde yürütülür.
    public async Task<InvoiceDto> GenerateAsync(int workOrderId, CurrentUserContext user, CancellationToken cancellationToken = default)
    {
        if (!user.IsAdminOrAdvisor)
        {
            throw new ForbiddenException("Fatura sadece danisman veya admin tarafindan kesilebilir.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var workOrder = await dbContext.WorkOrders
            .Include(x => x.Services)
            .Include(x => x.PartUsages)
            .SingleOrDefaultAsync(x => x.Id == workOrderId, cancellationToken)
            ?? throw new NotFoundException("Is emri bulunamadi.");

        if (workOrder.Status != WorkOrderStatus.Tamamlandi)
        {
            throw new BusinessRuleException("Fatura sadece tamamlanmis is emri icin olusturulabilir.");
        }

        if (await dbContext.Invoices.AnyAsync(x => x.WorkOrderId == workOrderId, cancellationToken))
        {
            throw new BusinessRuleException("Bu is emri icin fatura zaten olusturulmus.");
        }

        workOrder.LaborTotal = workOrder.Services.Sum(x => x.LineTotal);
        workOrder.PartsTotal = workOrder.PartUsages.Sum(x => x.LineTotal);
        workOrder.TotalAmount = workOrder.LaborTotal + workOrder.PartsTotal;

        var subTotal = workOrder.TotalAmount;
        var vatRate = 20m;
        var invoice = new Invoice
        {
            InvoiceNo = await NextInvoiceNoAsync(cancellationToken),
            WorkOrderId = workOrder.Id,
            IssueDate = DateTime.UtcNow,
            SubTotal = subTotal,
            VatRate = vatRate,
            VatAmount = Math.Round(subTotal * vatRate / 100m, 2),
            GrandTotal = Math.Round(subTotal + (subTotal * vatRate / 100m), 2),
            IsFinalized = true,
            CreatedByAdvisorId = user.Id
        };

        workOrder.Status = WorkOrderStatus.Faturalandi;
        workOrder.IsLocked = true;
        dbContext.Invoices.Add(invoice);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToDto(await LoadInvoiceAsync(invoice.Id, cancellationToken));
    }

    // Fatura sorgularında iş emri, müşteri, araç, hizmet ve parça ilişkilerini dahil eder.
    // Fatura detay DTO'sunun eksiksiz hazırlanmasını sağlar.
    private IQueryable<Invoice> InvoiceGraph()
        => dbContext.Invoices
            .Include(x => x.CreatedByAdvisor)
            .Include(x => x.WorkOrder).ThenInclude(x => x.Appointment).ThenInclude(x => x.Vehicle)
            .Include(x => x.WorkOrder).ThenInclude(x => x.Appointment).ThenInclude(x => x.Customer)
            .Include(x => x.WorkOrder).ThenInclude(x => x.Services).ThenInclude(x => x.Service)
            .Include(x => x.WorkOrder).ThenInclude(x => x.PartUsages).ThenInclude(x => x.SparePart)
            .Include(x => x.WorkOrder).ThenInclude(x => x.PartUsages).ThenInclude(x => x.UsedByTechnician)
            .AsSplitQuery();

    // Faturayı detay grafiğiyle yeniden yükler.
    // Fatura üretimi sonrası güncel response oluşturmak için kullanılır.
    private async Task<Invoice> LoadInvoiceAsync(int id, CancellationToken cancellationToken)
        => await InvoiceGraph().SingleAsync(x => x.Id == id, cancellationToken);

    // Yıla göre sıradaki fatura numarasını üretir.
    // Fatura oluşturma sırasında FTR-yyyy-0001 formatını sağlar.
    private async Task<string> NextInvoiceNoAsync(CancellationToken cancellationToken)
    {
        var year = DateTime.UtcNow.Year;
        var count = await dbContext.Invoices.CountAsync(x => x.IssueDate.Year == year, cancellationToken) + 1;
        return $"FTR-{year}-{count:0000}";
    }

    // Faturanın mevcut kullanıcı tarafından görüntülenip görüntülenemeyeceğini kontrol eder.
    // Müşteri ve usta veri erişim sınırlarını korur.
    private static void EnsureCanView(Invoice invoice, CurrentUserContext user)
    {
        if (user.IsAdminOrAdvisor ||
            (user.IsCustomer && invoice.WorkOrder.Appointment.CustomerId == user.Id) ||
            (user.IsTechnician && invoice.WorkOrder.TechnicianId == user.Id))
        {
            return;
        }

        throw new ForbiddenException("Bu faturaya erisim yetkiniz yok.");
    }

    // EF projection içinde Invoice entity'sini DTO'ya dönüştürmek için kullanılır.
    // Fatura liste ve detay mapping mantığını ortaklaştırır.
    private static InvoiceDto ToDtoProjection(Invoice invoice) => ToDto(invoice);

    // Invoice entity'sini hizmet ve parça kalemleriyle birlikte InvoiceDto modeline çevirir.
    // Web fatura detayları ve API response'ları bu modeli kullanır.
    private static InvoiceDto ToDto(Invoice invoice)
        => new(
            invoice.Id,
            invoice.InvoiceNo,
            invoice.WorkOrderId,
            invoice.WorkOrder.WorkOrderNo,
            invoice.WorkOrder.Appointment.Customer.FullName,
            invoice.WorkOrder.Appointment.VehicleVin,
            invoice.WorkOrder.Appointment.Vehicle.Plate,
            invoice.IssueDate,
            invoice.SubTotal,
            invoice.VatRate,
            invoice.VatAmount,
            invoice.GrandTotal,
            invoice.IsFinalized,
            invoice.CreatedByAdvisor.FullName,
            invoice.WorkOrder.Services.OrderBy(x => x.Id).Select(x => new WorkOrderServiceDto(x.Id, x.ServiceId, x.Service.ServiceName, x.Quantity, x.UnitPrice, x.LineTotal)).ToList(),
            invoice.WorkOrder.PartUsages.OrderBy(x => x.Id).Select(x => new PartUsageDto(x.Id, x.SparePartId, x.SparePart.PartName, x.Quantity, x.UnitPrice, x.LineTotal, x.CreatedAt, x.UsedByTechnicianId, x.UsedByTechnician.FullName)).ToList());
}

// ReportService, admin dashboard ve rapor ekranları için aggregate verileri hazırlar.
// Gelir, servis hacmi, kritik stok ve teknisyen performansı sorgularını içerir.
public sealed class ReportService(VrsDbContext dbContext) : IReportService
{
    // Admin dashboard için aylık iş emri, gelir, stok ve son kayıt özetlerini hazırlar.
    // Performans için AsNoTracking ve aggregate sorgular kullanır.
    public async Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1);

        var totalWorkOrders = await dbContext.WorkOrders.AsNoTracking()
            .CountAsync(x => x.CreatedAt >= monthStart, cancellationToken);
        var revenue = await dbContext.Invoices.AsNoTracking()
            .Where(x => x.IssueDate >= monthStart)
            .SumAsync(x => x.GrandTotal, cancellationToken);
        var criticalStock = await dbContext.SpareParts.AsNoTracking()
            .CountAsync(x => x.IsActive && (x.StockQuantity < 5 || x.StockQuantity < x.CriticalThreshold), cancellationToken);
        var pendingAppointments = await dbContext.Appointments.AsNoTracking()
            .CountAsync(x => x.Status == AppointmentStatus.Beklemede, cancellationToken);

        var recentWorkOrders = await dbContext.WorkOrders.AsNoTracking()
            .Include(x => x.Appointment).ThenInclude(x => x.Customer)
            .OrderByDescending(x => x.CreatedAt)
            .Take(8)
            .Select(x => new WorkOrderSummaryDto(x.Id, x.WorkOrderNo, x.Appointment.Customer.FullName, x.Status, x.CreatedAt, x.TotalAmount))
            .ToListAsync(cancellationToken);

        var recentInvoices = await dbContext.Invoices.AsNoTracking()
            .Include(x => x.WorkOrder).ThenInclude(x => x.Appointment).ThenInclude(x => x.Customer)
            .OrderByDescending(x => x.IssueDate)
            .Take(8)
            .Select(x => new InvoiceSummaryDto(x.Id, x.InvoiceNo, x.WorkOrder.Appointment.Customer.FullName, x.IssueDate, x.GrandTotal))
            .ToListAsync(cancellationToken);

        return new DashboardDto(
            totalWorkOrders,
            revenue,
            criticalStock,
            pendingAppointments,
            await GetMonthlyServiceVolumeAsync(cancellationToken),
            await GetTopUsedPartsAsync(cancellationToken),
            recentWorkOrders,
            recentInvoices);
    }

    // Son aylara ait iş emri hacmini ay bazında gruplar.
    // Dashboard grafik verisi olarak kullanılır.
    public async Task<IReadOnlyList<MonthlyServiceVolumeDto>> GetMonthlyServiceVolumeAsync(CancellationToken cancellationToken = default)
    {
        var since = DateTime.UtcNow.AddMonths(-11);
        return await dbContext.WorkOrders.AsNoTracking()
            .Where(x => x.CreatedAt >= since)
            .GroupBy(x => new { x.CreatedAt.Year, x.CreatedAt.Month })
            .OrderBy(x => x.Key.Year).ThenBy(x => x.Key.Month)
            .Select(x => new MonthlyServiceVolumeDto(x.Key.Year, x.Key.Month, x.Count()))
            .ToListAsync(cancellationToken);
    }

    // En çok kullanılan yedek parçaları miktar ve toplam tutar bilgisiyle listeler.
    // Admin dashboard üzerindeki popüler parça tablosunu besler.
    public async Task<IReadOnlyList<TopUsedPartDto>> GetTopUsedPartsAsync(CancellationToken cancellationToken = default)
        => await dbContext.PartUsages.AsNoTracking()
            .Include(x => x.SparePart)
            .GroupBy(x => x.SparePart.PartName)
            .OrderByDescending(x => x.Sum(p => p.Quantity))
            .Take(10)
            .Select(x => new TopUsedPartDto(x.Key, x.Sum(p => p.Quantity), x.Sum(p => p.LineTotal)))
            .ToListAsync(cancellationToken);

    // Faturaları ay bazında gruplayarak gelir raporu üretir.
    // Admin raporlama endpoint'i ve rapor ekranı için kullanılır.
    public async Task<IReadOnlyList<RevenueDto>> GetRevenueAsync(CancellationToken cancellationToken = default)
    {
        var since = DateTime.UtcNow.AddMonths(-11);
        return await dbContext.Invoices.AsNoTracking()
            .Where(x => x.IssueDate >= since)
            .GroupBy(x => new { x.IssueDate.Year, x.IssueDate.Month })
            .OrderBy(x => x.Key.Year).ThenBy(x => x.Key.Month)
            .Select(x => new RevenueDto(x.Key.Year, x.Key.Month, x.Sum(i => i.GrandTotal)))
            .ToListAsync(cancellationToken);
    }

    // Ustaların tamamladığı iş emirlerini sayarak performans raporu hazırlar.
    // Admin teknisyen performansı raporlarında kullanılır.
    public async Task<IReadOnlyList<TechnicianPerformanceDto>> GetTechnicianPerformanceAsync(CancellationToken cancellationToken = default)
        => await dbContext.WorkOrders.AsNoTracking()
            .Where(x => x.TechnicianId != null && x.CompletedAt != null)
            .Include(x => x.Technician)
            .GroupBy(x => new { x.TechnicianId, x.Technician!.FirstName, x.Technician.LastName })
            .OrderByDescending(x => x.Count())
            .Select(x => new TechnicianPerformanceDto(x.Key.TechnicianId!.Value, x.Key.FirstName + " " + x.Key.LastName, x.Count()))
            .ToListAsync(cancellationToken);
}
