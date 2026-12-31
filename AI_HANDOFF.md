# HYS AI Handoff / Devam Komutu

## Guncel standartlar: yonetici yetkileri ve Is Emri

- `Admin` sistem rolu her zaman etkin ve degistirilemez; yeni ekran izinleri dahil `PermissionCatalog.Codes` icindeki tum yetkileri alir. Dogrudan kullanici/grup izin istisnalari Admin'in etkin izinlerini dusuremez.
- Admin hesabinin yonetim API'leri kullanici izinlerini duzenleyemez; hesaptan Admin rolu kaldirilamaz/baska role aktarilamaz ve hesap devre disi birakilamaz.
- Yeni izinler `PermissionCatalog.All` kataloguna eklenmelidir. Baslangic yetkilendirme esitlemesi yeni izinleri Admin rolune de atar; rol yonetimi ve izin cozumu testlerle korunur.
- Yetki katalogu ve rol/grup/kullanici izin editorleri ana menu sirasina gore siralanir; her modulun `.menu` izni grubunun ilkinde yer alir. Izin adi, kodu ve modul adina gore arama sonuc disindaki gruplari filtreler. Ortak islevler `hys.client/src/utils/permissionGroupUtils.js` icindedir.
- Is Emri detayinda Malzeme, Hizmet ve Personel sekmeleri bulunur. Hizmet kayitlari `WorkOrderServiceLines` tablosunda saklanir; ekleme/guncelleme/silme `/api/work-orders/{id}/services` endpoint'iyle yapilir. Birim fiyat ve toplam tutar `work-orders.cost.read` izniyle goruntulenir.
- Yeni Is Emri kaydinda Malzeme ve Hizmet satirlari ana kayit formunda eklenebilir. Ana kayit once transaction icinde olusturulur; satirlar ana kayit basarili olunca ayni transaction'da kaydedilir.
- Is Emri Durumlari, Cari Tanimlari, Ambarlar ve Malzeme Kartlari varsayilan secimi destekler. Yeni hareket kayitlari varsayilan aktif kaydi otomatik secer.
- Is Emri listesi, is emirleri ve tanimlari yuklerken yonetim iznine bagli stok dusum politikasini ayri ve engellemeyen bir istek olarak alir. Politika istegi basarisiz olsa bile liste/tanim yuklemesi surer; tanimlar yuklenmediyse "durum tanimlayin" uyarisi gosterilmez.
- Is Emri stok dusumu yeni emirler icin "malzeme kaydedilince" veya "is emri kapatilinca" ayarlanir. Malzeme satiri kaldirilinca bagli stok hareketi pasiflestirilir. Maliyet gosterimi ayri `work-orders.cost.read` iznine tabidir.
- Kalici gelistirme standardi `docs/ui-standards.md` icindedir. Bu dosya devam baglami ve guncel kararlar icindir.
- Dogrulama: istemci testleri 74/74, lint ve production build basarili; Work Order Release testleri 4/4 basarili. Mevcut Vite buyuk chunk ve .NET nullable/CA2024 uyarilari degismedi.
- Bu degisiklikler commit/push edilmedi. Debug API yeniden baslatildi (PID 29404); `/api/auth/status` ve istemci `http://localhost:5173/` HTTP 200 donuyor. Izin ekrani aciksa tarayiciyi yenilemek gerekebilir. Release testleri kilitli Debug ciktisindan bagimsiz calisti.

## 2026-12-29 degisiklik snapshot'i

Bu tarihsel snapshot, daha asagidaki eski Finance/aktif is/yerel durum notlarindan yenidir; ancak dosyanin basindaki guncel standartlar ve devam noktasi daha gunceldir.

### Malzeme tanimlari

- Malzeme Yonetimi icin `06 OzelKod Tanimlari`, `10 Birim Listesi`, `11 Para Birim Listesi` ve `13 Malzeme Birim Fiyat Listesi` ekranlari tamamlandi. Malzeme Raporlari planli kaldi.
- Yeni API'ler `api/material-special-codes`, `api/material-units` ve `api/material-unit-prices` altindadir; listeleme/ekleme/duzenleme akislari ve sunucu tarafli referans/tekrar kontrolleri bulunur. Silme yerine `IsActive` ile pasife alma kullanilir.
- Ozel kod benzersizligi `(GroupCode, Code)`, birim benzersizligi `Code`, fiyat benzersizligi `(ItemId, MaterialUnitId, CurrencyCode)` ile korunur. Para birimleri yeni tablo yerine mevcut `FinanceDefinition` `currency` turunu kullanir. Fiyatlarda tarihsel gecerlilik araligi yoktur.
- Malzeme karti ve recete birim secimleri aktif Malzeme Birimi tanimlarini kullanir; mevcut eski birim metinleri uyumluluk icin korunur.
- Ortak `MaterialCatalogPage` CRUD/liste ekranlari, menu/rotalar ve dort ekran icin Excel sablonu/disari aktarma/yukleme eslestirmeleri eklendi.
- Ana dosyalar: `HYS/Models/MaterialCatalog.cs`, `HYS/Controllers/MaterialCatalogController.cs`, `HYS/Data/AppDbContext.cs`, `HYS/Migrations/20261229172646_AddMaterialCatalogDefinitions.cs`, `HYS.Tests/MaterialCatalogControllerTests.cs`, `hys.client/src/pages/MaterialCatalogPage.jsx`, `hys.client/src/components/DefinitionExcelTransfer.jsx`, `hys.client/src/data/menuRegistry.js`, `hys.client/src/pages/ItemsPage.jsx` ve `hys.client/src/pages/MaterialRecipesPage.jsx`.
- Dogrulama: .NET Release testleri 45/45, istemci testleri 57/57; istemci lint ve production build basarili. Vite mevcut buyuk bundle uyarisi veriyor. EF migration scaffold edildi ve kullanici onayiyla yerel veritabanina uygulandi.
- Bu malzeme tanimlari kapsamindaki kod degisiklikleri commit/push edilmedi. Yerel DB'ye migration uygulama veya commit/push yapma; kullanici istemedikce.

