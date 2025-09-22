# Test Data Documentation

Bu dizin pointr.poc uygulamasý için test data dosyalarýný içerir. Test datalarý development, testing ve API demo'larý için gerçekçi örnekler saðlar.

## ?? Data Özeti

### Tablolar ve Kayýtlar
- **Pages**: 3 test sayfasý, 2 farklý site'da
- **PageDrafts**: 9 draft versiyonu (sayfa baþýna 3'er)  
- **PagePublished**: 3 yayýnlanmýþ sayfa

### Test Site'larý
- **Site 1**: `123e4567-e89b-12d3-a456-426614174001`
  - home (3 draft, en son yayýnlandý)
  - about-us (3 draft, draft #2 yayýnlandý)
  
- **Site 2**: `123e4567-e89b-12d3-a456-426614174002`
  - contact (3 draft, en son yayýnlandý)

## ?? Kullaným Seçenekleri

### Seçenek 1: Otomatik Seeding (Development Ýçin Önerilen) ?
C# seeder development modunda otomatik çalýþýr:

1. Uygulamayý development modunda baþlat
2. Database boþsa data otomatik seed edilir
3. Console output'u kontrol et

```bash
dotnet run --environment Development
```

### Seçenek 2: Manuel SQL Çalýþtýrma
SQL script'ini direkt PostgreSQL database'ine çalýþtýr:

```bash
psql -d database_name -f TestData/seed_data.sql
```

### Seçenek 3: Programatik Seeding
Seeder'ý koddan manuel çaðýr:

```csharp
using var scope = app.Services.CreateScope();
var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
await DatabaseSeederSafe.SeedTestDataSafeAsync(context);
```

## ?? Sorun Giderme

### Yaygýn Seeding Hatalarý ve Çözümleri:

#### 1. Foreign Key Constraint Hatasý
**Hata**: `violates foreign key constraint`
**Çözüm**: `DatabaseSeederSafe` sýnýfýný kullanýn (Program.cs'de zaten aktif)

#### 2. Unique Constraint Hatasý
**Hata**: `duplicate key value violates unique constraint`
**Çözüm**: Database'i temizleyin:
```sql
DELETE FROM "public"."PagePublished";
DELETE FROM "public"."PageDrafts";  
DELETE FROM "public"."Pages";
```

#### 3. Migration Hatasý
**Hata**: `pending migrations`
**Çözüm**: Migration'larý uygulayýn:
```bash
dotnet ef database update
```

## ?? Test Data Yapýsý

### Pages Tablosu
```
ID | SiteId                                   | Slug     | IsArchived
1  | 123e4567-e89b-12d3-a456-426614174001   | home     | false
2  | 123e4567-e89b-12d3-a456-426614174001   | about-us | false  
3  | 123e4567-e89b-12d3-a456-426614174002   | contact  | false
```

### Draft Versions
Her sayfa tam olarak 3 draft versiyonuna sahip:
- Draft #1: Temel/baþlangýç içerik
- Draft #2: Geliþtirilmiþ/güncellenmiþ içerik  
- Draft #3: Premium/final içerik

### Yayýn Durumu
- Home sayfasý: Draft #3 yayýnlandý (en son)
- About Us sayfasý: Draft #2 yayýnlandý (en son deðil - workflow demo)
- Contact sayfasý: Draft #3 yayýnlandý (en son)

## ?? Örnek API Endpoint'leri

Data seed edildikten sonra bu endpoint'leri test edin:

```bash
GET /api/v1/sites/123e4567-e89b-12d3-a456-426614174001/pages
GET /api/v1/sites/123e4567-e89b-12d3-a456-426614174001/pages/home
GET /api/v1/sites/123e4567-e89b-12d3-a456-426614174001/pages/home/published
GET /api/v1/sites/123e4567-e89b-12d3-a456-426614174001/pages/home/drafts
GET /api/v1/sites/123e4567-e89b-12d3-a456-426614174001/pages/about-us/drafts
POST /api/v1/sites/123e4567-e89b-12d3-a456-426614174001/pages/about-us/drafts
PUT /api/v1/sites/123e4567-e89b-12d3-a456-426614174001/pages/home
DELETE /api/v1/sites/123e4567-e89b-12d3-a456-426614174001/pages/contact
```

## ?? Test Senaryolarý

Test datalarý bu test senaryolarýný destekler:

### 1. Temel CRUD Ýþlemleri
- Yeni sayfalar, draft'lar oluþtur
- Çeþitli durumlardaki sayfalarý oku  
- Mevcut içeriði güncelle
- Sayfalarý sil/arþivle

### 2. Ýçerik Versiyonlama
- Sayfa baþýna birden fazla draft versiyonu
- Yayýnlanmýþ vs yayýnlanmamýþ içerik
- Draft progression workflow'larý

### 3. Multi-Site Ýþlemleri
- Site'lar arasý izolasyon
- Site'a özel içerik yönetimi
- Site'lar içinde slug benzersizliði

### 4. Yayýn Workflow'larý  
- Belirli draft versiyonlarýný yayýnla
- Yayýnlanmýþ içerik cache'leme
- Yayýn geçmiþi takibi

## ??? Temizlik

Tüm test datasýný kaldýrmak için:

```sql
DELETE FROM "public"."PagePublished";
DELETE FROM "public"."PageDrafts";  
DELETE FROM "public"."Pages";

-- ID sequence'lerini sýfýrla
SELECT setval('"public"."Pages_Id_seq"', 1, false);
SELECT setval('"public"."PageDrafts_Id_seq"', 1, false);
```

## ?? Notlar

- Test datalarý yalnýzca **Development** ortamýnda otomatik seed edilir
- Pages tablosunda veri varsa seeding atlanýr
- Tüm zaman damgalarý UTC kullanýr
- Ýçerik frontend testleri için gerçekçi HTML markup içerir
- Foreign key iliþkileri düzgün þekilde korunur
- Data hem yayýnlanmýþ hem yayýnlanmamýþ içerik durumlarýný gösterir

## ? Performans Ýpuçlarý

- Development'ta ilk çalýþtýrmada seed iþlemi ~2-3 saniye sürer
- Sonraki çalýþtýrmalarda data kontrolü çok hýzlýdýr
- Production'da seeding devre dýþýdýr
- Cache temizliði otomatik yapýlýr