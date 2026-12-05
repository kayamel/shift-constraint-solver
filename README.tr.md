# shift-constraint-solver

[English Documentation](README.md)

![Vardiya Kısıt Çözücü Demo Çıktısı](docs/demo_preview.png)

C# (.NET 8) ile yazılmış haftalık bir vardiya planlayıcısıdır. Pazartesi'den Pazar'a Gündüz ve Gece vardiyalarını, belirlenen personel kuralları altında atar. Çoğu çizelgeleme aracı kural çakışmasında yalnızca "çözüm yok" hatası verir. Bu çözücü, çözüm varsa geçerli bir çizelge döndürür; yoksa kural bazlı bir eleme raporu döndürür: doldurulamayan vardiyayı ve en ileri giden arama yolunda her adayın hangi kural nedeniyle elendiğini listeler. Rapor elemeleri listeler; tek bir kök neden belirlediğini iddia etmez.

## Temel Vardiya Kuralları

Çözücü dört kuralı zorunlu tutar:

1. **Aynı gün çift vardiya yok.** Bir personel aynı gün hem Gündüz hem Gece vardiyasında çalışamaz.
2. **Gece vardiyasından sonra dinlenme.** Gece vardiyasında çalışan personel ertesi gün Gündüz vardiyasında çalışamaz.
3. **Haftalık vardiya limiti.** Her personelin haftalık en fazla çalışabileceği vardiya sayısı vardır.
4. **Müsaitlik.** Her personelin çalışamayacağı (gün, vardiya) çiftlerinden oluşan bir izin listesi vardır.

Ayrıca her vardiya için gereken personel sayısı belirlenir. Her vardiya tam olarak bu sayıda kişiyle doldurulur.

## Nasıl Çalışır

**Geri izlemeli arama (backtracking).** Vardiyalar sırayla ziyaret edilir: Pazartesi Gündüz, Pazartesi Gece, Salı Gündüz ve Pazar Gece'ye kadar böyle devam eder. Her vardiya için dört kuralı geçen personel toplanır, gereken sayıdaki her kombinasyon denenir (önce en az yüklü personel) ve bir sonraki vardiyaya geçilir. Sonraki bir vardiya doldurulamazsa son seçim geri alınır ve sıradaki kombinasyon denenir.

**Kalan kapasite budaması.** Bir vardiyaya girmeden önce çözücü, tüm personelin kalan haftalık vardiya hakkını toplar ve haftanın geri kalanı için gereken personel sayısıyla karşılaştırır. Hak daha azsa o dal başarılı olamaz ve arama o dalı keşfetmeden hemen geri döner.

**Açıklanabilir başarısızlık raporu (`FailureReport`).** Arama tükendiğinde sonuç, çizelge yerine bir `FailureReport` taşır. Çözücü arama sırasında, ulaştığı ve dolduramadığı en ileri vardiyanın bir kaydını tutar. Kayıt şunları içerir:

- gün ve vardiya (`Day`, `Shift` ve okunabilir `SlotName`, örneğin "Cuma Gece")
- gereken personel sayısı (`Required`) ve hâlâ uygun olan personelin adları (`Eligible`)
- elenen her personel için bir `Rejection`, yani elenme nedeni (`Rejections`)
- isteğe bağlı `Note`: dal kapasite budaması ile kesildiğinde, kalan kapasiteyi ve karşılanamayan ihtiyacı belirtir

Rapor, en ileri giden arama yolunu anlatır. Önceki seçimlere bağlı nedenler (haftalık limit dolması, aynı gün çakışması, dinlenme kuralı) o yolu yansıtır. İzin nedenleri ve vardiyanın doldurulamayacağı bilgisi ise bu yola bağlı değildir.

## Proje Yapısı

```
shift-constraint-solver/
  ShiftPlanner.sln
  src/
    ShiftPlanner.csproj
    Models.cs          Employee, Shift, Rejection, FailureReport, SolveResult
    ShiftSolver.cs     Kapasite budamalı geri izlemeli çözücü
  tests/
    ShiftSolverTests.cs   xUnit testleri
  demo/
    Program.cs         İki senaryoyu çalıştıran konsol uygulaması
```

- `src/`: Çözücü ve modeller. .NET 8 temel kütüphanesi dışında bağımlılığı yoktur.
- `tests/`: Geçerli çizelgeleri, kural uygulamasını, başarısızlık raporlarını, sınır durumlarını (personel yok, gereken sayı ekipten büyük, aynı gün çakışması) ve hızlı başarısız olması gereken büyük imkânsız bir girdiyi kapsar.
- `demo/`: Biri çözülebilir, biri çözülemez iki senaryoyu çalıştırıp sonuçları yazdırır.