### Is Emri tanimlari arac cubugu

- Bes mevcut Is Emri taniminda (Durum, Oncelik, Tur, Is Tipi, Bekleme Nedeni) Excel ve sutun gorunurlugu kontrolleri gizlenen `h2` basliginin icindeydi; ortak baslik CSS'i nedeniyle kontroller gorunmuyordu.
- `WorkOrderDefinitionsPage.jsx` icinde iki kontrol Ekle/Duzenle aksiyonlarinin yanindaki `hys-table-actions` arac cubuguna tasindi. Filtrelenen/toplam sayaci portal araciligiyla alt satirda kalir.
- `pageLayout.test.js` konum icin regresyon testi icerir. Dogrulama: istemci testleri 57/57, lint ve production build basarili; Vite bundle boyutu uyarisi suruyor.
- Bu UI duzeltmesi commit/push edilmedi.

### Malzeme birimleri calisma zamani

- Rapor: "Malzeme birimleri yuklenemedi." hatasinin nedeni `20261229172646_AddMaterialCatalogDefinitions` migration'inin yerel veritabaninda pending olmasiydi.
- Kullanici onayiyle migration uygulandi; migration listesinde `20261229172646_AddMaterialCatalogDefinitions` artık applied olarak gorunuyor.
- `PermissionMiddleware` artik `material-special-codes`, `material-units` ve `material-unit-prices` endpoint'lerini mevcut `items.read/create/update` izinlerine esliyor. Oncesinde istekler gerekli izni bulamayip 403 aliyordu.
- Is Emri, Malzeme, Cari, Ambar, Demirbas, Satis/Sozlesme, Finans Durumlari ve ERP/API tanim ekranlarindaki aktif alanin gorunen etiketi `Aktif` olarak esitlendi.
- Birim Listesi tablo/formu ID, Kodu, Tanimi ve Aktif alanlarina indirildi. ID otomatik atanir; Sembol ve Ondalik Basamak UI/Excel sablonundan kaldirildi, API uyumlulugu icin kayitta varsayilan degerler kullanilir.
- Izin degisikligi sonrasi API Debug surumu yeniden baslatildi. `/api/auth/status` 200, `/api/material-units` kimliksiz istekte beklenen 401 donuyor; middleware regresyon testi tum uc endpoint'in GET/POST/PUT icin items izinlerini kabul ettigini dogruluyor.
- Eslesmeyen API izin hatasi artik HTTP metodu ve yolu (`METHOD /api/path`) mesajina ekliyor. Boylece UI'da 403 surerse, kullanicinin tam istek yolunu gormek mumkun olacak; authenticated UI istegiyle henuz yeniden denenmedi.
- `POST /api/aiassistant/chat` icin 403'un nedeni, PermissionMiddleware'in AI sohbetini bilerek eslesmeyen izin olarak reddetmesiydi. Chat artik kimlik dogrulama fallback politikasindan gecer; dis AI'ye HYS kaydi/stok araci sunulmaz.
- AI asistaninda `"CM" KODLU SANTIMETRE TANIMLI BIRIMI EKLE` komutu Gemini'ye gonderilmeden yerel olarak taninir. `items.read` ve `items.create` varsa ID otomatik, Aktif evet ve API uyumlulugu icin ondalik basamak 2 olan onay taslagi gosterilir; kullanici "Birimi olustur" onayina basinca tekrar eden kod kontrol edilir ve `POST /api/material-units` cagrilir. Birim kaydi henuz olusturulmadi; uygulama kullanicisinin bu onayi vermesi gerekir.
- Yeni route/parser testleri: AI chat middleware gecisi ve CM komut parse'i kapsanir.
- Recete Listesi de ortak tanim alanlarini listede gosterir: ID (`recipe.id`), Kodu (cikti malzemesi kodu), Tanimi (cikti malzemesi adi) ve Aktif. Recete adi, cikti miktari ve satir sayisi ek alanlar olarak korunur.
- AI tanim ekleme standardi: yazma islemi her zaman rol izni ve kullanici onayindan gecer; basarili POST'tan sonra ilgili GET listesi yeniden okunur, yeni kayit listenin basina alinip guncel liste AI sohbetinde gosterilir. Liste yenilenemezse kaydin eklendigi ve liste hatasi ayri ayri belirtilir.
- Tanim listelerinin standart alanlari ID, Kodu, Tanimi ve Aktif'tir; ekrana ozgu alanlar bunlara eklenir. AI tarafinda liste onizlemesi de bu dort alani once gosterir ve yeni eklenen kaydi ilk satira alir.
- AI dis veri standardi (tum ekranlar): yalnizca maskelemeden gecmis son soru ve sabit genel HYS baglami dis modele gider. Ekran adi/kilavuzu, sohbet gecmisi, HYS kayitlari, rapor/ozet satirlari ve stok verisi gonderilmez. Tanimli secret/PII/kod/deger desenleri maskelenir; yanit ve maskeleme sayisi UI'ye doner. Serbest metin filtresi her ozel baglami kesin saptayamayacagi icin kullanici hassas bilgiyi soruya yazmamalidir.
- Son dogrulama: .NET Release testleri 45/45, istemci testleri 57/57; istemci lint ve production build basarili. Build'de bilinen buyuk bundle uyarisi var.
- `CM` / `Santimetre` istegi bu oturumda eklenmedi; birim POST'u gecerli oturum ve `items.create` izni ister. Canli API route eslemesi duzeltildi ve test edildi; kimliksiz probe beklenen 401'i dondu.
- AI/Gemini durumu: `api/aiassistant/status` configured=true ve model `gemini-3.8-flash` donuyor. Gemini dis istegi yalnizca filtreli son soruyu ve sabit genel HYS baglamini icerir; ekran/konusma/kayit/stok verisi ve function tool yoktur. Yerel, tipli AI komutlari rol iznini denetler, onay taslagi gosterir ve basarili tanim eklemesinden sonra guncel listeyi yenileyip yeni kaydi ilk sirada gosterir. Bu standart yeni AI tanim komutlarinda da uygulanir; genel serbest API/SQL calistirmasi yoktur.

