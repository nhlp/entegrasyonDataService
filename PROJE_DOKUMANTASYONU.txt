# Ulutrans - Nebim Entegrasyon Projesi Dokümantasyonu

Bu belge, Nebim V3 ve Ulutrans sistemleri arasındaki entegrasyonu sağlayan C# uygulamasının mimarisini, kullanıcı arayüzünü (UI), arkada çalışan operasyonların detaylarını ve projeyi devralacak yeni yazılımcılar için önemli teknik bilgileri içermektedir.

---

## 1. Proje Mimarisinin Özeti
Proje, hem masaüstü arayüzü (WinForms) hem de arka planda çalışan bir Windows Service (TopShelf altyapısı ile) barındırmaktadır.

* **MainForm.cs**: Yönetim, yapılandırma ve test için kullanılan Windows Forms arayüzüdür.
* **IntegrationManager.cs**: Tüm entegrasyon döngülerini (Full Cycle), manuel gönderimleri ve farklı operasyonları yöneten ana sınıftır.
* **DataService.cs**: Nebim veritabanından (SQL) gerekli verileri okuma işlemlerini üstlenir. İlgili tablolar (ENT002, ENT004 vb.) için `DataTable` veya XML string döndüren metodları barındırır.
* **SoapClient.cs**: Ulutrans tarafındaki SOAP tabanlı web servislerine çağrı yapmak (Request/XML oluşturmak ve göndermek) ile yükümlüdür.
* **InboundIntegrationService.cs**: Ulutrans'tan alınan bilgilerin (ATF, Outbound İrsaliye vb.) işlenmesi ve muhtemelen Nebim tarafına aktarılması (geriye dönük senkronizasyon) gibi süreçleri yönetir.
* **ConfigManager.cs / secrets.json / Settings**: Şifreler ve API bağlantı bilgileri, periyot ayarları gibi konfigürasyonların yönetilmesi için kullanılır.

---

## 2. Kullanıcı Arayüzü (UI) Kullanımı
Kullanıcı arayüzü, `MainForm` üzerinden aşağıdaki gibi kullanılır:

### A. Parametreler ve Ayarlar
* **API ve Veritabanı Ayarları:** Yukarıdaki bölümde ERP (Nebim) SQL bağlantı dizesi ile Ulutrans API Link, Kullanıcı Adı ve Şifre girilip "Save Settings" butonuyla kalıcı olarak (secrets.json/Settings.settings içine) kaydedilir.
* **Zaman Filtreleri & Depo:** 
  * "Hours": Ana veri tabloları (Ürün, Firma vb.) için geriye dönük kaç saatlik değişimin alınacağını belirler. 
  * "Days": Siparişler ve ATF gibi hareket verileri için geriye dönük kaç günlük verilerin taranacağını belirler.
  * "Warehouse Code": Hangi depo/depolara işlem yapılacağını belirtir (Örn: 5).

### B. Otomatik Zamanlayıcı (Auto-Timer)
* "Auto-Timer Enabled" seçeneği işaretlenirse, sistem belirtilen dakikada bir (örneğin 60 dk) otomatik olarak "Full Cycle" (Tüm Master Veriler -> Siparişler -> Geri Senkronizasyon) çalıştırmaya başlar. 
* Bu işlem `IntegrationManager.RunFullCycleAsync` fonksiyonunu tetikler.

### C. Operasyon Butonları
Her operasyonun yanında **"Send / Get"** (Çalıştır) ve **"Preview"** (Önizleme) olmak üzere iki buton bulunur.
* **Preview:** İlgili datayı SQL'den çeker ve Ulutrans'a gidecek XML'i (veya veriyi) ekrandaki log panelinde gösterir. Veriyi göndermez.
* **Send/Get:** Veriyi çeker, XML'e çevirir ve Ulutrans SOAP servisine iletir (veya tersini yapar). Log ekranında başarı/hata durumunu belirtir.

