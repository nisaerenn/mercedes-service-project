# Mercedes-Benz Yetkili Servis Yonetim Sistemi

Mercedes-Benz yetkili servis merkezi icin hazirlanmis akademik, uc uca calisan bir servis yonetim sistemidir. Uygulama musteri arac kaydi, randevu alma, danisman onayi, is emri, usta paneli, yedek parca stok kullanimi, otomatik fatura, admin raporlari, JWT API ve rol bazli web panellerini icerir.

Resmi Mercedes-Benz logo/gorsel/API, gercek odeme sistemi ve muhasebe entegrasyonu kullanilmaz.

## Kullanilan Teknolojiler

- .NET 8
- ASP.NET Core Web API
- ASP.NET Core MVC/Razor Views
- Entity Framework Core 8
- SQL Server LocalDB
- JWT Bearer Authentication
- Cookie Authentication for MVC UI
- Role-based Authorization: `Admin`, `Danisman`, `Usta`, `Musteri`
- Bootstrap 5
- Swagger/OpenAPI
- xUnit

## Gereksinimler

- .NET 8 SDK veya daha yeni uyumlu SDK
- Visual Studio 2022, Rider veya VS Code
- SQL Server LocalDB, SQL Server Express veya SQL Server
- `dotnet-ef` CLI araci
- Opsiyonel: DBeaver veya SQL Server Management Studio

`dotnet-ef` yoksa:

```powershell
dotnet tool install --global dotnet-ef
```

## Projeyi Klonlama

```bash
git clone <repository-url>
cd BlackHatProje
```

## Connection String

Connection string su dosyalarda bulunur:

- `src/BlackHat.Vrs.Web/appsettings.json`
- `src/BlackHat.Vrs.Web/appsettings.Development.json`
- `src/BlackHat.Vrs.Api/appsettings.json`
- `src/BlackHat.Vrs.Api/appsettings.Development.json`

Varsayilan LocalDB connection string:

```text
Server=(localdb)\MSSQLLocalDB;Database=BlackHatVrsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True
```

Farkli SQL Server kullanacaksan `Server` ve gerekirse authentication bilgisini kendi ortamına gore guncelle.

## Kurulum ve Calistirma

NuGet paketlerini yukle:

```powershell
dotnet restore
```

Projeyi derle:

```powershell
dotnet build
```

Veritabanini migration ile olustur/guncelle:

```powershell
dotnet ef database update --project src\BlackHat.Vrs.Infrastructure\BlackHat.Vrs.Infrastructure.csproj --startup-project src\BlackHat.Vrs.Web\BlackHat.Vrs.Web.csproj
```

Web uygulamasini calistir:

```powershell
dotnet run --project src\BlackHat.Vrs.Web\BlackHat.Vrs.Web.csproj
```

Tarayicida ac:

```text
http://localhost:5008
```

API ve Swagger icin:

```powershell
dotnet run --project src\BlackHat.Vrs.Api\BlackHat.Vrs.Api.csproj
```

Swagger:

```text
http://localhost:5190/swagger
```

## Migration Komutlari

Yeni migration olusturmak gerekirse:

```powershell
dotnet ef migrations add MigrationName --project src\BlackHat.Vrs.Infrastructure\BlackHat.Vrs.Infrastructure.csproj --startup-project src\BlackHat.Vrs.Web\BlackHat.Vrs.Web.csproj --output-dir Migrations
```

Migrationlari veritabanina uygulamak icin:

```powershell
dotnet ef database update --project src\BlackHat.Vrs.Infrastructure\BlackHat.Vrs.Infrastructure.csproj --startup-project src\BlackHat.Vrs.Web\BlackHat.Vrs.Web.csproj
```

## Demo Kullanici Bilgileri

Seed data otomatik olusturulur. Manuel kullanici olusturman gerekmez.

| Role | Email | Password |
| --- | --- | --- |
| Admin | `admin@blackhat.local` | `Admin123!` |
| Danisman | `danisman@blackhat.local` | `Danisman123!` |
| Usta 1 | `usta1@blackhat.local` | `Usta123!` |
| Usta 2 | `usta2@blackhat.local` | `Usta123!` |
| Musteri | `musteri@blackhat.local` | `Musteri123!` |

## Proje Yapisi

```text
/src
  /BlackHat.Vrs.Domain          Entity, enum ve temel kurallar
  /BlackHat.Vrs.Application     DTO, interface ve exception tipleri
  /BlackHat.Vrs.Infrastructure  EF Core DbContext, migration, seed ve servisler
  /BlackHat.Vrs.Api             JWT Web API controllerlari ve Swagger
  /BlackHat.Vrs.Web             MVC/Razor Bootstrap web arayuzu
/tests
  /BlackHat.Vrs.Tests           xUnit is kurali testleri
```

## Testler

```powershell
dotnet test
```

Testler VIN dogrulama, musteri veri izolasyonu, usta aktif is emri limiti, stok kurallari, fatura kilitleme ve randevu slot kurallarini kapsar.

## Sık Karsilasilan Hatalar

### `dotnet ef` bulunamadi

```powershell
dotnet tool install --global dotnet-ef
```

Terminali yeniden acman gerekebilir.

### LocalDB bulunamadi veya baslamadi

```powershell
sqllocaldb info
sqllocaldb start MSSQLLocalDB
```

LocalDB yoksa Visual Studio Installer uzerinden SQL Server Express LocalDB bilesenini kur.

### Login oluyor ama yetkisiz sayfasina dusuyor

Cookie temizle veya tarayicida gizli pencere kullan. Rol claimleri seed data ile gelir; eski cookie yanlis claim tasiyor olabilir.

### Veritabani eski kaldi

```powershell
dotnet ef database update --project src\BlackHat.Vrs.Infrastructure\BlackHat.Vrs.Infrastructure.csproj --startup-project src\BlackHat.Vrs.Web\BlackHat.Vrs.Web.csproj
```

### Port dolu

Farkli portla calistir:

```powershell
dotnet run --project src\BlackHat.Vrs.Web\BlackHat.Vrs.Web.csproj --urls http://localhost:5010
```

## DBeaver / SSMS Notu

DBeaver'da SQL Server driver sec. LocalDB icin server degeri:

```text
(localdb)\MSSQLLocalDB
```

Database:

```text
BlackHatVrsDb
```

Authentication: Windows Authentication / Integrated Security. LocalDB'de port genellikle bos birakilir. Baglaninca tablolar `BlackHatVrsDb > Tables` altinda gorunur.

## Bilinen Sinirlar

- Demo/local veri kullanir.
- Gercek odeme veya muhasebe entegrasyonu yoktur.
- Harici Mercedes-Benz API entegrasyonu yoktur.