### Finans hareketleri, durum tanimlari ve ortak liste/filtre UX'i

- `5ed2310 Standardize list table layouts and finance calculations`: ortak liste tablosu duzenleri ve finans hesaplamalari standardize edildi.
- `5e7d8f1 feat: add finance statuses and standardize list filters`: Finans Durumlari tanim ekrani, varsayilan durum yonetimi, durum filtreleri ve ortak filtre standardi eklendi.
- Finans Hareketleri Satirlari (FHS) sutunlari surukle-birak ile yeniden siralanabilir; sutun duzeni/gorunurlugu/genisligi kullanici bazinda saklanir ve sonraki oturumda geri yuklenir.
- FHS satirinda cift tiklama duzenlemeyi acar; klavye kisayollari korunur. "Satir Ekle" aksiyonu satir duzenleme ekraninin disinda, ana tablo toolbar'indadir.
- Finans hareketi ana tablosunda tek tiklama detay gosterir, cift tiklama duzenlemeyi acar; toolbar'daki Duzenle aksiyonu kullanilabilir. Detay panelindeki Duzenle butonu kaldirildi.
- Varsayilan finans durumu icin kaydetme ayri `PUT /api/finance-definitions/{id}/default` endpoint'ine tasindi. Tek varsayilan kuralini sunucu uygular; bir durum varsayilan yapilinca onceki varsayilan kaldirilir.
- Durum tanimlari Sistem > Tanimlar > Finans Durumlari ekranindan yonetilir. Varsayilan durum durum secimlerinde ilk sirada gelir; ayni anda birden cok varsayilan olamaz.
- ASP.NET record request dogrulama metadata'si primary-constructor parametrelerine tasinarak `InvalidOperationException`/HTTP 500 hatasi giderildi.
- Finans Hareketleri liste/filtre duzeni Malzeme Kartlari standardina uyar. Durum filtresi filtre panelinin en ustundedir; ortak filtreleme ekranlarinda da durum alanlari once siralanir. Liste/Filtre sekmeleri sola hizalidir ve Yenile butonu kaldirilmistir.
- Ortak aksiyon butonlarinda etiketler gorunur/erisilebilir hale getirildi; editor kaydetme aksiyonuna `secondary` varyanti eklendi.
- Malzeme Yonetimi navigasyonu mevcut malzeme, stok hareketi ve ambar ekranlarini bir araya getirir; henüz desteklenmeyen girdiler hazir/planlanan olarak belirtilir.
- Kararlar: satira tek tik detay, cift tik duzenleme; detay panelinde ikinci bir duzenleme butonu yok; yeni satir ana tablodan eklenir; durum siralama ve benzersiz varsayilan davranisi sunucu tarafinda garanti edilir; kullanici tercihli tablo duzeni kullanici bazinda kalicidir.