## Başlarken

.NET 8 SDK veya üstü gerekir.

```
dotnet test
dotnet run --project demo
```

`dotnet test` xUnit testlerini çalıştırır. `dotnet run --project demo` iki demo senaryosunu yazdırır.

Çözücü şöyle çağrılır:

```csharp
SolveResult result = ShiftSolver.Solve(employees, minStaff);

if (result.Success)
    // result.Schedule, (gün, vardiya) çiftini atanan personel adlarına eşler
else
    Console.WriteLine(result.Failure); // FailureReport
```

`minStaff`, `(gün, vardiya)` çiftini gereken sayıya eşler; 0 Pazartesi, 6 Pazar'dır. Eksik giriş, o vardiya için personel gerekmediği anlamına gelir.

## Örnek Çıktılar

Senaryo 1: geçerli haftalık çizelge. Beş personel; her Gündüz vardiyasında iki, her Gece vardiyasında bir kişi.

```
Senaryo 1: Geçerli haftalık çizelge

Gün        Gündüz              Gece        
Pazartesi  Melisa, Esra        Zeynep      
Salı       Ayşe, Nisa          Melisa      
Çarşamba   Esra, Zeynep        Nisa        
Perşembe   Ayşe, Melisa        Esra        
Cuma       Zeynep, Ayşe        Nisa        
Cumartesi  Esra, Zeynep        Melisa      
Pazar      Ayşe, Nisa          Melisa      

Haftalık vardiya sayısı:
  Melisa  5 / 5
  Esra    4 / 5
  Zeynep  4 / 5
  Ayşe    4 / 5
  Nisa    4 / 5
```

Senaryo 2: Cuma Gündüz dört, Cuma Gece iki kişi gerektirir. Melisa ve Esra Cuma Gece izinlidir; bu yüzden Gece için en fazla bir kişi boşta kalır.

```
Senaryo 2: Cuma Gece vardiyası doldurulamıyor

Cuma Gece doldurulamadı: 2 kişi gerekli, 1 uygun aday var.
  Melisa: izinli
  Esra: izinli
  Ayşe: aynı gün Gündüz vardiyasına yazılı
  Nisa: aynı gün Gündüz vardiyasına yazılı
```

### Örnek Senaryo İzi

Vardiya: Cuma Gece. Gereken: 2. Uygun aday: 1.

```
Atanan (2 kişiden 1'i):  Zeynep     dört kuralı da geçiyor
Atanamayanlar:
  Melisa            kural 4, müsaitlik: Cuma Gece izinli
  Esra              kural 4, müsaitlik: Cuma Gece izinli
  Ayşe              kural 1, aynı gün çift vardiya: Cuma Gündüz'e yazılı
  Nisa              kural 1, aynı gün çift vardiya: Cuma Gündüz'e yazılı
Sonuç: 2 pozisyon için 1 uygun aday var, Cuma Gece doldurulamaz.
```

Aynı kontroller kural 2'yi (gece vardiyasından sonra dinlenme) ve kural 3'ü (haftalık limit) de kapsar: Perşembe Gece çalışmış bir aday kural 2 altında, haftalık üst sınırına ulaşmış bir aday kural 3 altında listelenir. Çözücü kuralları sabit sırayla değerlendirir; aynı girdi her zaman aynı raporu üretir.

Melisa ve Esra müsaitlik nedeniyle elenir. Ayşe ve Nisa, en ileri giden arama yolunda Cuma Gündüz vardiyasına zaten yazılı oldukları için elenir. Cuma Gündüz'e hangi iki kişinin yazılacağı arama sırasına bağlıdır, dolayısıyla bu iki isim değişebilir; Cuma Gece'nin dolmaması değişmez.

## Mevcut Sınırlar

- Budama yalnızca toplam kalan vardiya kapasitesini, kalan gereken personel sayısıyla karşılaştırır. İzin ve dinlenme kurallarını hesaba katmaz. Toplam kapasitesi yeten ama izin veya dinlenme kuralları yüzünden sağlanamayan bir girdi, yalnızca aramanın tükenmesiyle imkânsız bulunur; büyük girdilerde bu süre üstel büyüyebilir.
- Başarısızlık raporu, birbiriyle çelişen en küçük kural kümesini değil, bulunan en ileri çıkmazı anlatır. İzin dışındaki elenme nedenleri, o yoldaki önceki atamalara bağlıdır.
- Her vardiya "en az" değil, tam olarak gereken sayıda personelle doldurulur.
- Deneme sırası sabittir (önce en az yüklü personel). Adalet veya tercih optimizasyonu yoktur.

Copyright (c) 2026 Melisa Kaya. All rights reserved.
