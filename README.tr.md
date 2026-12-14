# shift-constraint-solver

[English Documentation](README.md)

![Vardiya KÄ±sÄ±t Ã‡Ã¶zÃ¼cÃ¼ Demo Ã‡Ä±ktÄ±sÄ±](docs/demo_preview.png)

C# (.NET 8) ile yazÄ±lmÄ±ÅŸ haftalÄ±k bir vardiya planlayÄ±cÄ±sÄ±dÄ±r. Pazartesi'den Pazar'a GÃ¼ndÃ¼z ve Gece vardiyalarÄ±nÄ±, belirlenen personel kurallarÄ± altÄ±nda atar. Ã‡oÄŸu Ã§izelgeleme aracÄ± kural Ã§akÄ±ÅŸmasÄ±nda yalnÄ±zca "Ã§Ã¶zÃ¼m yok" hatasÄ± verir. Bu Ã§Ã¶zÃ¼cÃ¼, Ã§Ã¶zÃ¼m varsa geÃ§erli bir Ã§izelge dÃ¶ndÃ¼rÃ¼r; yoksa kural bazlÄ± bir eleme raporu dÃ¶ndÃ¼rÃ¼r: doldurulamayan vardiyayÄ± ve en ileri giden arama yolunda her adayÄ±n hangi kural nedeniyle elendiÄŸini listeler. Rapor elemeleri listeler; tek bir kÃ¶k neden belirlediÄŸini iddia etmez.

## Temel Vardiya KurallarÄ±

Ã‡Ã¶zÃ¼cÃ¼ dÃ¶rt kuralÄ± zorunlu tutar:

1. **AynÄ± gÃ¼n Ã§ift vardiya yok.** Bir personel aynÄ± gÃ¼n hem GÃ¼ndÃ¼z hem Gece vardiyasÄ±nda Ã§alÄ±ÅŸamaz.
2. **Gece vardiyasÄ±ndan sonra dinlenme.** Gece vardiyasÄ±nda Ã§alÄ±ÅŸan personel ertesi gÃ¼n GÃ¼ndÃ¼z vardiyasÄ±nda Ã§alÄ±ÅŸamaz.
3. **HaftalÄ±k vardiya limiti.** Her personelin haftalÄ±k en fazla Ã§alÄ±ÅŸabileceÄŸi vardiya sayÄ±sÄ± vardÄ±r.
4. **MÃ¼saitlik.** Her personelin Ã§alÄ±ÅŸamayacaÄŸÄ± (gÃ¼n, vardiya) Ã§iftlerinden oluÅŸan bir izin listesi vardÄ±r.

AyrÄ±ca her vardiya iÃ§in gereken personel sayÄ±sÄ± belirlenir. Her vardiya tam olarak bu sayÄ±da kiÅŸiyle doldurulur.

## NasÄ±l Ã‡alÄ±ÅŸÄ±r

**Geri izlemeli arama (backtracking).** Vardiyalar sÄ±rayla ziyaret edilir: Pazartesi GÃ¼ndÃ¼z, Pazartesi Gece, SalÄ± GÃ¼ndÃ¼z ve Pazar Gece'ye kadar bÃ¶yle devam eder. Her vardiya iÃ§in dÃ¶rt kuralÄ± geÃ§en personel toplanÄ±r, gereken sayÄ±daki her kombinasyon denenir (Ã¶nce en az yÃ¼klÃ¼ personel) ve bir sonraki vardiyaya geÃ§ilir. Sonraki bir vardiya doldurulamazsa son seÃ§im geri alÄ±nÄ±r ve sÄ±radaki kombinasyon denenir.

**Kalan kapasite budamasÄ±.** Bir vardiyaya girmeden Ã¶nce Ã§Ã¶zÃ¼cÃ¼, tÃ¼m personelin kalan haftalÄ±k vardiya hakkÄ±nÄ± toplar ve haftanÄ±n geri kalanÄ± iÃ§in gereken personel sayÄ±sÄ±yla karÅŸÄ±laÅŸtÄ±rÄ±r. Hak daha azsa o dal baÅŸarÄ±lÄ± olamaz ve arama o dalÄ± keÅŸfetmeden hemen geri dÃ¶ner.

**AÃ§Ä±klanabilir baÅŸarÄ±sÄ±zlÄ±k raporu (`FailureReport`).** Arama tÃ¼kendiÄŸinde sonuÃ§, Ã§izelge yerine bir `FailureReport` taÅŸÄ±r. Ã‡Ã¶zÃ¼cÃ¼ arama sÄ±rasÄ±nda, ulaÅŸtÄ±ÄŸÄ± ve dolduramadÄ±ÄŸÄ± en ileri vardiyanÄ±n bir kaydÄ±nÄ± tutar. KayÄ±t ÅŸunlarÄ± iÃ§erir:

