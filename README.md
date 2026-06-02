# Mercedes-Benz Yetkili Servis Yonetim Sistemi

Mercedes-Benz yetkili servis merkezi icin hazirlanmis, katmanli mimariye sahip akademik bir servis yonetim sistemidir. Uygulama musteri arac kaydi, servis randevusu, danisman onayi, is emri, usta paneli, yedek parca stok takibi, otomatik fatura, admin raporlari, JWT API ve rol bazli web panellerini tek bir cozumde toplar.

> Bu proje egitim amaclidir. Resmi Mercedes-Benz marka varliklari, gercek odeme sistemi veya muhasebe entegrasyonu kullanmaz.

## Projenin Amaci

Projenin amaci, bir yetkili servisteki temel operasyonlari dijital ortamda yonetebilen, rol bazli yetkilendirme ve is kurallariyla desteklenen profesyonel bir .NET uygulamasi gelistirmektir. Musteri, danisman, usta ve admin rolleri icin ayrilmis ekranlar sayesinde servis sureci randevudan faturaya kadar takip edilebilir.

## Kullanilan Teknolojiler

- .NET 8
- ASP.NET Core MVC / Razor Views
- ASP.NET Core Web API
- Entity Framework Core 8
- SQL Server LocalDB / SQL Server
- JWT Bearer Authentication
- Cookie Authentication
- Role-based Authorization: `Admin`, `Danisman`, `Usta`, `Musteri`
- Bootstrap 5
- Swagger / OpenAPI
- xUnit

## Ozellikler

- Musteri kaydi, giris ve rol bazli yonlendirme
- VIN, plaka ve Mercedes model dogrulamalariyla arac kaydi
- Musait saat kontrolu yapan randevu sistemi
- Danisman tarafindan randevu onay/red ve is emri olusturma
- Usta atama ve ustanin ayni anda tek aktif is emri alabilmesi
- Is emrine hizmet ve yedek parca ekleme
- Stok dusumu, kritik stok uyarisi ve tedarik talebi olusturma
- Tamamlanan is emrinden KDV dahil fatura uretme
- Fatura sonrasi is emri kilitleme
- Admin dashboard, gelir, servis hacmi, parca kullanimi ve usta performansi raporlari
- JWT korumali REST API ve Swagger test arayuzu
- xUnit is kurali testleri

## Kurulum Adimlari

Gereksinimler:

- .NET 8 SDK veya uyumlu daha yeni SDK
- Visual Studio 2022, Rider veya VS Code
- SQL Server LocalDB, SQL Server Express veya SQL Server
- `dotnet-ef` CLI araci

`dotnet-ef` kurulu degilse:

```bash
dotnet tool install --global dotnet-ef
```

Projeyi klonlayin:

```bash
git clone <repository-url>
cd Mercedes-Servis-BlackHatProje-Grup404-master
```

Paketleri yukleyin:

```bash
dotnet restore
```

Veritabanini olusturun veya guncelleyin:

```bash
dotnet ef database update \
  --project src/BlackHat.Vrs.Infrastructure/BlackHat.Vrs.Infrastructure.csproj \
  --startup-project src/BlackHat.Vrs.Web/BlackHat.Vrs.Web.csproj
```

Varsayilan connection string:

```text
Server=(localdb)\MSSQLLocalDB;Database=BlackHatVrsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True
```

Connection string dosyalari:

- `src/BlackHat.Vrs.Web/appsettings.json`
- `src/BlackHat.Vrs.Web/appsettings.Development.json`
- `src/BlackHat.Vrs.Api/appsettings.json`
- `src/BlackHat.Vrs.Api/appsettings.Development.json`

## Calistirma Adimlari

Web uygulamasini calistirin:

```bash
dotnet run --project src/BlackHat.Vrs.Web/BlackHat.Vrs.Web.csproj
```

Web adresi:

```text
http://localhost:5008
```

API uygulamasini calistirin:

```bash
dotnet run --project src/BlackHat.Vrs.Api/BlackHat.Vrs.Api.csproj
```

Swagger adresi:

```text
http://localhost:5190/swagger
```

Testleri calistirin:

```bash
dotnet test
```

## Demo Kullanici Bilgileri

Seed data uygulama baslangicinda otomatik olusturulur.

| Rol | E-posta | Sifre |
| --- | --- | --- |
| Admin | `admin@blackhat.local` | `Admin123!` |
| Danisman | `danisman@blackhat.local` | `Danisman123!` |
| Usta 1 | `usta1@blackhat.local` | `Usta123!` |
| Usta 2 | `usta2@blackhat.local` | `Usta123!` |
| Musteri | `musteri@blackhat.local` | `Musteri123!` |

## Ekran Goruntuleri

Ekran goruntuleri `screenshots/` klasorunde tutulur.

| Ekran | Goruntu |
| --- | --- |
| Giris | ![Giris ekrani](screenshots/login.png) |
| Kayit | ![Kayit ekrani](screenshots/register.png) |

Ek paneller icin onerilen goruntuler:

- Admin dashboard
- Musteri araclari
- Musteri randevulari
- Danisman is emirleri
- Usta is paneli
- Fatura detayi

## Klasor Yapisi

```text
.
├── src
│   ├── BlackHat.Vrs.Domain          # Entity, enum ve temel is kurallari
│   ├── BlackHat.Vrs.Application     # DTO, interface ve uygulama sozlesmeleri
│   ├── BlackHat.Vrs.Infrastructure  # EF Core, servisler, migration ve seed
│   ├── BlackHat.Vrs.Api             # JWT korumali REST API
│   └── BlackHat.Vrs.Web             # MVC/Razor web arayuzu
├── tests
│   └── BlackHat.Vrs.Tests           # xUnit is kurali testleri
├── docs                             # Rapor ve teslim notlari
├── screenshots                      # README icin ekran goruntuleri
├── BlackHatProje.sln
├── NuGet.config
└── README.md
```

## Gelistirme Onerileri

- API ve MVC icin ortak validation mesajlari daha merkezi hale getirilebilir.
- Fatura PDF cikti alma ozelligi eklenebilir.
- Tedarik talepleri icin ayrica admin onay akisi tasarlanabilir.
- Dashboard grafiklerinde JavaScript chart kutuphanesi kullanilabilir.
- SQL Server disinda SQLite veya PostgreSQL profili eklenerek farkli ortamlarda calistirma kolaylastirilabilir.
- CI pipeline ile `dotnet restore`, `dotnet build` ve `dotnet test` otomatik hale getirilebilir.

## Yapilan Iyilestirmeler

Detayli gelistirme raporu icin [docs/gelistirme-raporu.md](docs/gelistirme-raporu.md) dosyasina bakabilirsiniz.

Ozet:

- Katmanli mimari duzeni netlestirildi.
- Eski template proje ana cozumden cikarildi.
- README, dokumantasyon ve ekran goruntusu klasorleri teslim kriterlerine gore tamamlandi.
- `.gitignore` yerel, IDE ve build ciktilarini kapsayacak sekilde genisletildi.
- Mevcut is kurali testleri calistirildi ve guncel durum dogrulandi.

## Katkida Bulunanlar

- Grup 404
- Nariman Huseynov
- Eren Yildiz
- Eren Kuzu
- Yunus Emre Keyif
- Fahri Temel

## Lisans ve Not

Bu proje Yazilim Lab II Proje 3 teslimi icin hazirlanmistir. Akademik degerlendirme disinda kullanilacaksa marka, gorsel ve veri lisanslari ayrica kontrol edilmelidir.