### Malzeme receteleri

- `ebec77c feat: add material recipes for manufactured items`: Mamul/Yari Mamul malzeme kartlari icin recete olusturma/duzenleme ve ayri recete yonetim ekrani eklendi.
- Malzeme karti duzenleme ekraninda "Recete / Kullanilan Malzemeler" bolumu bulunur. Ayrica Malzeme Yonetimi menusunde "07 Recete Listesi" ile receteler bagimsiz yonetilebilir.
- API `api/material-recipes` altindadir; `GET`, `GET by-item/{itemId}` ve `PUT by-item/{itemId}` akislari vardir. Her mamul/yarimamul cikti malzemesine en fazla bir recete tanimlanir; recete bilesenleri aktif ve mevcut malzemeler olmali, yinelenen bilesen reddedilir. Recete kaydi transaction icinde yazilir.
- Bir malzeme kendi recetesinde bilesen olamaz; API bunu reddeder ve iki recete UI'si secim listesinden cikti malzemesini gizler. Kendi recetesi bulunan baska bir Mamul/Yari Mamul malzemenin alt bilesen olmasi serbesttir.
- Recete ve satir degisiklikleri mevcut `AppDbContext` audit mekanizmasi ile loglanir.
- Kararlar: recete sadece Mamul/Yari Mamul ciktilara baglanir; bir cikti icin tek recete vardir; degisiklik gecmisi mevcut audit altyapisiyla tutulur; recete tanimi kart ekranindan ve ayri listeden erisilebilir.
- Bilinen UX siniri: malzeme karti once kaydolur, ardindan recete kaydedilir. Recete kaydi basarisizsa malzeme karti kaydi geri alinmaz; arayuz recete kayit hatasini acikca gosterir.

### Tanım ekranlarında Excel aktarımı

- Tanım/master-data ekranlarına `DefinitionExcelTransfer` ortak bileşeni eklendi. Tek Excel ikonlu menü ilgili ekrana özgü .xlsx şablon indirme, Excel'e aktarma ve dosya yükleme seçeneklerini verir; eski ayrı Excel'e Aktar butonları kaldırıldı.
- Kapsam: Ambar, Malzeme Kartları, Kapsam/Grup/Alt Grup/Tür, Reçeteler, Varlık Tanımları, Cari Tanımları, Finans Durumları, Sözleşme/Birim Fiyatları, ERP/API Bağlantıları ve beş İş Emri tanım listesi.
- Şablonda gereken alanlar ekran türüne göre belirlenir. Yüklemede zorunlu başlık ve satır alanı, Boolean/sayı/tarih biçimleri kontrol edilir; geçerli satırlar ilgili mevcut API'ye gönderilerek sunucu doğrulaması da uygulanır.
- Kullanıcı kararı: var olan tanımla eşleşen veya aynı Excel'de tekrarlanan kayıt eklenmeden atlanır (güncellenmez). Başarı/atlama/hata sayıları ve satır hataları gösterilir. Referanslı malzeme grup/alt grup importlarında kodla aktif üst tanım bulunmalıdır; sözleşme ve reçete şablonlarında her satır bir fiyat/bileşen satırıdır.
- ERP/API şablonları parola/token değerlerini uygulamadan dışarı vermez. Dosyada kullanıcı tarafından girilen gizli alanlar API'ye iletilip mevcut şifreli saklama akışından geçer.
- Yeni tanım ekranı açılırken başlık yanında `DefinitionExcelTransfer` kendi `screenId` değeriyle kullanılmalı ve `DefinitionExcelTransfer.jsx` içinde şablon/alan/API eşlemesi tanımlanmalıdır.

### Dogrulama, calistirma ve push durumu

- `HYS.Tests` icinde recete kaydi/audit ve varsayilan finans durumu testleri basarili (4 test); recete/menu istemci testleri basarili (12 test). Istemci lint ve production build basarili.
- Sonraki recete dogrulama degisikliginde iki backend recete testi, iki odakli istemci testi, istemci lint ve production build basarili. Release test cikti yolu kullanildi; calisan Debug API dosyalari degistirilmedi.
- Excel aktarim degisikliklerinde istemci testleri 53/53, lint ve production build basarili; mevcut Vite bundle boyutu uyarisi suruyor.
- `20261229121211_AddMaterialRecipes` EF migration'i yerel veritabanina uygulandi.
- Onceki yerel calistirma dogrulamasinda frontend `http://localhost:5173`, API `https://localhost:7027` adreslerinde yanit verdi; `api/auth/status` 200 dondu. Yetkisiz recete endpoint probe'u beklenen 401'i dondu.
- Uc ozellik commit'inin ardindan handoff guncellemesi `650466f docs: update AI handoff with recent changes` ile commitlenip `mdoyun2/HYS` `master` dalina push edildi; hedefteki commit `650466f5e5520f707ac20b030ce4e0327cbbc3a7` olarak dogrulandi.
- Bu calisma alanindaki `origin` halen `aysegulkarahandurmus/HYS` adresini gosteriyor; dolayisiyla `git status` bu origin'e gore `ahead 4` gosterebilir. Bu dort commit istenen `mdoyun2/HYS` hedefine gonderilmistir. Remote ayarini degistirme.

