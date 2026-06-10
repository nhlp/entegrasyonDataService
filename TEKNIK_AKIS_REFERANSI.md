# Nebim ↔ Ulutrans Entegrasyon — Teknik Akış Referansı

> Bu dosya, projenin **ne yaptığını, hangi servisle hangi XML/JSON üzerinden konuştuğunu** uçtan uca anlatır.
> Amaç: her seferinde tüm kodu yeniden okumadan, hangi verinin nereden alınıp nereye nasıl gönderildiğini hızlıca hatırlamak.
> İlişkili dosya: genel mimari/UI anlatımı için `PROJE_DOKUMANTASYONU.md`, servis kurulumu için `WINDOWS_SERVICE_REHBER.md`.

---

## 1. Tek Cümlede Proje

İki sistemi birbirine bağlayan bir köprü (C# / .NET WinForms + TopShelf Windows Service):

- **Nebim V3 (ERP)** — SQL Server veritabanı + REST tabanlı `IntegratorService`.
- **Ulutrans (WMS / Axata)** — SOAP web servisi (`IAxataServicePool` / `IAxataServicePoolEXT`).

Veri **iki yönde** akar:

| Yön | Kaynak | Hedef | Taşıyıcı |
|-----|--------|-------|----------|
| **İleri (Push)** | Nebim SQL (Stored Procedure) | Ulutrans WMS | **SOAP XML** |
| **Geri (Pull + Write-back)** | Ulutrans WMS (SOAP) | Nebim REST `IntegratorService` | Ulutrans'tan **SOAP XML** çekilir → Nebim'e **JSON** yazılır |

---

## 2. İki Dış Servis ve Adresleri

Konfigürasyon `secrets.json` üzerinden gelir (`ConfigManager` / `AppConfig`).

### A. Ulutrans WMS — SOAP
- `ApiUrl` → standart servis (`IAxataServicePool`). Push operasyonları (master + order ekleme).
- `ApiUrlExt` → EXT servis (`IAxataServicePoolEXT`). Statü güncelleme (`updIntegrationTable`) burada çalışır.
- Kimlik: SOAP body içinde `<tem:username>` / `<tem:password>` (bare style, body'nin doğrudan çocuğu).
- HTTP header: `SOAPAction: "http://tempuri.org/{IAxataServicePool|IAxataServicePoolEXT}/{methodName}"`, `Content-Type: text/xml; charset=utf-8`.
- Kod: [SoapClient.cs](SoapClient.cs)

### B. Nebim IntegratorService — REST/JSON
- `NebimIntegratorUrl` (varsayılan `http://localhost:1923`).
- Önce `GET /IntegratorService/connect` → cookie + session bazlı URL (`/(S(...))/`) alınır. Session 15 dk sonra yenilenir.
- İki endpoint:
  - `POST /IntegratorService/RunProc` — saklı yordam çağırır (lookup için), gövde: `{ "ProcName": "...", "Parameters": [...] }`.
  - `POST /IntegratorService/Post` — bir "model" (irsaliye/fiş) yazar, gövde: model JSON'u.
- Kod: [NebimRestClient.cs](NebimRestClient.cs)

---

## 3. İLERİ YÖN — Nebim SQL → Ulutrans (SOAP Push)

Her operasyon bir **Stored Procedure**'den veri çeker, **SOAP XML**'e çevirir, Ulutrans'a POST eder.
Ana sınıf: [IntegrationManager.cs](IntegrationManager.cs), XML üretimi: [DataService.cs](DataService.cs), zarf: [SoapClient.cs](SoapClient.cs).

### 3.1. Master Data (6 operasyon) — `RunSingleTableOperationAsync`
Bunlar **DataTable** olarak okunur, `BatchSize` (varsayılan 5000) parça parça gönderilir (10.000 satır limiti için). XML zarfı `ConstructSoapXml` tarafından üretilir.

| # | Operasyon | SOAP Method | Stored Procedure | SQL Param | List Wrapper / Inner Tag |
|---|-----------|-------------|------------------|-----------|--------------------------|
| 1 | Firm Master | `addFirmMaster` | `qry_ExportAccountForUlustrans` | `@LastNHour` | `axat:FirmMasterList` / `wms:FirmMaster` > `wms:ENT002` |
| 2 | Firm Address | `addFirmAddress` | `qry_ExportAccountAddressForUlustrans` | `@LastNHour` | `axat:FirmAddressList` / `mod:FirmAddress` > `mod:ENT002_ADR` |
| 3 | Product Master | `addSKUMaster` | `qry_ExportProductForUlustrans` | `@LastNHour` | `axat:SKUMasterList` / `sku:SKUMaster` > `sku:ENT004` |
| 4 | Product Barcode | `addSKUBarcode` | `qry_ExportProductBarcodeForUlustrans` | `@LastNHour` | `axat:ENT003_List` / (wrapper yok) > `ENT003` |
| 5 | Product Property | `addSKUProp` | `qry_ExportProductPropertyForUlustrans` | `@LastNHour` | `axat:ENT004_PROP_List` / `sku:ENT004_PROP` |
| 6 | Product Tree | `addSKUProductTree` | `qry_ExportProductTreeForUlustrans` | `@LastNHour` | `axat:ENT022_List` / `sku:ENT022` |

**Önemli kurallar (`ConstructSoapXml`):**
- Alan değerleri **bare** (prefix'siz) tag'lerle; her satır SP'nin döndürdüğü kolon adıyla yazılır.
- Boş değer → `<Kolon xsi:nil="true" />`.
- `addFirmMaster` özel: kolonlar sabit sırayla yazılır ve bazıları hariç tutulur (`S02ADR3`, `S02TEL1`, `S02TEL2`).

**Örnek (addSKUBarcode) gönderilen zarf — kısaltılmış:**
```xml
<soapenv:Envelope xmlns:soapenv="..." xmlns:tem="http://tempuri.org/" xmlns:axat="http://axatawms" ...>
  <soapenv:Body>
    <tem:username>***</tem:username>
    <tem:password>***</tem:password>
    <axat:ENT003_List>
      <ENT003><BARKOD>868...</BARKOD><SKU>...</SKU>...</ENT003>
      <ENT003>...</ENT003>
    </axat:ENT003_List>
  </soapenv:Body>
</soapenv:Envelope>
```

### 3.2. Inbound Order (Mal Kabul Siparişi) — `addInboundOrder`
- Metod: `RunInboundOrdersIndividuallyAsync` → her sipariş **AYRI SOAP request** (10.000 limiti için).
- SP: `qry_GoodsInForUlustrans`, paramlar `@LastNDay`, `@WarehouseCodes`.
- XML üretimi: `GetInboundOrderXmlList`, sipariş bazında `S13BNUM` ile gruplanır.
- Yapı: `wms:InboundOrderV1` > `wms:ENT013_MST` (master) + `wms:ENT013_List` > `ENT013` (satırlar).
- Zarf: SoapClient `addInboundOrder` dalı → payload `axat:InboundOrderList` içine sarılır. `wms` namespace = `...Models.Inbounds`.

### 3.3. Outbound Order (Sevk/Satış Siparişi) — `addOutboundOrder`
- Metod: `RunOutboundOrdersIndividuallyAsync` → her sipariş ayrı SOAP request.
- SP: `qry_GoodsOutForUlustrans` (DataSet döndürür: Tablo[0]=siparişler, Tablo[1]=FlowThrough referansları), paramlar `@LastNDay`, `@WarehouseCodes`.
- XML üretimi: `GetOutboundOrderXmlList`, sipariş `S00TESN` ile gruplanır.
- Yapı: `wms:OutboundOrderV1` > `wms:ENT000` (header) + `wms:ENT001_List` > `ENT001` (satırlar). `wms` namespace = `...Models.Outbound`.
- Zarf: payload `axat:OutboundOrderList` içine sarılır.

### 3.4. FlowThrough (opsiyonel ek) — `addInboundFlowThrough`
- Sadece `EnableFlowThrough = true` iken, **outbound order başarıyla gittikten sonra** ikinci bir request olarak gider.
- XML: `InboundFlowThroughList` > `ax:ENT013_MST_DSIP_REF` (alan bazında `ax:` prefix kuralları `GetOutboundOrderXmlList` içinde). Kaynak: SP'nin 2. tablosu veya ana tablodaki `S13_...` kolonları.
- Zarf farklı: method default namespace `http://tempuri.org/`, kimlik prefix'siz `<username>/<password>`.

### 3.5. E-Ticaret Outbound (varyant) — `addOutboundOrder`
- Metod: `RunOutboundRetailOrdersIndividuallyAsync`, SP: `qry_GoodsOutForRetailUlustrans`.
- Aynı `addOutboundOrder` yapısı + ek e-ticaret header alanları (`S00INT1/2`, `S00EC_*`).

---

## 4. GERİ YÖN — Ulutrans (SOAP) → Nebim (REST/JSON)

Ana sınıf: [InboundIntegrationService.cs](InboundIntegrationService.cs). İki operasyon (OP 9, OP 10).
Akış her ikisinde de: **(1)** Ulutrans'tan SOAP ile liste çek → **(2)** XML parse et → **(3)** her satır için Nebim'den `RunProc` ile ID bul → **(4)** Nebim'e `POST` model (JSON) → **(5)** başarılıysa Ulutrans'ta statüyü `1` yap.

### 4.1. OP 9 — Outbound Nebim Integration (`SyncReturnsFromUlustrans`)
Ulutrans'ta paketlenip sevk edilen çıkış irsaliyelerini Nebim'e işler.

1. **Çek (SOAP):** `getOutBoundDeliveryList`, payload:
   ```xml
   <OutboundDeliveryQuery xmlns="">
     <CompanyCode>EF</CompanyCode>
     <WarehouseCode>01</WarehouseCode>
     <Status>0</Status>
     <MovementType>WMS_to_Host</MovementType>
   </OutboundDeliveryQuery>
   ```
   > Not: depo `5` ise OP9 için `01`'e dönüştürülür; şirket varsayılanı `EF`.
2. **Parse:** `OutboundDelivery` → `ENT006` (header), `ENT009` (irsaliye/e-waybill), `ENT007` (satırlar). Satırlar `S07TESL` (Nebim sipariş no) ile gruplanır.
3. **Model seçimi** — `S07TESL` prefix'ine göre (`ModelMapper`):
   | Prefix | Model | ModelType | Anlam |
   |--------|-------|-----------|-------|
   | `1-S`  | `Model59` | 59 | Toptan Satış İrsaliyesi |
   | `1-WS` | `Model60` | 60 | Konsinye Sevk İrsaliyesi |
   | `1-ES` | `Model54` | 54 | İhracat İrsaliyesi |
4. **ID lookup (REST `RunProc`):** `GetDispOrder` çağrılır (param `DispOrderNumber`, `SKU`) → `DispOrderLineID`, `ShippingPostalAddressID`, `ToWarehouseCode`, `SubCurrAccID`, `Qty1`. Miktar-bilinçli eşleştirme (ters sıra sorununu çözmek için).
5. **Yaz (REST `Post`):** `PostModelAsync(model.ModelType, model)` → JSON gövde. Satır yoksa gönderilmez.
6. **Write-back (SOAP EXT):** başarılıysa `UpdateStatusAsync("ENT006", "S06SIRA", [...], "S06STAT", "1")`.

### 4.2. OP 10 — Inbound Nebim Integration (`SyncInboundToNebim`)
Ulutrans depoya giren mal kabullerini (ATF) Nebim'e işler.

1. **Çek (SOAP):** `getInboundATFList`, payload `InboundDeliveryQuery` (`CompanyCode` varsayılan `1`, `WarehouseCode` varsayılan `5`).
2. **Parse:** `ENT016_IRS` kayıtları `S16IRSN` + `S16FIRM` ile gruplanır.
3. **Model:** her zaman `Model55` (ModelType 55, Mal Kabul/İade). Sabitler: `WarehouseCode="5"`, `CompanyCode=1`, `Series="C"`, `IsOrderAsnBase=true`, `OfficeCode="M"`. Tarih `S16IRST` → `dd.MM.yyyy`, saat `S16IZMN` → `HH:mm:ss`.
4. **ID lookup (REST `RunProc`):** `GetASN` (param `OrderAsnNumber`=`S16SIPN`, `SKU`=`S16SKU`) → `OrderAsnLineID` (GUID, büyük harfe çevrilir). ASN ID bulunamayan satır atlanır.
5. **Yaz (REST `Post`):** `PostModelAsync(55, model)`.
6. **Write-back (SOAP EXT):** başarılıysa `UpdateStatusAsync("ENT016_IRS", "S16IRSN", [...], "S16STAT", "1")`.

### 4.3. Nebim'e gönderilen JSON modeli (örnek — Model55 / OP10)
`PostModelAsync` `JsonSerializer.Serialize(model)` ile gönderir. `NebimModelBase` ortak alanları + modele özel alanlar (`NebimModels.cs`):
```json
{
  "ModelType": 55,
  "IsCompleted": true,
  "ShipmentMethodCode": "1",
  "DeliveryCompanyCode": "",
  "EShipmentNumber": "EF12025...",
  "IsOrderBase": true,
  "WarehouseCode": "5",
  "OfficeCode": "M",
  "CompanyCode": 1,
  "VendorCode": "320.01...",
  "SubCurrAccID": "0005",
  "Series": "C",
  "SeriesNumber": 8,
  "DisableArrangeShipmentType": true,
  "IsOrderAsnBase": true,
  "OperationDate": "29.01.2026",
  "OperationTime": "23:51:47",
  "ShippingDate": "29.01.2026",
  "ShippingTime": "23:51:47",
  "Lines": [
    { "UsedBarcode": "10001014M6/W8", "OrderAsnLineID": "AB12...-GUID", "Qty1": 2 }
  ]
}
```
> `NebimLine`'da null olan `DispOrderLineID` / `OrderAsnLineID` / `OrderLineID` JSON'a yazılmaz (`JsonIgnoreCondition.WhenWritingNull`). OP9'da `DispOrderLineID`, OP10'da `OrderAsnLineID` dolu olur.

### 4.4. Nebim lookup `RunProc` JSON gövdeleri
```json
// GetDispOrder (OP9)
{ "ProcName": "GetDispOrder", "Parameters": [
  { "Name": "DispOrderNumber", "Value": "1-S-4-7" }, { "Name": "SKU", "Value": "CJ030..." } ] }

// GetASN (OP10)
{ "ProcName": "GetASN", "Parameters": [
  { "Name": "OrderAsnNumber", "Value": "1-IP-7" }, { "Name": "SKU", "Value": "10001014M6/W8" } ] }
```

---

## 5. Ulutrans Statü Güncelleme (SOAP EXT) — `updIntegrationTable`
`UpdateStatusAsync` ile EXT servise gider. Aynı veri iki kez işlenmesin diye işlenen kaydı `1` yapar.
```xml
<soapenv:Envelope ... xmlns:tem="http://tempuri.org/" xmlns:axat="http://axatawms">
  <soapenv:Body>
    <tem:username>***</tem:username><tem:password>***</tem:password>
    <axat:Table>
      <TableName>ENT016_IRS</TableName>
      <UpdateField>S16STAT</UpdateField>
      <UpdateValue>1</UpdateValue>
      <IDField>S16IRSN</IDField>
      <IDValues><IDValue>8</IDValue></IDValues>
    </axat:Table>
  </soapenv:Body>
</soapenv:Envelope>
```
UI'daki **Statü Sıfırlama** paneli aynı metodu `UpdateValue=0` ile çağırarak siparişi yeniden işlenebilir yapar.

---

## 6. Hata Toleransı (kritik davranışlar)
- **Nebim "miktar yetersiz" / "eksiye düşemez"** → `PostModelInternalAsync` `"QUANTITY-HANDLED"` döner, başarı sayılır (STAT=1 yapılır).
- **Nebim "zaten var" / "daha önce eklendi"** → başarı sayılır (duplicate koruması).
- **"tanımlanmamış barkod" / "guid should contain"** → hata (migros), statü güncellenmez.
- Gerçek Nebim hataları `zt_Ulus_Error_Logs` SQL tablosuna `LogNebimErrorToDb` ile yazılır (aynı hata tekrar ederse `OccurrenceCount` artar, duplicate INSERT edilmez).
- HTTP 200 dönse bile JSON body'de `ExceptionMessage` varsa hata kabul edilir.

---

## 7. Tam Döngü (`RunFullCycleAsync`) Sırası
`MainForm` Auto-Timer veya Windows Service (`NebimIntegrationService`, her N dk) bunu çağırır:
1. Master 1–6 (Firm Master → Address → Product Master → Barcode → Property → Tree) — `Hours` penceresi.
2. Inbound Orders (teker teker) — `Days` + `Warehouse`.
3. Outbound Orders (teker teker, opsiyonel FlowThrough) — `Days` + `Warehouse`.
4. OP 9 — `SyncReturnsFromUlustrans` (depo 5→01, company EF, status 0, mov WMS_to_Host).
5. OP 10 — `SyncInboundToNebim` (depo 5, company 1).
6. `SyncStateManager.Save()`.

---

## 8. Çalıştırma Modları (`Program.cs`)
| Argüman | Mod |
|---------|-----|
| (yok) | WinForms UI (`MainForm`) |
| `install`/`uninstall`/`start`/`stop`/`run` veya SCM | TopShelf Windows Service (`NebimIntegrationService`) |
| `-auto` | CLI tek seferlik full cycle |
| `--test-mock-sync` | Gömülü örnek XML ile OP9 testi |
| `--debug-sp` | `GetDispOrder` / `GetASN` SP testi |
| `--test-nebim-connect` | Nebim bağlantı testi |

---

## 9. Hızlı Eşleme Tablosu (özet)

| İş | Yön | Servis | Metod/Endpoint | Taşıyıcı | Kod |
|----|-----|--------|----------------|----------|-----|
| Firma/Ürün master | Nebim→Ulutrans | SOAP `IAxataServicePool` | `addFirmMaster`, `addSKUMaster`, ... | XML (DataTable→batch) | DataService + SoapClient |
| Mal kabul siparişi | Nebim→Ulutrans | SOAP | `addInboundOrder` | XML (sipariş başına) | IntegrationManager |
| Sevk siparişi | Nebim→Ulutrans | SOAP | `addOutboundOrder` (+`addInboundFlowThrough`) | XML (sipariş başına) | IntegrationManager |
| Sevk listesi çekme | Ulutrans→app | SOAP | `getOutBoundDeliveryList` | XML | InboundIntegrationService |
| ATF listesi çekme | Ulutrans→app | SOAP | `getInboundATFList` | XML | InboundIntegrationService |
| ID/satır bulma | app→Nebim | REST `RunProc` | `GetDispOrder` / `GetASN` | JSON | NebimRestClient |
| İrsaliye/fiş yazma | app→Nebim | REST `Post` | `IntegratorService/Post` (Model 54/55/59/60) | JSON | NebimRestClient |
| Statü write-back | app→Ulutrans | SOAP `IAxataServicePoolEXT` | `updIntegrationTable` | XML | SoapClient |
