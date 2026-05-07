using BlackHat.Vrs.Infrastructure;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Web projesinin EF Core, servis ve repository bağımlılıklarını kaydeder.
// MVC controllerları domain işlemlerine bu servisler üzerinden erişir.
builder.Services.AddVrsInfrastructure(builder.Configuration);
builder.Services.AddControllersWithViews();
// MVC arayüzü için cookie authentication yapılandırılır.
// Login, access denied ve oturum süresi ayarları burada tanımlanır.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/auth/login";
        options.AccessDeniedPath = "/auth/access-denied";
        options.ExpireTimeSpan = TimeSpan.FromHours(4);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Development ortamında migrationları uygular ve demo seed verisini oluşturur.
    // İlk çalıştırmada LocalDB veritabanının hazır olmasını sağlar.
    await app.Services.InitializeVrsDatabaseAsync();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// MVC controller/action route yapısını tanımlar.
// Varsayılan giriş Home/Index olup kullanıcıyı rolüne göre ilgili panele yönlendirir.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