### D. Özel Paneller
* **Get Inbound ATF / Get Outbound Delivery:** Ulutrans'tan şirket, depo ve statü (örn: 0-New, 1-Processed) filtreleri verilerek gelen kargo (ATF) ve giden kargo/irsaliye süreçlerini aramak/çekmek için kullanılır.
* **Statü Sıfırlama (Ulutrans):** Sistemde hatalı işlenen veya tekrardan işlenmesi gereken siparişlerin (S06SIRA veya S16SIRA) ID'leri satır satır dökülerek, o siparişlere ait statüleri `0`'a sıfırlayarak siparişin yeniden işlenebilir (Send edilebilinir) olmasını sağlar.
* **Send FlowThrough:** Kutucuk işaretliyse (📦 Send FlowThrough), Outbound (Giden) Sipariş gönderilirken otomatik olarak flowthrough/paketleme detaylarını da `addInboundFlowThrough` metodu ile servise yollar.

---

## 3. Operasyonlar ve Nasıl Çalıştıkları

Sistem 10 ana operasyona ayrılmıştır:

1. **Firm Master (ENT002) - `addFirmMaster`:** 
   Belirtilen saat (`Hours`) geriye dönük olarak sisteme yeni kaydedilmiş veya güncellenmiş müşteri/firma ana kayıt verilerini Nebim'den alır ve gönderir.
2. **Firm Address (ENT002_ADR) - `addFirmAddress`:** 
   Firma adres verilerini gönderir.
3. **Product Master (ENT004) - `addSKUMaster`:** 
   Ürün ana bilgileri (SKU).
4. **Product Barcode (ENT003) - `addSKUBarcode`:** 
   Ürünlere ait barkod bilgileri.
5. **Product Prop (ENT004_PROP) - `addSKUProp`:** 
   Ürün özellikleri (Renk, Beden, Sezon vb.).
6. **Product Tree (ENT022) - `addSKUProductTree`:** 
   Ürün ağacı veya asorti/set yapısına ait veriler.
7. **Inbound Order - `addInboundOrder`:** 
   Nebim içindeki bekleyen mal kabul/giriş siparişlerini Ulutrans'a gönderir ("Days" ve "Warehouse Code" üzerinden filtreler). Son güncellemeler ile her sipariş, Web servisteki limit problemini (Max 10.000 limit error) aşmak için **ayrı ayrı SOAP requestler** şeklinde döngüyle gönderilir.
8. **Outbound Order - `addOutboundOrder`:** 
   Nebim'deki satış/sevk irsaliyesi ve siparişleri gönderir. Inbound için yapılan iyileştirme gibi, her sipariş teker teker SOAP request'lere konularak iletilir. Eğer FlowThrough seçiliyse (`addInboundFlowThrough`) ek paketi de servise iletilir.
9. **Outbound Nebim Integration - `nebimIntegration` / `SyncReturnsFromUlustrans`:** 
   Ulutrans sisteminde paketlenip yola çıkan (WMS_to_Host haraketindeki) siparişleri alıp, Nebim tarafında durumlarını muhtemelen sevk edildi vb. olarak günceller/geri besler.
10. **Inbound Nebim Integration - `nebimInboundIntegration` / `SyncInboundToNebim`:** 
    Ulutrans sistemindeki depoya giren malzeme alımlarını (ATF onaylarını) Nebim'e geri aktararak irsaliye kapanışı veya fiş oluşturma işlemlerini yapar.

*Not: 1 ile 6 arasındaki Master data gönderimleri standart SOAP metodları ve `SendSoapRequestAsync(soapMethod, tableName, dataTable)` parametreleriyle **Batch** (Parçalı) 10.000 veri satırından büyükleri keserek çalışacak the şekilde dizayn edilmiştir.*

---

## 4. Bir Sonraki Yazılımcı İçin Teknik Bilgilendirme ve Uyarılar

Bu projeyi geliştirmeye veya bakıma devam edecek yazılımcı için dikkat edilmesi gereken kritik tasarım kalıpları ve kurallar:

