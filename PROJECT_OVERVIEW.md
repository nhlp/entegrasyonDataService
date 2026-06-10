# Nebim-Ulutrans Entegrasyon Projesi

## Genel Amaç
Bu proje, Nebim ile Ulutrans WMS arasında veri entegrasyonu yapan bir Windows uygulaması ve hizmetidir. Temel işlevler:
- Nebim veritabanından ürün, cari ve sipariş verilerini alıp Ulutrans SOAP servisine göndermek
- Ulutrans üzerinden gelen outbound/inbound teslimat verilerini Nebim REST entegratörüne JSON olarak göndermek
- Süreçleri zamanlanmış servis veya kullanıcı arayüzü ile çalıştırmak

## Ana Bileşenler
- `Program.cs`: Uygulamayı Windows Forms olarak başlatır veya TopShelf tabanlı Windows Hizmeti moduna geçirir.
- `MainForm.cs`: UI üzerinden işlem başlatma, ayar kaydetme, log gösterme, otomatik zamanlayıcı vb. sağlar.
- `ConfigManager.cs`: `secrets.json` veya `Settings.settings` içinden konfigürasyon yükler.
- `IntegrationManager.cs`: Tam entegrasyon döngüsünü yönetir ve SOAP tabanlı Ulutrans senkronlarını yürütür.
- `SoapClient.cs`: Ulutrans SOAP çağrılarını oluşturur ve gönderir.
- `DataService.cs`: SQL Server üzerinden stored procedure çağrıları yapar ve XML üretir.
- `InboundIntegrationService.cs`: Ulutrans XML sonuçlarını parse ederek Nebim REST modeline dönüştürür.
- `NebimRestClient.cs`: Nebim IntegratorService REST oturumunu yönetir; `RunProc` ve `Post` JSON çağrılarını yapar.

## Konfigürasyon
`ConfigManager` aşağıdaki değerleri kullanır:
- `ApiUrl`: Ulutrans SOAP servisi URL'si
- `ApiUrlExt`: Ulutrans genişletilmiş servis URL'si
- `ApiUsername` / `ApiPassword`: SOAP servis kimlik bilgileri
- `SqlConnectionString`: Veritabanı bağlantısı
- `CompanyCode`, `WarehouseCodes`: Entegrasyon varsayılan şirket ve depo kodları
- `NebimIntegratorUrl`: Nebim REST entegratörünün temel adresi
- `BatchSize`: DataTable tabanlı SOAP gönderimlerinde batch boyutu
- `EnableFlowThrough`: Outbound FlowThrough XML gönderimi aktifse
- `EnableVerboseXmlLog`: SOAP XML gövdesini loglama

Bu yapı `secrets.json` içinde saklanır.

## Ulutrans SOAP Akışı
`SoapClient.cs` iki temel işlevi destekler:

1. `SendSoapRequestAsync(string methodName, string tableName, DataTable data)`
   - `ConstructSoapXml` ile DataTable içeriklerinden SOAP envelope üretir.
   - `methodName` tipik olarak `addFirmMaster`, `addSKUMaster`, `addSKUBarcode`, `addSKUProp`, `addSKUProductTree` gibi tablo transferleri için kullanılır.
   - Namespace ve wrapper elementleri `axat:`, `wms:`, `sku:` vb. olarak inşa edilir.

2. `SendSoapRequestAsync(string methodName, string xmlPayload, string? flowThroughXml = null, bool useExtService = false)`
   - `addInboundOrder`, `addOutboundOrder`, `addInboundFlowThrough`, `getInboundATFList`, `getOutBoundDeliveryList` gibi özel XML payload metodları için kullanılır.
   - Her SOAP isteğinde `tem:username` ve `tem:password` doğrudan `<soapenv:Body>` altına yerleştirilir.
   - `PostEnvelopeAsync` ile `SOAPAction` header'ı `IAxataServicePool` veya `IAxataServicePoolEXT` bazında ayarlanır.

### Gönderilen SOAP metodları
- `addFirmMaster` → `ENT002` tablosu
- `addFirmAddress` → `ENT002_ADR`
- `addSKUMaster` → `ENT004`
- `addSKUBarcode` → `ENT003`
- `addSKUProp` → `ENT004_PROP`
- `addSKUProductTree` → `ENT022`
- `addInboundOrder` → `InboundOrderV1` XML
- `addOutboundOrder` → `OutboundOrderV1` XML
- `addInboundFlowThrough` → `InboundFlowThroughList` XML
- `getInboundATFList` → inbound ATF sorgusu
- `getOutBoundDeliveryList` → outbound teslimat sorgusu
- `updIntegrationTable` → statü güncelleme

### Önemli notlar
- `IntegrationManager` inbound/outbound siparişleri tek tek gönderir (`GetInboundOrderXmlList`, `GetOutboundOrderXmlList`) çünkü 10000 satır limiti vardır.
- `UpdateStatusAsync` Ulutrans içindeki `ENT006`/`ENT016_IRS` tablolarında `S06STAT` ve `S16STAT` alanlarını `1` olarak günceller.

## SQL Veri Kaynakları
`DataService.cs` Ulutrans tarafı için veritabanı sorgularını yönetir. Ana stored procedure ve sorgu isimleri:
- `qry_ExportAccountForUlustrans` → `GetFirmMasterTable`
- `qry_ExportAccountAddressForUlustrans` → `GetFirmAddressTable`
- `qry_ExportProductForUlustrans` → `GetProductTable`
- `qry_ExportProductBarcodeForUlustrans` → `GetBarcodeTable`
- `qry_ExportProductPropertyForUlustrans` → `GetProductPropTable`
- `qry_ExportProductTreeForUlustrans` → `GetProductTreeTable`
- `qry_GoodsInForUlustrans` → inbound sipariş XML üretimi
- `qry_GoodsOutForUlustrans` → outbound sipariş XML üretimi
- `qry_GoodsOutForRetailUlustrans` → e-ticaret outbound sipariş XML üretimi