- gÃ¼n ve vardiya (`Day`, `Shift` ve okunabilir `SlotName`, Ã¶rneÄŸin "Cuma Gece")
- gereken personel sayÄ±sÄ± (`Required`) ve hÃ¢lÃ¢ uygun olan personelin adlarÄ± (`Eligible`)
- elenen her personel iÃ§in bir `Rejection`, yani elenme nedeni (`Rejections`)
- isteÄŸe baÄŸlÄ± `Note`: dal kapasite budamasÄ± ile kesildiÄŸinde, kalan kapasiteyi ve karÅŸÄ±lanamayan ihtiyacÄ± belirtir

Rapor, en ileri giden arama yolunu anlatÄ±r. Ã–nceki seÃ§imlere baÄŸlÄ± nedenler (haftalÄ±k limit dolmasÄ±, aynÄ± gÃ¼n Ã§akÄ±ÅŸmasÄ±, dinlenme kuralÄ±) o yolu yansÄ±tÄ±r. Ä°zin nedenleri ve vardiyanÄ±n doldurulamayacaÄŸÄ± bilgisi ise bu yola baÄŸlÄ± deÄŸildir.

## Proje YapÄ±sÄ±

```
shift-constraint-solver/
  ShiftPlanner.sln
  src/
    ShiftPlanner.csproj
    Models.cs          Employee, Shift, Rejection, FailureReport, SolveResult
    ShiftSolver.cs     Kapasite budamalÄ± geri izlemeli Ã§Ã¶zÃ¼cÃ¼
  tests/
    ShiftSolverTests.cs   xUnit testleri
  demo/
    Program.cs         Ä°ki senaryoyu Ã§alÄ±ÅŸtÄ±ran konsol uygulamasÄ±
```

- `src/`: Ã‡Ã¶zÃ¼cÃ¼ ve modeller. .NET 8 temel kÃ¼tÃ¼phanesi dÄ±ÅŸÄ±nda baÄŸÄ±mlÄ±lÄ±ÄŸÄ± yoktur.
- `tests/`: GeÃ§erli Ã§izelgeleri, kural uygulamasÄ±nÄ±, baÅŸarÄ±sÄ±zlÄ±k raporlarÄ±nÄ±, sÄ±nÄ±r durumlarÄ±nÄ± (personel yok, gereken sayÄ± ekipten bÃ¼yÃ¼k, aynÄ± gÃ¼n Ã§akÄ±ÅŸmasÄ±) ve hÄ±zlÄ± baÅŸarÄ±sÄ±z olmasÄ± gereken bÃ¼yÃ¼k imkÃ¢nsÄ±z bir girdiyi kapsar.
- `demo/`: Biri Ã§Ã¶zÃ¼lebilir, biri Ã§Ã¶zÃ¼lemez iki senaryoyu Ã§alÄ±ÅŸtÄ±rÄ±p sonuÃ§larÄ± yazdÄ±rÄ±r.

## BaÅŸlarken

.NET 8 SDK veya Ã¼stÃ¼ gerekir.

```
dotnet test
dotnet run --project demo
```

`dotnet test` xUnit testlerini Ã§alÄ±ÅŸtÄ±rÄ±r. `dotnet run --project demo` iki demo senaryosunu yazdÄ±rÄ±r.

Ã‡Ã¶zÃ¼cÃ¼ ÅŸÃ¶yle Ã§aÄŸrÄ±lÄ±r:

```csharp
SolveResult result = ShiftSolver.Solve(employees, minStaff);

if (result.Success)
    // result.Schedule, (gÃ¼n, vardiya) Ã§iftini atanan personel adlarÄ±na eÅŸler
else
    Console.WriteLine(result.Failure); // FailureReport
```

`minStaff`, `(gÃ¼n, vardiya)` Ã§iftini gereken sayÄ±ya eÅŸler; 0 Pazartesi, 6 Pazar'dÄ±r. Eksik giriÅŸ, o vardiya iÃ§in personel gerekmediÄŸi anlamÄ±na gelir.

## Ã–rnek Ã‡Ä±ktÄ±lar

Senaryo 1: geÃ§erli haftalÄ±k Ã§izelge. BeÅŸ personel; her GÃ¼ndÃ¼z vardiyasÄ±nda iki, her Gece vardiyasÄ±nda bir kiÅŸi.

```
Senaryo 1: GeÃ§erli haftalÄ±k Ã§izelge

GÃ¼n        GÃ¼ndÃ¼z              Gece        
Pazartesi  Melisa, Esra        Zeynep      
SalÄ±       AyÅŸe, Nisa          Melisa      
Ã‡arÅŸamba   Esra, Zeynep        Nisa        
PerÅŸembe   AyÅŸe, Melisa        Esra        
Cuma       Zeynep, AyÅŸe        Nisa        
Cumartesi  Esra, Zeynep        Melisa      
Pazar      AyÅŸe, Nisa          Melisa      

HaftalÄ±k vardiya sayÄ±sÄ±:
  Melisa  5 / 5
  Esra    4 / 5
  Zeynep  4 / 5
  AyÅŸe    4 / 5
  Nisa    4 / 5
```