### Onceki kapsamdan halen gecerli kararlar

- Tarihsel not: Is Emri stok dusumu ve malzeme endpoint'leri sonraki asamaya birakilmisti; bu karar daha sonra malzeme/personel akisiyla degistirildi. Guncel stok politikasi ve silinen malzeme satirina bagli hareketin pasiflestirilmesi icin bu dosyanin basindaki "Guncel standartlar" bolumunu esas al.
- Eski SYS/ASPX kodu is akisi ve alan referansi olarak kullanilir; kodu veya legacy SQL/connection bilgilerini kopyalama.
- Yeni ekran navigasyonu/menu kayitlari icin `menuRegistry.js` tek kaynak olmaya devam eder.

Bu dosyayi yeni bir yapay zeka oturumuna baslangic baglami olarak ver. Ilk olarak tum depoyu bastan tarama; once bu dosyayi, `git status --short`, ilgili ekran/API dosyalarini ve kullanici istegini oku. Mevcut yerel degisiklikleri koru; `reset`, `checkout`, stash silme veya kullanicidan izin almadan commit/push yapma. Istenen degisikligi mevcut HYS mimarisine gore tamamla, kucuk kapsamli testleri calistir ve sonucu dogrula.

## Push oncesi degisiklik ozeti

Her commit/push isleminden once bu bolume o commit'in kapsamini, degisen ana dosyalari, dogrulamayi ve bilinen kalan sinirlari ekle. Bir sonraki AI oturumunun git loguna degil bu dosyaya bakarak devam edebilmesi gerekir.

### 2026-12-24 - Finance modulu ve inceleme ajanı

- Commit: `87db1a2 feat: add finance features and review agent`
- Finance tanimlari, hareketleri ve kur oranlari icin backend controller, EF model/tablo, seeder, hesaplama servisi ve finans hareketleri ekrani eklendi.
- Backend kayitlari: `HYS/Controllers/Finance*Controller.cs`, `HYS/Models/Finance*.cs`, `HYS/Services/FinanceCalculationService.cs`, `HYS/Data/AppDbContext.cs`, `HYS/Data/FinanceDevelopmentSeeder.cs`.
- Istemci kayitlari: `hys.client/src/pages/FinanceMovementsPage.jsx`, `hys.client/src/App.jsx`, `hys.client/src/data/menuRegistry.js`, `hys.client/src/data/userGuide.json`.
- Finance line calculations support per-currency debit/credit totals, TRY/USD/HAS conversions, labor and stone formulas. Inventory writes require stock permissions and are included in the Finance save transaction.
- Yeni Copilot ozel ajanı: `.github/agents/review-agent-ClaudeFree.agent.md`.
- Yerel, henuz commit/push edilmemis Finance degisiklikleri: `HYS/Controllers/FinanceMovementsController.cs`, `HYS.Tests/RolePermissionTests.cs`, `HYS/Migrations/20261224043716_AddFinanceMovementSchema.cs`, migration designer'i ve `HYS/Migrations/AppDbContextModelSnapshot.cs`.
- Controller duzeltmesi, detay satirlarini hareketle iliskilendirip kaydetmeyi ve legacy ASPX'teki gibi USD/HAS toplamlarini hareketin kendi satirlarindan hesaplamayi saglar. Izin rotasi regresyon testi `FinanceMovementRoutesMapToRegisteredFinancePermissions` olarak eklendi.
- Dogrulama: .NET testleri 18/18, istemci lint ve production build basarili; EF migration scaffold edildi ve pending model degisikligi yok. Migration veritabanina uygulanmadi. Mevcut nullable/CA2024 ve client bundle boyutu uyarilari devam ediyor.
- Kullanici API'nin calismamasini istedi; port 7027 dinlemiyor. Kullanici istemedikce API'yi baslatma.

## Guncel devam noktasi