### XML üretimi
- `GetInboundOrderXmlList`: `qry_GoodsInForUlustrans` sonuçlarını `S13BNUM` bazında gruplar, `wms:InboundOrderV1` ve `wms:ENT013_MST` / `wms:ENT013_List` yapısı üretir.
- `GetOutboundOrderXmlList`: `S00TESN` bazında gruplar, `wms:OutboundOrderV1`, `wms:ENT000`, `wms:ENT001_List` yapısını üretir.
- Her outbound sipariş için ayrıca `FlowThroughXml` oluşturulur; bu XML `InboundFlowThroughList` olarak gönderilebilir.
- Boş değerler için `xsi:nil="true"`, boş stringler için `<Tag />` biçimi kullanılır.

## Nebim REST Entegrasyonu
`NebimRestClient.cs` Nebim tarafına JSON tabanlı çağrılar yapar.

### Oturum Yönetimi
- `/IntegratorService/connect` URL'sine GET yapar.
- Yanıt URL'sinde `/(S(...))` bulunursa session bazlı URL adresini günceller.
- Session 15 dakika sonra yenilenir.

### REST çağrıları
- `RunProcAsync(procName, parameters)`
  - POST `/IntegratorService/RunProc` JSON: `{ ProcName, Parameters }`
  - Gerekirse fallback GET pattern denemesi yapar.
- `PostModelAsync(modelType, modelData)`
  - POST `/IntegratorService/Post` JSON gövdesi ile model gönderir.

### Hata yönetimi
- Yanıt gövdesi bir HTML login sayfası veya session hatası dönerse bağlantıyı yeniler.
- `miktar yetersiz` veya `zaten var` türü hata metinleri özel olarak başarılı sayılabilir.
- Hatalı JSON veya düz metin hatalar `Logger` ile yazılır.

## OP 9 / Outbound Nebim Entegrasyonu (`InboundIntegrationService.cs`)
- `SyncReturnsFromUlustrans`:
  - Ulutrans SOAP ile `getOutBoundDeliveryList` çağrısı yapar.
  - `OutboundDelivery` XML sonuçlarını parse eder.
  - Her `S07TESL` sipariş numarası için `Model59`, `Model60` veya `Model54` Nebim modeline dönüştürür.
  - `GetDispOrder` Nebim prosedürüyle `DispOrderLineID` ve adres bilgisi çözer.
  - Modeli `PostModelAsync` ile Nebim'e JSON olarak gönderir.
  - Gönderim başarılıysa Ulutrans tarafında `S06STAT=1` güncellemesi yapar.

### Önemli davranışlar
- `GetDispOrderOnly`: sadece `GetDispOrder` kullanılır, `GetASN` kullanılmaz.
- Miktar eşleştirmesinde tam miktar, yeterli miktar ve son çare olarak ilk uygun satır seçilir.
- `CustomerCode` / `SubCurrAccID` ve `ToWarehouseCode` gibi alanlar `S06FIRM` değerinden ayrıştırılır.
- Nebim hataları veritabanına `LogNebimErrorToDb` ile kaydedilir.

## OP 10 / Inbound Nebim Entegrasyonu (`InboundIntegrationService.cs`)
- `SyncInboundToNebim`:
  - Ulutrans SOAP ile `getInboundATFList` çağrısı yapar.
  - `ENT016_IRS` XML öğelerini parse eder.
  - Her `S16IRSN` grubu için `Model55` oluşturur.
  - `GetASN` Nebim prosedürüyle `OrderAsnLineID` çözer.
  - Modeli `PostModelAsync` ile Nebim'e JSON olarak gönderir.
  - Gönderim başarılıysa Ulutrans tarafında `S16STAT=1` güncellemesi yapar.

### Önemli davranışlar
- `GetAsnOnly` yalnızca `GetASN` kullanır.
- `OrderAsnLineID` GUID formatında tutulur.
- `Model55` sabit değerlerle (`IsOrderBase`, `WarehouseCode`, `CompanyCode`, `Series`, vb.) inşa edilir.
- Eğer satır ID bulunamazsa o satır atlanır.

## Otomatik Çalışma
- `Program.cs`:
  - `-auto`: tam entegrasyon döngüsünü senkron şekilde çalıştırır.
  - `--test-mock-sync`: örnek XML ile `ProcessReturnsXml` testini çalıştırır.
  - `--debug-sp`: `NebimRestClient` ile `GetDispOrder` ve `GetASN` testi yapar.
  - `--test-nebim-connect`: Nebim bağlantısını kontrol eder.
- Windows hizmeti modu:
  - `NebimIntegrationService` her `intervalMinutes` döngüsünde çalışır.

## Ek Notlar
- `DataService.EnsureLogTableExists` hata log tablosunu `zt_Ulus_Error_Logs` olarak oluşturur.
- `SyncStateManager` senkronizasyon zaman bilgilerini saklar.
- `Logger` hem UI hem dosya bazlı loglama yapar.

## Özet
- Ulutrans tarafı: XML + SOAP
- Nebim tarafı: JSON + REST
- `PROJECT_OVERVIEW.md` bu projeyi anlamak için merkezi özet kaynağıdır.
- `IntegrationManager` master veri + Ulutrans sipariş gönderimlerini, `InboundIntegrationService` ise Ulutrans'tan gelen verileri Nebim'e aktarmayı sağlar.
`