# HYS kullanıcı, yetki ve AI asistanı

## İlk kurulum ve oturum açma

Uygulama veritabanına ilk kullanıcı ve rol migration'ları uygulandıktan sonra oturum ekranı açılır. İlk çalıştırmada kullanıcı adı, ad soyad ve en az 10 karakterlik parola ile ilk yönetici oluşturulur. Kurulum API'de kullanıcı tablosu boşken yalnızca bir kez kabul edilir; sonraki kullanıcıları yönetici ekranından ekleyin. Kullanıcı parolaları PBKDF2-SHA256 ile tuzlu ve tekrarlı biçimde saklanır. Beş hatalı girişten sonra hesap 10 dakika bekletilir. Oturum anahtarı sunucunun Data Protection anahtarıyla korunur ve 8 saat sonra sona erer.

## Rol ve izin modeli

Kullanıcı bir role atanır. Yönetim ekranında roller için görüntüleme, oluşturma, düzenleme, silme ve özel işlem izinleri seçilebilir. İzinler her API çağrısında sunucuda veritabanından tekrar okunur. Menü öğelerinin gizlenmesi yalnızca kullanım kolaylığıdır; asıl denetim API middleware/controller katmanındadır. Bilinmeyen API rotaları varsayılan olarak reddedilir. Son etkin yönetici hesabının kapatılması veya yönetici izninin kaldırılması engellenir.

Örnek: malzeme kartı görüntüleme `items.read`; malzeme oluşturma `items.create`; hakediş onayı `progress-billings.approve` iznini gerektirir. Kişisel açılış sayfası, sık kullanılanlar ve kısayollar `UserId` ile kullanıcıya ayrılır. Eski kullanıcısız ayarlar, kullanıcı ilk kez açtığında o kullanıcıya kopyalanır.

## Dış AI veri filtresi

Gemini Developer API ve `gemini-3.8-flash` kullanılır. Anahtar yalnızca HYS API sunucusundaki `Gemini:ApiKey` yapılandırmasında tutulur:

```powershell
dotnet user-secrets set "Gemini:ApiKey" "GOOGLE_AI_STUDIO_API_ANAHTARI" --project HYS
```

HYS API, Gemini'ye dış istek kurmadan önce son kullanıcı sorusunu `AiOutboundDataFilter` ile filtreler. İstek gövdesinden yalnızca bu filtrelenmiş soru ve sabit, genel HYS asistanı bağlamı gönderilir. Ekran kimliği/adı, ekran kılavuzu, önceki sohbet mesajları, HYS kayıtları, rapor sonuçları ve stok verileri gönderilmez. İstek içinde Gemini araçları/function calling tanımlı değildir.

Filtre; parola/anahtar atamaları, Bearer/provider anahtarları, e-posta, telefon, TCKN, IBAN, kart numarası, açık etiketli kişi adı, HYS kayıt kodu ve etiketlenmiş stok/miktar/fiyat değerlerini maskeler. UI maskelenen değer sayısını bildirir. Filtre düzenli ifade tabanlıdır; serbest metindeki her özel bağlamı veya kişisel adı kesin olarak saptayamaz. Bu nedenle dış AI'ye yazılmaması gereken hassas bilgiyi soruya koymayın.

Stok ve kayıt sorguları dış AI'de yanıtlanmaz; yetkili kullanıcı uygulama içindeki liste/rapor komutlarını kullanır. Bu yerel akışlar veriyi tarayıcıda gösterir ve Gemini isteğine eklemez. `ai.stock.read` izni geçmiş stok aracı için kalmıştır; dış AI sohbetinde stok erişimi sağlamaz.

Her ekran için standart dış istek kuralı: son soruyu filtrele; sadece genel uygulama bağlamı gönder; ekran kılavuzu, konuşma geçmişi ve HYS'den alınmış satır/özet verisi ekleme; yanıtı UI'ye geri döndür ve filtre bilgisini kullanıcıya göster. Tanım ekleme/düzenleme gibi komutlar dış AI'ye gönderilmeden yerel, tipli akışta ele alınır; yazma yalnızca API izni ve kullanıcı onayından sonra yapılır.

## AI ile kullanıcı ve yetki yönetimi