- Son commit `650466f docs: update AI handoff with recent changes`; onceki ozellik commit'leri `ebec77c`, `5e7d8f1` ve `5ed2310`'dir.
- Bu dort commit `mdoyun2/HYS` reposunun `master` dalina push edilip `650466f5e5520f707ac20b030ce4e0327cbbc3a7` SHA'siyle dogrulandi. Mevcut `origin` farkli repo (`aysegulkarahandurmus/HYS`) oldugu icin `git status` ona gore `ahead 4` gosterebilir.
- Push sonrasi eski durum kaydi: calisma alani temizdi. Guncel yerel/commit edilmemis degisiklikler: `AdminController.cs`, `RolePermissionTests.cs`, `WorkOrdersPage.jsx`, yeni `workOrderData.js` ve testi, `docs/ui-standards.md`, bu handoff ve onceki `App.jsx`/`menuRegistry.test.js` menu-kapali duzeltmesi.
- Tamamlanmis guncel kapsam: finans durum tanimlari/varsayilan durum, finans ve ortak liste/filtre UX iyilestirmeleri, malzeme receteleri ve audit log.
- Recete migration'i `20261229121211_AddMaterialRecipes` yerel veritabanina uygulandi. API/frontend daha once 7027/5173 portlarinda dogrulandi; yeniden baslatma gerekip gerekmedigini portlardan kontrol et.
- Onceki Finance-asamalandirma istekleri tamamlanmistir; bu oturumun guncel uygulama durumu ve acik kalan sinirlari dosyanin basindaki guncel standartlar bolumundedir.
- Kullanici SYS `Assets` ekranindaki "Asset" kavramini HYS'deki bakim yapilabilen varlik olarak acikladi. Her demirbas bakim gerektirmez; varlik kartindaki `RequiresMaintenance` alani bu ayrimi yapar.
- Commitlenen degisiklikler varlik kartina SYS VarlikListesi alanlarini ekler (kapi/plaka, sahip, sase/motor no, renk, sorumlu/telefon), bakim gerektiren varliklari Is Emri secim listesine sunar ve secilen varligin ayrintilarini formda gosterir.
- Is Emri icin gelistirme ortamina ozel, idempotent test verisi `HYS/Data/WorkOrderDevelopmentSeeder.cs` ile eklenir: durum, oncelik, tur, is tipi, bekleme nedeni icin birer tanim ve bir test varligi. Seeder yalnizca Development ortaminda cagrilir; production veritabanina test verisi eklenmez.
- SYS `Current` referansi incelendi ve kullanici temel Cari kartlari/tanimlari ile Varlik sahibinin Cari secilmesini kapsayan `core-with-asset-link` kapsamini secti. Bu kapsam `b63ff68` commit'iyle push edildi.
- Cari Tanimlari API'sindeki `current-definitions` yolunun tireli olmasi nedeniyle middleware izin eslemesi kaciriliyordu; `aa94e20` bu eslemeyi duzeltti ve regresyon testi ekledi.
- Kullanici referansi `D:\Visual Studio\SYS_20241211\SYS\SYS\Finance` klasorudur. ASPX ekran akislarini ve code-behind hesaplamalarini HYS'de yeniden uygula; legacy SQL/connection bilgilerini kopyalama.

## Tarihsel Is Emri ekran referansi

Asagidaki SYS ASPX sayfasi ilk Is Emri ekrani icin tarihsel alan/is-akisi referansidir. Malzeme ve personel sekmeleri, malzeme endpoint'leri ve stok hareketi akisi HYS'de sonradan uygulanmistir. Guncel standart ve uygulama durumu icin dosyanin basindaki bolumleri esas al.

`D:\Visual Studio\SYS_20241211\SYS\SYS\WorkOrders\IsEmriListesi.aspx`

Ilgili eski code-behind:

`D:\Visual Studio\SYS_20241211\SYS\SYS\WorkOrders\IsEmriListesi.aspx.cs`

Eski ASP.NET Web Forms/DevExpress kodunu kopyalama. Yalnizca is akisini ve alanlari referans al; React + ASP.NET Core + EF Core deseninde uygula. Eski listede onemli gorunen alanlar: is emri no, tur, is tipi, oncelik, durum, sevkiyat/arıza tarih-saatleri, fis turu, cikis ambari, cari, arac/plaka, motor/sase no, KM, talep eden/sorumlu, aciklama, planlanan baslangic/bitis, yapilan isler.

Tarihsel karar: stok dusumu ve maliyet hesaplamasi daha once sonraki asamaya birakilmisti. Is Emri malzeme/personel akisinin eklenmesiyle malzeme endpoint'i, ayarlanabilir stok dusum zamani ve bagli stok hareketi pasiflestirme davranisi uygulandi. Maliyet API'si henuz yoktur; izin olmayan kullaniciya maliyet verisi donulmemelidir.

## Depo ve yerel durum