Senaryo 2: Cuma GÃ¼ndÃ¼z dÃ¶rt, Cuma Gece iki kiÅŸi gerektirir. Melisa ve Esra Cuma Gece izinlidir; bu yÃ¼zden Gece iÃ§in en fazla bir kiÅŸi boÅŸta kalÄ±r.

```
Senaryo 2: Cuma Gece vardiyasÄ± doldurulamÄ±yor

Cuma Gece doldurulamadÄ±: 2 kiÅŸi gerekli, 1 uygun aday var.
  Melisa: izinli
  Esra: izinli
  AyÅŸe: aynÄ± gÃ¼n GÃ¼ndÃ¼z vardiyasÄ±na yazÄ±lÄ±
  Nisa: aynÄ± gÃ¼n GÃ¼ndÃ¼z vardiyasÄ±na yazÄ±lÄ±
```

### Ã–rnek Senaryo Ä°zi

Vardiya: Cuma Gece. Gereken: 2. Uygun aday: 1.

```
Atanan (2 kiÅŸiden 1'i):  Zeynep     dÃ¶rt kuralÄ± da geÃ§iyor
Atanamayanlar:
  Melisa            kural 4, mÃ¼saitlik: Cuma Gece izinli
  Esra              kural 4, mÃ¼saitlik: Cuma Gece izinli
  AyÅŸe              kural 1, aynÄ± gÃ¼n Ã§ift vardiya: Cuma GÃ¼ndÃ¼z'e yazÄ±lÄ±
  Nisa              kural 1, aynÄ± gÃ¼n Ã§ift vardiya: Cuma GÃ¼ndÃ¼z'e yazÄ±lÄ±
SonuÃ§: 2 pozisyon iÃ§in 1 uygun aday var, Cuma Gece doldurulamaz.
```

AynÄ± kontroller kural 2'yi (gece vardiyasÄ±ndan sonra dinlenme) ve kural 3'Ã¼ (haftalÄ±k limit) de kapsar: PerÅŸembe Gece Ã§alÄ±ÅŸmÄ±ÅŸ bir aday kural 2 altÄ±nda, haftalÄ±k Ã¼st sÄ±nÄ±rÄ±na ulaÅŸmÄ±ÅŸ bir aday kural 3 altÄ±nda listelenir. Ã‡Ã¶zÃ¼cÃ¼ kurallarÄ± sabit sÄ±rayla deÄŸerlendirir; aynÄ± girdi her zaman aynÄ± raporu Ã¼retir.

Melisa ve Esra mÃ¼saitlik nedeniyle elenir. AyÅŸe ve Nisa, en ileri giden arama yolunda Cuma GÃ¼ndÃ¼z vardiyasÄ±na zaten yazÄ±lÄ± olduklarÄ± iÃ§in elenir. Cuma GÃ¼ndÃ¼z'e hangi iki kiÅŸinin yazÄ±lacaÄŸÄ± arama sÄ±rasÄ±na baÄŸlÄ±dÄ±r, dolayÄ±sÄ±yla bu iki isim deÄŸiÅŸebilir; Cuma Gece'nin dolmamasÄ± deÄŸiÅŸmez.

## Mevcut SÄ±nÄ±rlar

- Budama yalnÄ±zca toplam kalan vardiya kapasitesini, kalan gereken personel sayÄ±sÄ±yla karÅŸÄ±laÅŸtÄ±rÄ±r. Ä°zin ve dinlenme kurallarÄ±nÄ± hesaba katmaz. Toplam kapasitesi yeten ama izin veya dinlenme kurallarÄ± yÃ¼zÃ¼nden saÄŸlanamayan bir girdi, yalnÄ±zca aramanÄ±n tÃ¼kenmesiyle imkÃ¢nsÄ±z bulunur; bÃ¼yÃ¼k girdilerde bu sÃ¼re Ã¼stel bÃ¼yÃ¼yebilir.
- BaÅŸarÄ±sÄ±zlÄ±k raporu, birbiriyle Ã§eliÅŸen en kÃ¼Ã§Ã¼k kural kÃ¼mesini deÄŸil, bulunan en ileri Ã§Ä±kmazÄ± anlatÄ±r. Ä°zin dÄ±ÅŸÄ±ndaki elenme nedenleri, o yoldaki Ã¶nceki atamalara baÄŸlÄ±dÄ±r.
- Her vardiya "en az" deÄŸil, tam olarak gereken sayÄ±da personelle doldurulur.
- Deneme sÄ±rasÄ± sabittir (Ã¶nce en az yÃ¼klÃ¼ personel). Adalet veya tercih optimizasyonu yoktur.

Licensed under the [MIT License](LICENSE).