### A. 10.000 Kayıt Limiti (API Limitation)
Ulutrans'ın eski yapısı veya API sunucuları *10.000*'den fazla satır bulunan XML listelerini reddetmektedir (Hata: `The list contains more than 10000 records`).
* **Siparişlerde Çözüm:** `IntegrationManager.cs` içerisinde yer alan `RunInboundOrdersIndividuallyAsync` ve `RunOutboundOrdersIndividuallyAsync` metodlarında görebileceğiniz gibi sipariş XML'i bütünüyle oluşturulup tek seferde **ATILAMAZ**. Veritabanından order bazlı parçalanıp her sipariş tek tek `addInboundOrder` vs olarak atılmaktadır.
* **Master Datada Çözüm:** `RunSingleTableOperationAsync` içerisinde veriler `BatchSize`'a göre paginate (kesilmiş) edilerek örneğin 5.000 veya kısıt ne ise o limit kadar yollanır.
Bu limit durumunu hiçbir zaman göz ardı etmeyin. Eğer yeni bir tablo entegrasyonu yazacaksanız, DataTable okumasını veya gönderimini mutlaka Batch mantığı ile yapın.

### B. SOAP XML Yaratımı ve Boş Karakter Hataları (Serialization)
`SoapClient.cs` içerisinde istekler manuel bir şekilde XML node'larına (`XDocument` veya string concat) dizilerek oluşturulmaktadır. Sayısal veri tipleriyle parsing işlemi yapılırken, örneğin `quantity` (miktarların 1 olarak gitmesi veya parse hataları nedeniyle "Miktar Boş Olamaz" hataları) sıklıkla yaşanmış ve onarılmıştır.
Gelecekte yeni bir alan eklenirken:
* Decimal verileri `ToString("0.##", CultureInfo.InvariantCulture)` formatına uyumlu iletin (Virgül vs nokta karmaşasını engellemek için).
* Tarihleri `yyyy-MM-ddTHH:mm:ss` ISO formatında iletin.

### C. Statü Yönetimi (Workflow States)
Siparişlerin sisteme tekrar işlenmelerini veya Ulutrans tarafındaki durumlarını belirleyen statüler genellikle `0` (Yeni) ve `1` (İşlendi) durumlarıdır. 
Eğer Nebim bir datayı işledi ise Ulutrans'a o verinin ID'sini (`S06SIRA` / `S16SIRA`) barındıran bir statü güncellemesi yapılmalıdır ki, bu döngü `SyncReturnsFromUlustrans` metodu içinde kendini tekrarlamasın (yani duplike sipariş işlenmesin). UI tarafındaki **Statü Sıfırlama** paneli tamamen bu hataya düşen veya baştan yollanması gereken logların düzeltilmesi içindir.

### D. Windows Service Olarak Çalıştırma (TopShelf)
Masaüstü uygulamasına ek olarak proje TopShelf paketi entegre edilerek `Windows Service` olarak hizmet vermektedir. `Program.cs` içerisini incelediğinizde uygulamanın eğer service olarak komut satırından tetiklenirse (`NebimToUlustransIntegrator.exe install` ve `NebimToUlustransIntegrator.exe start`) arkaplanda Console App formatında çalışarak periyodik işlemlerin bir Timer servisi içerisinde döngüye oturtulduğunu göreceksiniz. Loglar bu moddayken, `rtbLog` arayüzü olmadığından dolayı sistemdeki file loggera veya olay görüntüleyicisine (Event Log) yansıtılabilir. Ayrıntılar için `WINDOWS_SERVICE_REHBER.md` dosyasına mutlaka başvurun.

### E. Geliştirme İpuçları
* Proje performans optimizasyonu kapsamında DataTable ve `SqlDataAdapter` modelinden yavaş yavaş `SqlDataReader` ve asenkron iterator okumalara (veya yield pattern'i) çevrilebilir. Bu sayede bellek kullanımı yarı yarıya düşürülecektir.
* Her zaman yeni geliştirdiğiniz işlemi UI üzerinde **Preview** butonuna tıklayarak ürettiğiniz XML stringini logdan okuyun. O XML stringinin geçerliliğini test etmeden Send yapmayın.
* Eğer bir Siparişin alınamadığı şikayeti gelirse; `DataService.cs` içerisindeki ilgili Store Procedure/SQL Query'sini ve özellikle tarih filtrenin doğru parse edilip edilmediğini kontrol edin. Genelde `lastNDays` parametresinin kaymaları buna sebep olmaktadır.