- Depo: `aysegulkarahandurmus/HYS`, calisma klasoru `C:\Muammer\Projects\HYS`.
- Aktif dal `master`; son commit `650466f`. Son dort commit `mdoyun2/HYS` upstream-redirected URL-ine push edildi; workspace `origin` ayari `aysegulkarahandurmus/HYS` olarak degismeden kaldi.
- Guncel Is Emri/izin/UI duzeltmeleri ve onceki menu-kapali degisikligi yerelde commitlenmemistir. Tum degisiklikleri koru; kullanici istemedikce commit/push etme.
- Ilk Is Emri degisiklikleri `8e1dd57`, Assets/varlik gelistirmeleri `2122850`, Cari gelistirmeleri `b63ff68` ve izin duzeltmesi `aa94e20` commit'leriyle push edildi. Sonraki degisiklikleri kullanici ayrica istemedikce commit/push etme.
- Guncel upstream ile eski degisiklikler stash uzerinden birlestirildi. `stash@{0}` girdisi guvenlik icin hala duruyor; incelemeden silme ya da yeniden pop etme. `App.jsx` conflict'i cozuldu ve merge marker kalmadigi dogrulandi.
- Yerel migration otomasyonu `scripts/migrate.ps1` ile calistirildi. Yerel DB'ye Is Emri, `AddAssetMaintenanceFields`, `AddCurrentsAndAssetOwners` ve `AddCurrentSection` migration'lari uygulandi; Development ortaminda Is Emri tanimlari ve test varligi otomatik eklenir. Baglanti bilgisini user secrets/ignored config'de tut; hicbir zaman repoya yazma.
- Tarihsel not (2026-12-24): Finance ilk asamasi icin .NET testleri (18/18), istemci lint/build basariliydi; `AddFinanceMovementSchema` o snapshot'ta uygulanmamis olarak not edildi. Daha yeni migration/dogrulama durumu yukaridaki 2026-12-29 bolumde.
- Tarihsel not (2026-12-24): API o snapshot'ta kapaliydi; sonradan API/frontend yerel olarak baslatilip dogrulandi (guncel bolume bak).
- O snapshot'taki Finance controller/migration diff'i sonradan commitlenmistir. Su anki handoff degisikligi disinda baska yerel degisiklik olmadigi son `git status` kontrolunde goruldu.

## Simdiye kadar yapilan urun gelistirmeleri

1. Is Emri tanimlari eklendi: durum, oncelik, tur, is tipi, bekleme nedeni. API, EF tablo/migration'i, permission middleware/catalog kayitlari, menu ve kullanim kilavuzu eklendi.
2. Is Emri ana ekraninin ilk surumu eklendi. Kayit listesi, arama, siralama, sayfalama/gruplama, Excel export yetkisi; yeni kayit/duzenleme formu; demirbas, durum, oncelik, tur, is tipi, bekleme nedeni, aciklama ve talep/plan tarihleri vardir.
3. API `GET api/work-orders`, `GET api/work-orders/lookups`, `POST api/work-orders`, `PUT api/work-orders/{id}` olarak uygulanmistir. Lookup verileri aktif tanim ve demirbaslardan gelir; temel alan dogrulamalari vardir.
4. Is emri ana sayfasi `hys.client/src/pages/WorkOrdersPage.jsx`; API `HYS/Controllers/WorkOrdersController.cs`; entity `HYS/Models/WorkOrder.cs`; model konfigurasyonu `HYS/Data/AppDbContext.cs`; ana menu kaydi `hys.client/src/data/menuRegistry.js`.
5. Ana ekran route'u merkezi menu registry'den cikarilmalidir. Menu/AI navigasyonunda ayri bir ikinci menu veya permission listesi olusturma. Yeni sayfa AI navigasyonunda da gorunmuyorsa menuRegistry ve mevcut assistant intent testlerini incele.
6. Arayuz standardi `docs/ui-standards.md` icindedir. Liste ekranlari `hys.client/src/pages/ItemsPage.jsx` referansina uyar; var olan ortak tablolar/hooks ve `ScreenFrame` kullanilir. Icerik davranisi ozel olabilir, tema/typography tutarli kalmali.
7. Onceki commit'lerde auth, rol/izin sistemi, audit, AI intent/navigation, mobil uyumluluk ve UI standardizasyonu gelistirildi. Son cekilen `0b8f541` birden cok rol, AI ekran navigasyonu ve mobil UI/permission diagnostics duzeltmeleri icerir; bu altyapiyi koru.
8. Cari modulu `HYS/Controllers/CurrentsController.cs`, `CurrentDefinitionsController.cs`, `HYS/Models/CurrentAccount.cs`, `CurrentDefinition.cs`, `hys.client/src/pages/CurrentsPage.jsx` ve `CurrentDefinitionsPage.jsx` dosyalarindadir. Sabit varliktaki `CurrentId` nullable'dir; `OwnerName` metni eski kayitlar icin korunur. Varlik seciminde Cari aramasi `currents.read` iznine baglidir. Cari tanimlari tip, kategori, odeme yontemi ve odeme vadesini kapsar; kartta vergi/iletisim/adres/sorumlu/Kisim/aktif alanlari bulunur. Yeni bir kapsam eklemeden once mevcut API izinlerini ve migration'lari incele.
9. `current-definitions` endpoint yolu tireli oldugundan `PermissionMiddleware` bu route'u `currents` izniyle eslemelidir; regresyon testi `HYS.Tests/RolePermissionTests.cs` icindedir. Test projesi ASP.NET Core middleware'i dogrudan test ettigi icin `Microsoft.AspNetCore.App` framework reference'i kullanir.
10. Finance ilk asamasi `HYS/Controllers/FinanceMovementsController.cs` ve `hys.client/src/pages/FinanceMovementsPage.jsx` dosyalarindadir. Hareket listesi, baslik/detay satirlari, cari bakiye, TRY/USD/HAS cevirisi, iscilik/tas hesaplamalari ve yetkiye bagli stok etkileri bulunur. `AddFinanceMovementSchema` migration'i ilk scaffold edildigi tarihsel durumda uygulanmamis olarak not edilmisti; guncel durum icin en ustteki bolumu esas al.