`users.manage` izni olan yönetici; bir kullanıcıya mevcut rolünden bağımsız olarak tekil izin ekleyip kaldırabilir, bir rol grubunun izinlerini değiştirebilir veya kullanıcıya mevcut bir rol atayabilir. Rol grubu, aynı `AppRole` kaydına bağlı kullanıcılardır. Grup izni o role bağlı herkesi etkiler; kullanıcıya özel istisna `AppUserPermissionOverrides` tablosunda tutulur. Aynı kullanıcı için özel izin, rolün varsayılan iznini geçersiz kılar.

AI komutları (ör. “Ayşe Yılmaz'a depo oluşturma yetkisi ver”, “Depo Sorumlusu rol grubundan malzeme silme yetkisini al”, “Ayşe Yılmaz'ı Depo Sorumlusu rolüne ata”) tarayıcıda yerel olarak hazırlanır. Hedef, izin/rol ve etkilenecek kullanıcı kapsamı onay kartında gösterilir. Yazma isteği yalnızca açık onaydan sonra mevcut Admin API'sine gönderilir; API `users.manage` iznini her istekte kontrol eder. Yönetim komutları ve hedef kayıt ayrıntıları Gemini'ye gönderilmez.

`Sistem Yöneticisi` rolünün izinleri AI ile de değiştirilemez ve bu role bağlı kullanıcı devre dışı bırakılamaz veya başka role taşınamaz. En az bir etkin kullanıcıda `users.manage` izni kalması API tarafından korunur. Etkili izinler her API isteğinde rol izinleri ile kullanıcı özel izinleri birleştirilerek hesaplanır; kullanıcı/rol değişikliği bir sonraki istekte geçerli olur.

## Mimari notlar

1. React API çağrılarına Bearer oturum anahtarını ekler. Anahtar `sessionStorage` içinde tutulur; Gemini anahtarı istemciye verilmez.
2. HYS API özel Data Protection tabanlı 8 saatlik Bearer oturumu doğrular; her istek kullanıcının etkinlik durumunu ve güncel rol izinlerini denetler.
3. Parolalar PBKDF2-SHA256, 310.000 iterasyon ve rastgele salt ile saklanır.
4. `PermissionMiddleware` API controller/HTTP işlemine göre izin kontrolü yapar. AI sohbeti kimlik doğrulamadan geçer; HYS kayıtları dış modele açılmaz.
5. Kullanıcı ve rol kayıtları `AppUsers`, `AppRoles`, `AppPermissions`, `AppRolePermissions` tablolarındadır. Şema değişiklikleri EF Core migration ile uygulanır.
6. Yerel geliştirmede `Program.cs` migration'ları otomatik uygular. Dağıtımda migration'ı kontrollü biçimde uygulayın; uygulama başlangıcında canlı şema değişikliğini otomatikleştirmeyin.
7. Ekran adları, menü hiyerarşisi ve ekran izinleri `hys.client/src/data/menuRegistry.js` içinde tanımlanır. AI ekran keşfi bu kaynaktan türetilir; yeni menü için ayrıca AI ekran kataloğu kaydı gerekmez. Türkçe normalizasyon, liste/tanım ifadelerinin ortak eşleştirilmesi ve belirsiz sonuçların açılmaması `hys.client/src/utils/assistantIntentResolver.js` içindedir.

## Elle doğrulama adımları

1. HYS API'yi başlatın; `AddUserRolesPermissions`, `AddUserScopedSettingsAndLoginLockout` ve `AddUserPermissionOverrides` migration'ları Development ortamında uygulanır.
2. İlk yönetici hesabını oluşturup giriş yapın. Sistem menüsünden kullanıcı/rol ekranının açıldığını doğrulayın.
3. Yeni bir test rolü oluşturun, yalnızca gerekli modül/işlem izinlerini verin ve bir kullanıcıyı o role atayın.
4. Yetkisiz modülün menüde görünmediğini ve API isteğinin 403 döndürdüğünü doğrulayın.
5. Test dış HTTP isteğini yakalayarak yalnızca filtrelenmiş son sorunun gönderildiğini; ekran/kılavuz/geçmiş, HYS kayıtları ve stok verilerinin gövdede bulunmadığını doğrulayın.
6. Yönetici hesabıyla kullanıcıya özel izin verin, rol grubuna izin verin ve rol atama komutlarını onaylayın; normal kullanıcının yönetim API'sinden 403 aldığını, sistem yöneticisinin izinlerinin değişmediğini doğrulayın.