## Yetki modeli

- Modulu/menuyu gorme: `work-orders.menu`.
- Is emri listeleme: `work-orders.read`.
- Olusturma/duzenleme: `work-orders.create`, `work-orders.update`.
- Raporlama/gruplama ve disa aktarma/yazdirma: mevcut standart `work-orders.report`, `work-orders.export-*`, `work-orders.print` izinleri.
- Malzeme stok cikisi `work-orders.material-issue` izniyle korunur; stok dusum zamani `work-orders.material-issue-policy.manage` ile yonetilir. Endpoint/hareket akisi uygulanmistir.
- Sonraki maliyet goruntuleme: `work-orders.cost.read` (gercek maliyet verisi/API yok).
- API erisimini sadece React'te gizlemek yeterli degildir; `HYS/PermissionMiddleware.cs` sunucu tarafindaki zorunlu kontrol noktasi. Yeni maliyet API'lerinde izin eslemesini ve testleri ekle.
- Finance ekran/API: `finance.menu`, `finance.read`, `finance.create`, `finance.update`; cari lookuplari icin ek `currents.read`, stok etkisi icin `stock-movements.read` ve `stock-movements.create` gerekir. Stok detaylari okuma izni yoksa DTO'da gizlenir; gizli stok satirlarini duzenleme engellenir.

## Mimari ve dosya haritasi

- `HYS/`: ana ASP.NET Core 10 API, SQL Server/EF Core, permission middleware ve migrations. `HYS.API/` ayri ornek hava durumu projesidir; ana uygulama degil.
- `hys.client/`: React 19 + Vite istemcisi.
- `hys.client/src/data/menuRegistry.js`: menu agaci, ekran ID/label/alias/permission ve favori/navigasyon katalogu icin tek kaynak.
- `hys.client/src/pages/ItemsPage.jsx`: operasyonel liste ekranlari icin gorunum referansi.
- `hys.client/src/components/`: ortak `SortableTh`, `PaginationBar`, `ColumnGroupingBar`, `GroupedTableRows`, `ColumnVisibilityMenu`, `ExcelExportButton`, `ScreenFrame`.
- `HYS/Security/EffectivePermissionResolver.cs`: rol/grup/kullanici etkili yetkileri; yeni permission'larin rol yonetimiyle uyumunu burada dogrula.
- `HYS/PermissionCatalog.cs`: izin kodlari ve kullaniciya gorunen adlari.
- `HYS/PermissionMiddleware.cs`: tum API endpoint izin eslemesi.
- `scripts/migrate.ps1`: yerel migration otomasyonu.

## Devam ederken yapilacaklar

1. `git status --short` ve `git diff`/`git diff --cached` ile tum mevcut yerel degisiklikleri oku; hicbirini atma.
2. Finance hareket ekrani kullaniciya sunulacak ilk onay asamasidir. Geri bildirim/onarimdan once ikinci Finance ekranina gecme; kullanici tum ekranlari beklememeyi acikca istedi.
3. SYS `FinansHareketleri.aspx.cs` ile alan/hesaplama eslesmesini gelistirme sirasinda dogrulamaya devam et. HYS header USD/HAS degerleri hareketin kendi satirlarindan hesaplanir; cari bakiye endpoint'i ise secilen tarihe kadar aktif hareketleri toplar.
4. Sonraki ayrik asamada Finance tanim ekranlarini yap ve her tanim turunde test kaydi oldugunu dogrula. Seeder Development-only ve idempotent kalmali.
5. `AddFinanceMovementSchema` scaffold edildi; veritabani migration'i uygulanmadi. Uygulamadan once yalnizca yerel konfigurasyonu kullandigini kontrol et ve API'yi kullanici istemedikce baslatma.
6. API build/test, client lint/build ve ilgili hedefli kontrolleri calistir; ilgisiz var olan uyarilari yeni hatalardan ayir.
7. Kullanici ayrica istemedikce commit/push etme. API'yi baslatma; test/ekran dogrulamasi icin kullanicidan onay bekle.

## Yerel calistirma

Bu repoda:

```powershell
dotnet run --project .\HYS\HYS.csproj --launch-profile https
```

Client:

```powershell
Set-Location .\hys.client
npm.cmd run dev
```

Migration:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\migrate.ps1
```

NPM komutlari `hys.client` dizinindeki `package.json` dosyasindan calisir; repository root'ta `npm run` calistirma.

## Git commit conventions

Kisa, eylem belirten Ingilizce commit mesaji kullan; commit gerekiyorsa su trailer'i ekle:

```text
Co-authored-by: Copilot <223556219+Copilot@users.noreply.github.com>
```
