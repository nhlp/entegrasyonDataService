using System;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Linq;
using System.Collections.Generic;
using NebimToUlustransIntegrator.Models;
using System.Text.Json;

namespace NebimToUlustransIntegrator
{
    public class InboundIntegrationService
    {
        private readonly NebimRestClient _nebimClient;
        private readonly SoapClient _soapClient;
        private readonly DataService _dataService;

        public InboundIntegrationService()
        {
            _nebimClient = new NebimRestClient();
            _soapClient = new SoapClient();
            _dataService = new DataService();
        }

        public async Task<bool> VerifyNebimConnection()
        {
            return await _nebimClient.ConnectAsync();
        }

        public async Task PreviewOutbound(string? companyCode = null, string? warehouseCode = null, string? status = null, string? movementType = null, int days = 0)
        {
            Logger.Log("═══════════════════════════════════════════════════════════════════════════", Logger.LogType.Info);
            Logger.Log("[OP 9 - OUTBOUND NEBIM INTEGRATION] Preview (No sync)...", Logger.LogType.Info);
            Logger.Log("═══════════════════════════════════════════════════════════════════════════", Logger.LogType.Info);

            if (string.IsNullOrEmpty(warehouseCode)) 
            {
                warehouseCode = ConfigManager.Instance.WarehouseCodes;
                if (string.IsNullOrEmpty(warehouseCode) || warehouseCode == "5") warehouseCode = "01"; 
            }

            if (companyCode == null) 
            {
                companyCode = ConfigManager.Instance.CompanyCode;
                if (string.IsNullOrEmpty(companyCode) || companyCode == "01") companyCode = "EF"; 
            }

            string statusTag = string.IsNullOrEmpty(status) ? "" : $"<Status>{status}</Status>";
            string movementTag = string.IsNullOrEmpty(movementType) ? "" : $"<MovementType>{movementType}</MovementType>";

            string xmlPayload = $@"<OutboundDeliveryQuery xmlns="""">
                <CompanyCode>{companyCode}</CompanyCode>
                <WarehouseCode>{warehouseCode}</WarehouseCode>
                {statusTag}
                {movementTag}
            </OutboundDeliveryQuery>";

            Logger.Log($"[PREVIEW] Outbound Request:\n{xmlPayload}", Logger.LogType.XmlPreview);
            try 
            {
                string response = await _soapClient.SendSoapRequestAsync("getOutBoundDeliveryList", xmlPayload);
                Logger.Log($"[PREVIEW] RAW Response:\n{response}", Logger.LogType.Info);
            }
            catch (Exception ex)
            {
                Logger.Log($"Ulustrans Fetch Failed: {ex.Message}", Logger.LogType.Error);
            }
        }

        public async Task SyncReturnsFromUlustrans(string? companyCode = null, string? warehouseCode = null, string? status = null, string? movementType = null, int days = 0)
        {
            Logger.Log("═══════════════════════════════════════════════════════════════════════════", Logger.LogType.Info);
            Logger.Log("[OP 9 - OUTBOUND NEBIM INTEGRATION] Başlatılıyor...", Logger.LogType.Info);
            Logger.Log("═══════════════════════════════════════════════════════════════════════════", Logger.LogType.Info);
            Logger.Log("[OP 9] ID Lookup Metodu: GetDispOrder (GetASN kullanılmaz)", Logger.LogType.Info);

            // 1. Connect to Nebim
            if (!await _nebimClient.ConnectAsync())
            {
                Logger.Log("Aborting Sync: Could not connect to Nebim.", Logger.LogType.Error);
                return;
            }

            // 2. Fetch Data from Ulustrans
            // Use provided values or fallback to Config/Defaults
            if (string.IsNullOrEmpty(warehouseCode)) 
            {
                warehouseCode = ConfigManager.Instance.WarehouseCodes;
                if (string.IsNullOrEmpty(warehouseCode) || warehouseCode == "5") warehouseCode = "01"; 
            }

            if (companyCode == null) // Only override if null, allow empty string
            {
                companyCode = ConfigManager.Instance.CompanyCode;
                if (string.IsNullOrEmpty(companyCode) || companyCode == "01") companyCode = "EF"; 
            }

            string statusTag = string.IsNullOrEmpty(status) ? "" : $"<Status>{status}</Status>";
            string movementTag = string.IsNullOrEmpty(movementType) ? "" : $"<MovementType>{movementType}</MovementType>";

            string xmlPayload = $@"<OutboundDeliveryQuery xmlns="""">
                <CompanyCode>{companyCode}</CompanyCode>
                <WarehouseCode>{warehouseCode}</WarehouseCode>
                {statusTag}
                {movementTag}
            </OutboundDeliveryQuery>";

            string response;
            try 
            {
                response = await _soapClient.SendSoapRequestAsync("getOutBoundDeliveryList", xmlPayload);
            }
            catch (Exception ex)
            {
                Logger.Log($"Ulustrans Fetch Failed: {ex.Message}", Logger.LogType.Error);
                return;
            }

            await ProcessReturnsXml(response);
        }

        public async Task ProcessReturnsXml(string xmlResponse)
        {
            // 3. Parse XML
            XDocument doc;
            try { doc = XDocument.Parse(xmlResponse); }
            catch (Exception ex)
            { 
                Logger.Log($"XML Parse Error: {ex.Message}", Logger.LogType.Error);
                return; 
            }

            var deliveries = doc.Descendants().Where(x => x.Name.LocalName == "OutboundDelivery");
            Logger.Log($"Found {deliveries.Count()} deliveries to process.", Logger.LogType.Info);

            foreach (var delivery in deliveries)
            {
                // Extract Headers
                var ent006 = delivery.Descendants().FirstOrDefault(x => x.Name.LocalName == "ENT006");
                var ent009 = delivery.Descendants().FirstOrDefault(x => x.Name.LocalName == "ENT009");
                var lines = delivery.Descendants().Where(x => x.Name.LocalName == "ENT007");

                if (ent006 == null || !lines.Any()) continue;

                // S06SIRA değerini al (statü güncellemede kullanılacak)
                string s06sira = ent006.Descendants().FirstOrDefault(x => x.Name.LocalName == "S06SIRA")?.Value?.Trim() ?? "";

                string s06firm = ent006.Descendants().FirstOrDefault(x => x.Name.LocalName == "S06FIRM")?.Value ?? "";
                string s09ewaybill = ent009?.Descendants().FirstOrDefault(x => x.Name.LocalName == "S09EWAYBILLNO")?.Value ?? "";
                
                string s09irtrRAW = ent009?.Descendants().FirstOrDefault(x => x.Name.LocalName == "S09IRTR")?.Value;
                string s09irtr = DateTime.Now.ToString("dd.MM.yyyy"); // Fallback
                if (!string.IsNullOrEmpty(s09irtrRAW) && s09irtrRAW.Length == 8)
                {
                    s09irtr = $"{s09irtrRAW.Substring(6, 2)}.{s09irtrRAW.Substring(4, 2)}.{s09irtrRAW.Substring(0, 4)}";
                }

                string s09irzmRAW = ent009?.Descendants().FirstOrDefault(x => x.Name.LocalName == "S09IRZM")?.Value;
                string s09irzm = "00:00:00";
                if (!string.IsNullOrEmpty(s09irzmRAW))
                {
                    if (s09irzmRAW.Length == 6) s09irzm = $"{s09irzmRAW.Substring(0, 2)}:{s09irzmRAW.Substring(2, 2)}:{s09irzmRAW.Substring(4, 2)}";
                    else if (s09irzmRAW.Length == 5) s09irzm = $"0{s09irzmRAW.Substring(0, 1)}:{s09irzmRAW.Substring(1, 2)}:{s09irzmRAW.Substring(3, 2)}";
                    else s09irzm = s09irzmRAW;
                }

                // Group lines by S07TESL (The Order Number for Nebim)
                var groups = lines.GroupBy(x => x.Descendants().FirstOrDefault(l => l.Name.LocalName == "S07TESL")?.Value);

                foreach (var group in groups)
                {
                    string teslNo = group.Key;
                    if (string.IsNullOrEmpty(teslNo)) continue;
                    
                    Logger.Log($"[OP 9] XML'den çekildi: Order={teslNo} (SIRA={s06sira})", Logger.LogType.Info);

                    Logger.Log($"Processing Group: {teslNo}", Logger.LogType.Info);

                    // Determine Model Type by Prefix
                    NebimModelBase model = ModelMapper.CreateModel(teslNo);
                    if (model == null)
                    {
                        Logger.Log($"Unknown Prefix for {teslNo}, skipping.", Logger.LogType.Warning);
                        continue;
                    }

                    // Common Fields
                    model.EShipmentNumber = s09ewaybill;
                    
                    // Specific assignments based on User JSON comments
                    if (model is Model59 m59)
                    {
                         m59.OperationDate = s09irtr;
                         m59.OperationTime = s09irzm;
                         m59.ShippingDate = s09irtr;
                         m59.ShippingTime = s09irzm;
                         
                         if (!string.IsNullOrEmpty(s06firm))
                         {
                             if (s06firm.Contains("-"))
                             {
                                 m59.ToStoreCode = CleanCariCode(s06firm.Split('-')[0]);
                                 m59.ToWarehouseCode = CleanCariCode(s06firm.Split('-')[0]);
                             }
                             else
                             {
                                 m59.ToStoreCode = CleanCariCode(s06firm);
                                 m59.ToWarehouseCode = CleanCariCode(s06firm);
                             }
                         }
                    }
                    else if (model is Model60 m60)
                    {
                        m60.OperationDate = s09irtr;
                        m60.OperationTime = s09irzm;
                        m60.ShippingDate = s09irtr;
                        m60.ShippingTime = s09irzm;

                        // Loglarda gelen "120.01.34.2564-0005" verisini parçalayarak CustomerCode ve SubCurrAccID yapıyoruz.
                        // Ancak user isteğiyle SubCurrAccID SP (GetDispOrder) üzerinden de gelecek.
                        if (!string.IsNullOrEmpty(s06firm) && s06firm.Contains("-"))
                        {
                            var parts = s06firm.Split('-');
                            m60.CustomerCode = CleanCariCode(parts[0]); 
                            if (parts.Length > 1) m60.SubCurrAccID = parts[1].Trim();
                        }
                        else
                        {
                            m60.CustomerCode = CleanCariCode(s06firm);
                        }
                    }
                    else if (model is Model54 m54)
                    {
                         // Model 54 için de aynı parçalama mantığını uyguluyoruz
                         if (!string.IsNullOrEmpty(s06firm) && s06firm.Contains("-"))
                         {
                             var parts = s06firm.Split('-');
                             m54.CustomerCode = CleanCariCode(parts[0]);
                             if (parts.Length > 1) m54.SubCurrAccID = parts[1].Trim();
                         }
                         else
                         {
                             m54.CustomerCode = CleanCariCode(s06firm);
                         }

                         m54.OperationDate = s09irtr; 
                         m54.OperationTime = s09irzm;
                         m54.ShippingDate = s09irtr;
                         m54.ShippingTime = s09irzm;
                    }

                    // Process Lines
                    string firstDispOrderLineId = null; // To get Address from first line result if needed
                    // Queue yerine List kullanıyoruz: quantity-aware best-match için (ters sıra senaryosu)
                    var dispOrderPool = new Dictionary<string, List<DispOrderResult>>();

                    foreach (var lineXml in group)
                    {
                        string sku = lineXml.Descendants().FirstOrDefault(x => x.Name.LocalName == "S07SKOD")?.Value ?? "";

                        // Bu SKU için havuz yoksa oluştur
                        if (!dispOrderPool.ContainsKey(sku))
                        {
                            var allLines = await GetDispOrderOnly(teslNo, sku);
                            dispOrderPool[sku] = new List<DispOrderResult>(allLines);
                        }

                        string qtyStr = lineXml.Descendants().FirstOrDefault(x => x.Name.LocalName == "S07TOPM")?.Value ?? "1";
                        // Ulutrans miktar alanı "20.000" gibi ondalık formatlı gelir; int.TryParse başarısız olup 1 yazıyordu.
                        int qty = 1;
                        if (decimal.TryParse(qtyStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal qtyDecimal))
                            qty = (int)Math.Round(qtyDecimal);
                        else if (!int.TryParse(qtyStr, out qty)) qty = 1;

                        if (qty == 0)
                        {
                            Logger.Log($"[OP 9] Miktar (Qty1) 0 olduğu için bu satır atlanıyor: SKU={sku}, TeslNo={teslNo}", Logger.LogType.Warning);
                            continue;
                        }

                        // Havuzdan en iyi eşleşeni bul:
                        // 1. Önce XML miktarıyla tam eşleşen Nebim satırını ara
                        // 2. Bulamazsa miktarı yeterli olan (>= xml qty) en küçük satırı al
                        // 3. O da yoksa havuzdaki herhangi birini al
                        // Bu strateji ters sıra (Ulustrans 20, 10 gönderirken Nebim 10, 20 sırasında) sorununu çözer.
                        DispOrderResult dispInfo = null;
                        var pool = dispOrderPool[sku];
                        if (pool.Count > 0)
                        {
                            // 1. Tam miktar eşleşmesi (Nebim Qty1 > 0 ise)
                            DispOrderResult bestMatch = pool.FirstOrDefault(r => r.Qty1 > 0 && r.Qty1 == qty);
                            
                            // 2. Miktarı yeterli olan en küçük satır
                            if (bestMatch == null)
                                bestMatch = pool.Where(r => r.Qty1 > 0 && r.Qty1 >= qty)
                                               .OrderBy(r => r.Qty1)
                                               .FirstOrDefault();

                            // 3. Nebim Qty1 döndürmüyorsa veya hiç eşleşme yoksa → ilk satır
                            if (bestMatch == null)
                                bestMatch = pool.First();

                            dispInfo = bestMatch;
                            pool.Remove(bestMatch); // Kullanılan satırı havuzdan çıkar
                            Logger.Log($"[OP 9] Quantity-match: SKU={sku}, XMLQty={qty}, NebimQty={dispInfo.Qty1}, LineID={dispInfo.DispOrderLineID}", Logger.LogType.Info);
                        }
                        
                        string? lineId = null;

                        if (dispInfo != null)
                        {
                             lineId = dispInfo.DispOrderLineID;
                             
                             // Extract Address Info from first valid line response
                             if (firstDispOrderLineId == null)
                             {
                                 firstDispOrderLineId = dispInfo.DispOrderLineID;
                                 
                                 if (model is Model59 m59_a) 
                                 {
                                     m59_a.ShippingPostalAddressID = dispInfo.PostalAddressID;
                                     // GetDispOrder'dan dönen gerçek depo kodunu ToWarehouseCode yapiyoruz.
                                     // Ancak ToStoreCode (Cari Hesap Kodu) S06FIRM'de kalan orjinal degeri (s06firm) kalmaya devam ediyor!
                                     if (!string.IsNullOrEmpty(dispInfo.ToWarehouseCode))
                                     {
                                         m59_a.ToWarehouseCode = dispInfo.ToWarehouseCode;
                                     }
                                 }
                                  else if (model is Model60 m60_a) 
                                  {
                                      m60_a.ShippingPostalAddressID = dispInfo.PostalAddressID;
                                      m60_a.BillingPostalAddressID = dispInfo.PostalAddressID;
                                      // User isteği: SubCurrAccID SP'den gelecek
                                      if (!string.IsNullOrEmpty(dispInfo.SubCurrAccID))
                                      {
                                          m60_a.SubCurrAccID = dispInfo.SubCurrAccID;
                                      }
                                  }
                                 else if (model is Model54 m54_a)
                                 {
                                     m54_a.ShippingPostalAddressID = dispInfo.PostalAddressID;
                                     m54_a.BillingPostalAddressID = dispInfo.PostalAddressID;
                                 }
                             }
                        }
                        else
                        {
                            Logger.Log($"GetDispOrder BULUNAMADI: SKU={sku} (migros)", Logger.LogType.Warning);
                            // Bu satırı modele eklemiyoruz, böylece Nebim'e gitmeyecek
                            continue;
                        }

                        // Always process the line, referenced or not
                        var nebimLine = new NebimLine
                        {
                            UsedBarcode = sku,
                            DispOrderLineID = lineId, // Null if not found
                            Qty1 = qty
                        };

                        // Add line to model
                        if (model is Model59 m59_l) m59_l.Lines.Add(nebimLine);
                        else if (model is Model60 m60_l) m60_l.Lines.Add(nebimLine);
                        else if (model is Model54 m54_l) m54_l.Lines.Add(nebimLine);
                    }

                    // Post Model to Nebim
                    // Only if lines exist
                    int lineCount = 0;
                    if (model is Model59 m_59) lineCount = m_59.Lines.Count;
                    if (model is Model60 m_60) lineCount = m_60.Lines.Count;
                    if (model is Model54 m_54) lineCount = m_54.Lines.Count;

                    if (lineCount > 0)
                    {
                        try
                        {
                            string jsonPayload = JsonSerializer.Serialize((object)model);
                            Logger.Log($"[DEBUG] Payload for {teslNo}: {jsonPayload}", Logger.LogType.Info);
                        }
                        catch (Exception jex)
                        {
                            Logger.Log($"[DEBUG] Could not serialize payload for {teslNo}: {jex.Message}", Logger.LogType.Warning);
                        }

                        string result = await _nebimClient.PostModelAsync(model.ModelType, model);
                        if (!string.IsNullOrEmpty(result))
                        {
                            // Nebim hatası kontrolü: HTTP 200 dönse bile JSON body'de hata olabilir
                            bool isNebimError = false;
                            try
                            {
                                using (JsonDocument resultDoc = JsonDocument.Parse(result))
                                {
                                    JsonElement root = resultDoc.RootElement;
                                    // ExceptionMessage veya hatalı StatusCode kontrolü
                                    if (root.TryGetProperty("ExceptionMessage", out JsonElement exMsgEl) && 
                                        !string.IsNullOrEmpty(exMsgEl.GetString()))
                                    {
                                        string exMsg = exMsgEl.GetString();
                                        int statusCode = 0;
                                        if (root.TryGetProperty("StatusCode", out JsonElement scEl))
                                            statusCode = scEl.GetInt32();
                                        
                                        string exMsgLower = exMsg?.ToLowerInvariant() ?? "";
                                        if (exMsgLower.Contains("zaten var") || exMsgLower.Contains("daha önce eklendi"))
                                        {
                                            Logger.Log($"[OP 9] ⚠️ Zaten eklenmiş hatası yakalandı ({teslNo}): {exMsg}. Başarılı sayılarak STAT=1 güncellenecek.", Logger.LogType.Warning);
                                            // isNebimError ignores this
                                        }
                                        else if (exMsgLower.Contains("tanımlanmamış barkod") || exMsgLower.Contains("guid should contain"))
                                        {
                                            Logger.Log($"{exMsg} (migros)", Logger.LogType.Warning);
                                            isNebimError = true;
                                        }
                                        else
                                        {
                                            // SQL Log (Detailed)
                                            _dataService.LogNebimErrorToDb("OP 9", teslNo, exMsg);
                                            
                                            // UI/File Log (Simplified)
                                            Logger.Log($"[OP 9] ❌ Nebim HATA ({teslNo})", Logger.LogType.Error);
                                            isNebimError = true;
                                        }
                                    }
                                }
                            }
                            catch
                            {
                                // JSON parse edilemiyorsa (düz text, örn. "Tanımlanmamış Barkod!"), hata olarak DB'ye yaz
                                if (result.ToLowerInvariant().Contains("tanımlanmamış barkod") || result.ToLowerInvariant().Contains("guid should contain"))
                                {
                                    Logger.Log($"{result} (migros)", Logger.LogType.Warning);
                                }
                                else
                                {
                                    Logger.Log($"[OP 9] ❌ Nebim HATA (JSON değil, düz text) ({teslNo}): {result}", Logger.LogType.Error);
                                    _dataService.LogNebimErrorToDb("OP 9", teslNo, result);
                                }
                                isNebimError = true;
                            }

                            if (!isNebimError)
                            {
                                Logger.Log($"Posted Model {model.ModelType} for {teslNo}. Result: {result}", Logger.LogType.Success);
                                
                                // Ulutrans Status Update (Success -> 1)
                                // S06SIRA kullanılıyor (S06TESL API tarafından desteklenmiyor olabilir)
                                if (!string.IsNullOrEmpty(s06sira))
                                {
                                    try 
                                    {
                                         await _soapClient.UpdateStatusAsync("ENT006", "S06SIRA", new List<string> { s06sira }, "S06STAT", "1");
                                         Logger.Log($"[OP 9] ✅ Güncellendi: Ulutrans tarafında {teslNo} (SIRA={s06sira}) STAT=1 yapıldı.", Logger.LogType.Success);
                                    } 
                                    catch (Exception ex) 
                                    {
                                         Logger.Log($"[OP 9] Durum güncellenemedi ({teslNo}, SIRA={s06sira}): {ex.Message}", Logger.LogType.Warning);
                                    }
                                }
                                else
                                {
                                    Logger.Log($"[OP 9] ⚠️ S06SIRA bulunamadı, statü güncellenemiyor: {teslNo}", Logger.LogType.Warning);
                                }
                            }
                            else
                            {
                                // Logger.Log($"[OP 9] ⚠️ Nebim hatası nedeniyle statü GÜNCELLENMEDİ: {teslNo}", Logger.LogType.Warning);
                            }
                        }
                    }
                    else
                    {
                        Logger.Log($"No lines generated for {teslNo}, skipping post.", Logger.LogType.Warning);
                    }
                }
            }
        }


        // ═══════════════════════════════════════════════════════════════════════════════
        // OUTBOUND (Op 9): Sadece GetDispOrder kullan - GetASN KULLANMA
        // ═══════════════════════════════════════════════════════════════════════════════
        private async Task<List<DispOrderResult>> GetDispOrderOnly(string orderNumber, string sku)
        {
            Logger.Log($"[OP 9 - OUTBOUND] GetDispOrder çağrılıyor: Order={orderNumber}, SKU={sku}", Logger.LogType.Info);
            
            var results = await TryGetDispOrder(orderNumber, sku);
            if (results.Any())
            {
                Logger.Log($"[OP 9 - OUTBOUND] ✅ GetDispOrder BAŞARILI: {results.Count} satır bulundu.", Logger.LogType.Success);
                return results;
            }

            Logger.Log($"[OP 9 - OUTBOUND] ⚠️ GetDispOrder BULUNAMADI: Order={orderNumber}, SKU={sku}", Logger.LogType.Warning);
            return results;
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // INBOUND (Op 10): Sadece GetASN kullan - GetDispOrder KULLANMA
        // ═══════════════════════════════════════════════════════════════════════════════
        private async Task<List<DispOrderResult>> GetAsnOnly(string orderNumber, string sku)
        {
            Logger.Log($"[OP 10 - INBOUND] GetASN çağrılıyor: Order={orderNumber}, SKU={sku}", Logger.LogType.Info);
            
            var results = await TryGetASN(orderNumber, sku);
            var mappedResults = new List<DispOrderResult>();
            
            if (results.Any())
            {
                Logger.Log($"[OP 10 - INBOUND] ✅ GetASN BAŞARILI: {results.Count} satır bulundu.", Logger.LogType.Success);
                foreach (var r in results)
                {
                    mappedResults.Add(new DispOrderResult 
                    { 
                        DispOrderLineID = "", // ASN'de DispOrderLineID yok
                        OrderAsnLineID = r.OrderAsnLineID,
                        PostalAddressID = r.PostalAddressID 
                    });
                }
            }
            else
            {
                Logger.Log($"[OP 10 - INBOUND] ⚠️ GetASN BULUNAMADI: Order={orderNumber}, SKU={sku}", Logger.LogType.Warning);
            }

            return mappedResults;
        }

        private async Task<string?> GetOrderLineId(string orderNumber, string sku)
        {
            var parameters = new[]
            {
                new { Name = "OrderNumber", Value = orderNumber },
                new { Name = "SKU", Value = sku }
            };

            // Nebim'deki standart sipariş prosedürünü çağırıyoruz
            string jsonResponse = await _nebimClient.RunProcAsync("GetOrder", parameters); 
            
            if (string.IsNullOrEmpty(jsonResponse)) return null;

            try
            {
                using (JsonDocument doc = JsonDocument.Parse(jsonResponse))
                {
                    JsonElement root = doc.RootElement;
                    if (root.ValueKind == JsonValueKind.Array)
                    {
                         foreach (JsonElement row in root.EnumerateArray())
                         {
                             // Sipariş Satır ID'sini çekiyoruz
                             return GetJsonString(row, "OrderLineID");
                         }
                    }
                }
            }
            catch { }
            return null;
        }

        private async Task<List<DispOrderResult>> TryGetDispOrder(string dispOrderNumber, string sku)
        {
            var results = new List<DispOrderResult>();
            var parameters = new[]
            {
                new { Name = "DispOrderNumber", Value = dispOrderNumber },
                new { Name = "SKU", Value = sku }
            };

            string jsonResponse = await _nebimClient.RunProcAsync("GetDispOrder", parameters);
            Logger.Log($"[DEBUG] GetDispOrder Raw Response ({dispOrderNumber}, {sku}): '{jsonResponse}'", Logger.LogType.XmlPreview);
            
            if (string.IsNullOrEmpty(jsonResponse)) return results;

            try
            {
                using (JsonDocument doc = JsonDocument.Parse(jsonResponse))
                {
                    JsonElement root = doc.RootElement;
                    
                    if (root.ValueKind == JsonValueKind.Object)
                    {
                        string exMsg = GetJsonString(root, "ExceptionMessage");
                        if (!string.IsNullOrEmpty(exMsg))
                        {
                            string statusCode = GetJsonString(root, "StatusCode") ?? "?";
                            Logger.Log($"[ERROR] GetDispOrder API HATASI ({dispOrderNumber}, {sku}): {exMsg} (StatusCode={statusCode})", Logger.LogType.Error);
                            return results;
                        }
                        
                        string lineId = GetJsonString(root, "DispOrderLineID");
                        if (!string.IsNullOrEmpty(lineId))
                        {
                            int lineQty = 0;
                            string qtyRaw = GetJsonString(root, "Qty1") ?? GetJsonString(root, "Quantity") ?? GetJsonString(root, "LineQuantity");
                            if (!string.IsNullOrEmpty(qtyRaw) && decimal.TryParse(qtyRaw, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal qd))
                                lineQty = (int)Math.Round(qd);
                            results.Add(new DispOrderResult {
                                DispOrderLineID = lineId,
                                ToWarehouseCode = GetJsonString(root, "ToWarehouseCode"),
                                PostalAddressID = GetJsonString(root, "ShippingPostalAddressID") ?? GetJsonString(root, "BillingPostalAddressID"),
                                SubCurrAccID = GetJsonString(root, "SubCurrAccID"),
                                Qty1 = lineQty
                            });
                        }
                    }
                    else if (root.ValueKind == JsonValueKind.Array)
                    {
                         foreach (JsonElement row in root.EnumerateArray())
                         {
                             string lineId = GetJsonString(row, "DispOrderLineID");
                             if (!string.IsNullOrEmpty(lineId))
                             {
                                 int lineQty = 0;
                                 string qtyRaw = GetJsonString(row, "Qty1") ?? GetJsonString(row, "Quantity") ?? GetJsonString(row, "LineQuantity");
                                 if (!string.IsNullOrEmpty(qtyRaw) && decimal.TryParse(qtyRaw, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal qd))
                                     lineQty = (int)Math.Round(qd);
                                 results.Add(new DispOrderResult 
                                 { 
                                     DispOrderLineID = lineId, 
                                     ToWarehouseCode = GetJsonString(row, "ToWarehouseCode"),
                                     PostalAddressID = GetJsonString(row, "ShippingPostalAddressID") ?? GetJsonString(row, "BillingPostalAddressID"),
                                     SubCurrAccID = GetJsonString(row, "SubCurrAccID"),
                                     Qty1 = lineQty
                                 });
                             }
                         }
                    }
                }
            }
            catch (Exception ex)
            {
                 Logger.Log($"Error parsing GetDispOrder response: {ex.Message} \nJSON: {jsonResponse}", Logger.LogType.Error);
            }

            return results;
        }

        private async Task<List<ASNResult>> TryGetASN(string orderAsnNumber, string sku)
        {
            var results = new List<ASNResult>();
            var parameters = new[]
            {
                new { Name = "OrderAsnNumber", Value = orderAsnNumber },
                new { Name = "SKU", Value = sku }
            };

            string jsonResponse = await _nebimClient.RunProcAsync("GetASN", parameters);
            Logger.Log($"[DEBUG] GetASN Raw Response ({orderAsnNumber}, {sku}): '{jsonResponse}'", Logger.LogType.XmlPreview);
            
            if (string.IsNullOrEmpty(jsonResponse)) return results;

            try
            {
                using (JsonDocument doc = JsonDocument.Parse(jsonResponse))
                {
                    JsonElement root = doc.RootElement;
                    if (root.ValueKind == JsonValueKind.Array)
                    {
                         foreach (JsonElement row in root.EnumerateArray())
                         {
                             string lineId = GetJsonString(row, "OrderAsnLineID");
                             // ASN genelde adres bilgisi içermez, ancak kontrol edelim
                             string addrId = GetJsonString(row, "ShippingPostalAddressID") ?? GetJsonString(row, "BillingPostalAddressID");
                             
                             if (!string.IsNullOrEmpty(lineId))
                             {
                                 results.Add(new ASNResult { OrderAsnLineID = lineId, PostalAddressID = addrId });
                             }
                         }
                    }
                    else if (root.ValueKind == JsonValueKind.Object)
                    {
                         string lineId = GetJsonString(root, "OrderAsnLineID");
                         string addrId = GetJsonString(root, "ShippingPostalAddressID") ?? GetJsonString(root, "BillingPostalAddressID");
                         if (!string.IsNullOrEmpty(lineId))
                         {
                             results.Add(new ASNResult { OrderAsnLineID = lineId, PostalAddressID = addrId });
                         }
                    }
                }
            }
            catch (Exception ex)
            {
                 Logger.Log($"Error parsing GetASN response: {ex.Message} \nJSON: {jsonResponse}", Logger.LogType.Error);
            }

            return results;
        }

        private string GetJsonString(JsonElement element, string propName)
        {
            if (element.ValueKind == JsonValueKind.Object)
            {
                // Simple case insensitive search
                foreach (var prop in element.EnumerateObject())
                {
                    if (prop.Name.Equals(propName, StringComparison.OrdinalIgnoreCase))
                        return prop.Value.ToString();
                }
            }
            return null;
        }

        /// <summary>
        /// 120 ile başlayan cari kodlarda _ sonrasını keser.
        /// Örn: "120.01.34.2191_20" → "120.01.34.2191"
        /// </summary>
        private static string CleanCariCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return code;
            if (code.StartsWith("120") && code.Contains("_"))
                return code.Split('_')[0];
            return code;
        }

        public async Task PreviewInbound(string? companyCode = null, string? warehouseCode = null, string? status = null, string? movementType = null, int days = 0)
        {
            Logger.Log("═══════════════════════════════════════════════════════════════════════════", Logger.LogType.Info);
            Logger.Log("[OP 10 - INBOUND NEBIM INTEGRATION] Preview (No sync)...", Logger.LogType.Info);
            Logger.Log("═══════════════════════════════════════════════════════════════════════════", Logger.LogType.Info);

            if (string.IsNullOrEmpty(warehouseCode)) 
            {
                warehouseCode = ConfigManager.Instance.WarehouseCodes;
                if (string.IsNullOrEmpty(warehouseCode)) warehouseCode = "5"; 
            }

            if (companyCode == null) 
            {
                companyCode = ConfigManager.Instance.CompanyCode;
                if (string.IsNullOrEmpty(companyCode)) companyCode = "1"; 
            }

            string statusTag = string.IsNullOrEmpty(status) ? "" : $"<Status>{status}</Status>";
            string movementTag = string.IsNullOrEmpty(movementType) ? "" : $"<MovementType>{movementType}</MovementType>";

            string xmlPayload = $@"<InboundDeliveryQuery xmlns="""">
            <CompanyCode>{companyCode}</CompanyCode>
            <WarehouseCode>{warehouseCode}</WarehouseCode>
            {statusTag}
            {movementTag}
        </InboundDeliveryQuery>";

            Logger.Log($"[PREVIEW] Inbound Request:\n{xmlPayload}", Logger.LogType.XmlPreview);
            try 
            {
                string response = await _soapClient.SendSoapRequestAsync("getInboundATFList", xmlPayload);
                Logger.Log($"[PREVIEW] RAW Response:\n{response}", Logger.LogType.Info);
            }
            catch (Exception ex)
            {
                Logger.Log($"Ulustrans Inbound Fetch Failed: {ex.Message}", Logger.LogType.Error);
            }
        }

        public async Task SyncInboundToNebim(string? companyCode = null, string? warehouseCode = null, string? status = null, string? movementType = null, int days = 0)
        {
            Logger.Log("═══════════════════════════════════════════════════════════════════════════", Logger.LogType.Info);
            Logger.Log("[OP 10 - INBOUND NEBIM INTEGRATION] Başlatılıyor...", Logger.LogType.Info);
            Logger.Log("═══════════════════════════════════════════════════════════════════════════", Logger.LogType.Info);
            Logger.Log("[OP 10] ID Lookup Metodu: GetASN (GetDispOrder kullanılmaz)", Logger.LogType.Info);

            // 1. Connect to Nebim
            if (!await _nebimClient.ConnectAsync())
            {
                Logger.Log("Aborting Sync: Could not connect to Nebim.", Logger.LogType.Error);
                return;
            }

            // 2. Fetch Data from Ulustrans
            if (string.IsNullOrEmpty(warehouseCode)) 
            {
                warehouseCode = ConfigManager.Instance.WarehouseCodes;
                if (string.IsNullOrEmpty(warehouseCode)) warehouseCode = "5"; // DB record says 5
            }

            if (companyCode == null) 
            {
                companyCode = ConfigManager.Instance.CompanyCode;
                if (string.IsNullOrEmpty(companyCode)) companyCode = "1"; // DB record says 1
            }

            string statusTag = string.IsNullOrEmpty(status) ? "" : $"<Status>{status}</Status>";
            string movementTag = string.IsNullOrEmpty(movementType) ? "" : $"<MovementType>{movementType}</MovementType>";

            string xmlPayload = $@"<InboundDeliveryQuery xmlns="""">
            <CompanyCode>{companyCode}</CompanyCode>
            <WarehouseCode>{warehouseCode}</WarehouseCode>
            {statusTag}
            {movementTag}
        </InboundDeliveryQuery>";

            string response;
            try 
            {
                response = await _soapClient.SendSoapRequestAsync("getInboundATFList", xmlPayload);
            }
            catch (Exception ex)
            {
                Logger.Log($"Ulustrans Inbound Fetch Failed: {ex.Message}", Logger.LogType.Error);
                return;
            }

            // 3. Parse XML
            XDocument doc;
            try { doc = XDocument.Parse(response); }
            catch (Exception ex) { Logger.Log($"XML Parse Error: {ex.Message}", Logger.LogType.Error); return; }

            var items = doc.Descendants().Where(x => x.Name.LocalName == "ENT016_IRS");
            if (!items.Any()) 
            {
                Logger.Log("No ENT016_IRS records found.", Logger.LogType.Warning);
                return;
            }
            
            Logger.Log($"Found {items.Count()} inbound items.", Logger.LogType.Info);

            var groups = items.GroupBy(x => new 
            { 
                Irsm = x.Descendants().FirstOrDefault(l => l.Name.LocalName == "S16IRSN")?.Value,
                Firm = x.Descendants().FirstOrDefault(l => l.Name.LocalName == "S16FIRM")?.Value
            });

            foreach (var group in groups)
            {
                string irsNo = group.Key.Irsm;
                string firm = group.Key.Firm;

                if (string.IsNullOrEmpty(irsNo)) continue;
                
                // İlk satırdan S16SIRA al
                string s16sira = group.FirstOrDefault()?.Descendants()?.FirstOrDefault(l => l.Name.LocalName == "S16SIRA")?.Value?.Trim() ?? "";

                Logger.Log($"Processing Inbound Group: IRSN={irsNo}, Firm={firm} (SIRA={s16sira})", Logger.LogType.Info);

                // --- MODEL OLUŞTURMA ---
                var model = new Model55();
                
                // 1. Cari Kodu ve SubCurrAccID Temizliği (Trim ve Split)
                if (!string.IsNullOrEmpty(firm))
                {
                    if (firm.Contains("-"))
                    {
                        var parts = firm.Split('-');
                        model.VendorCode = CleanCariCode(parts[0].Trim());
                        if (parts.Length > 1) model.SubCurrAccID = parts[1].Trim();
                    }
                    else
                    {
                        model.VendorCode = CleanCariCode(firm.Trim());
                    }
                }
                else model.VendorCode = "";

                // 2. Sabit Değerler (Doğru JSON Örneğine Birebir Uyumlu)
                model.IsOrderBase = true;
                model.IsOrderAsnBase = true; 
                model.DisableArrangeShipmentType = true;
                model.DeliveryCompanyCode = "";  
                model.ShipmentMethodCode = "1";  
                model.OfficeCode = "M";
                model.WarehouseCode = "5"; // Veritabanı kaydı 5 diyor
                model.CompanyCode = 1;     // Veritabanı kaydı 1 diyor
                model.ImportFileNumber = ""; // Doğru JSON örneğinde boş
                model.Series = "C";

                // Seri No
                if (int.TryParse(irsNo, out int irsInt)) model.SeriesNumber = irsInt;
                else model.SeriesNumber = 1; // Sayı değilse varsayılan 1

                // Tarih Formatlama (YYYYMMDD -> dd.MM.yyyy)
                var firstItem = group.First();
                string dateStr = firstItem.Descendants().FirstOrDefault(x => x.Name.LocalName == "S16IRST")?.Value;
                string fmtDate = dateStr;
                if (!string.IsNullOrEmpty(dateStr) && dateStr.Length == 8)
                {
                     fmtDate = $"{dateStr.Substring(6, 2)}.{dateStr.Substring(4, 2)}.{dateStr.Substring(0, 4)}";
                }
                model.OperationDate = fmtDate;
                model.ShippingDate = fmtDate;

                // Saat Formatlama
                string timeStr = firstItem.Descendants().FirstOrDefault(x => x.Name.LocalName == "S16IZMN")?.Value;
                string fmtTime = "00:00:00";
                if (!string.IsNullOrEmpty(timeStr))
                {
                     if (timeStr.Length == 6) fmtTime = $"{timeStr.Substring(0,2)}:{timeStr.Substring(2,2)}:{timeStr.Substring(4,2)}";
                     else if (timeStr.Length == 5) fmtTime = $"0{timeStr.Substring(0,1)}:{timeStr.Substring(1,2)}:{timeStr.Substring(3,2)}";
                }
                model.OperationTime = fmtTime;
                model.ShippingTime = fmtTime;

                // --- SATIRLARI İŞLEME ---
                var asnPool = new Dictionary<string, Queue<DispOrderResult>>();

                foreach (var lineXml in group)
                {
                    string sku = lineXml.Descendants().FirstOrDefault(x => x.Name.LocalName == "S16SKU")?.Value ?? "";
                    string sipn = lineXml.Descendants().FirstOrDefault(x => x.Name.LocalName == "S16SIPN")?.Value ?? "";

                    // Bu SKU ve Sipariş No için havuz yoksa oluştur
                    string poolKey = $"{sipn}_{sku}";
                    if (!asnPool.ContainsKey(poolKey))
                    {
                        var allLines = await GetAsnOnly(sipn, sku);
                        asnPool[poolKey] = new Queue<DispOrderResult>(allLines);
                    }

                    string qtyStr = lineXml.Descendants().FirstOrDefault(x => x.Name.LocalName == "S16MIKT")?.Value ?? "1";
                    // string sipn already extracted above

                    // Ulutrans miktar alanı "20.000" gibi ondalık formatlı gelir; int.TryParse başarısız olup 1 yazıyordu.
                    int qty = 1;
                    if (decimal.TryParse(qtyStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal qtyDecimal))
                        qty = (int)Math.Round(qtyDecimal);
                    else if (!int.TryParse(qtyStr, out qty)) qty = 1;

                    string? foundId = null;

                    if (asnPool[poolKey].Count > 0)
                    {
                        var asnInfo = asnPool[poolKey].Dequeue();
                        // GUID'yi büyük harf yapıyoruz (Doğru JSON örneğine birebir uyumlu)
                        foundId = asnInfo.OrderAsnLineID?.ToUpperInvariant();
                    }

                    if (string.IsNullOrEmpty(foundId))
                    {
                        Logger.Log($"[ATLANDI] ID Bulunamadı (ASN değil veya tüm satırlar tüketildi). Ref: {sipn}, SKU: {sku}", Logger.LogType.Warning);
                        continue; 
                    }

                    var line = new NebimLine
                    {
                        UsedBarcode = sku,
                        Qty1 = qty,
                        OrderAsnLineID = foundId, // GUID UpperCase
                        DispOrderLineID = null,
                        OrderLineID = null 
                    };
                    model.Lines.Add(line);
                }

                // --- GÖNDERİM ---
                // Sadece satırı olan modelleri gönder
                if (model.Lines.Count > 0)
                {
                    string jsonRequest = "";
                    try { jsonRequest = JsonSerializer.Serialize(model); } catch { }

                    string result = await _nebimClient.PostModelAsync(model.ModelType, model);
                    if (!string.IsNullOrEmpty(result))
                    {
                        bool isNebimError = false;
                        string exMsg = "";
                        try
                        {
                            using (JsonDocument resultDoc = JsonDocument.Parse(result))
                            {
                                JsonElement root = resultDoc.RootElement;
                                if (root.TryGetProperty("ExceptionMessage", out JsonElement exMsgEl) && 
                                    !string.IsNullOrEmpty(exMsgEl.GetString()))
                                {
                                    exMsg = exMsgEl.GetString() ?? "";
                                    string exMsgLower = exMsg.ToLowerInvariant();
                                    
                                    if (exMsgLower.Contains("zaten var") || exMsgLower.Contains("daha önce eklendi"))
                                    {
                                        Logger.Log($"[OP 10] ⚠️ Zaten eklenmiş ({irsNo}): {exMsg}", Logger.LogType.Warning);
                                    }
                                    else if (exMsgLower.Contains("tanımlanmamış barkod") || exMsgLower.Contains("guid should contain"))
                                    {
                                        Logger.Log($"{exMsg} (migros)", Logger.LogType.Warning);
                                        isNebimError = true;
                                    }
                                    else
                                    {
                                        _dataService.LogNebimErrorToDb("OP 10", irsNo, exMsg);
                                        Logger.Log($"[OP 10] ❌ Nebim HATA ({irsNo}): {exMsg}", Logger.LogType.Error);
                                        Logger.Log($"[OP 10] 📥 HATALI REQUEST ({irsNo}): {jsonRequest}", Logger.LogType.Info);
                                        isNebimError = true;
                                    }
                                }
                            }
                        }
                        catch
                        {
                            // JSON parse edilemiyorsa (düz text, örn. "Tanımlanmamış Barkod!"), hata olarak DB'ye yaz
                            if (result.ToLowerInvariant().Contains("tanımlanmamış barkod") || result.ToLowerInvariant().Contains("guid should contain"))
                            {
                                Logger.Log($"{result} (migros)", Logger.LogType.Warning);
                            }
                            else
                            {
                                Logger.Log($"[OP 10] ❌ Nebim HATA (JSON değil, düz text) ({irsNo}): {result}", Logger.LogType.Error);
                                Logger.Log($"[OP 10] 📥 HATALI REQUEST ({irsNo}): {jsonRequest}", Logger.LogType.Info);
                                _dataService.LogNebimErrorToDb("OP 10", irsNo, result);
                            }
                            isNebimError = true;
                        }

                        if (!isNebimError)
                        {
                            Logger.Log($"[OP 10] ✅ Başarılı: IRSN {irsNo}", Logger.LogType.Success);

                            // Ulutrans Status Update (Success -> 1)
                            try 
                            {
                                 await _soapClient.UpdateStatusAsync("ENT016_IRS", "S16IRSN", new List<string> { irsNo }, "S16STAT", "1");
                                 Logger.Log($"[OP 10] Güncellendi: Ulutrans tarafında {irsNo} işlemi STAT=1 yapıldı.", Logger.LogType.Success);
                            } 
                            catch (Exception ex) 
                            {
                                 Logger.Log($"[OP 10] Durum güncellenemedi ({irsNo}): {ex.Message}", Logger.LogType.Warning);
                            }
                        }
                    }
                }
                else
                {
                    Logger.Log($"No valid lines found for IRSN {irsNo} (All lines missing ASN ID), skipping post.", Logger.LogType.Warning);
                }
            }
        }
    }

    public class DispOrderResult
    {
        public string DispOrderLineID { get; set; }
        public string OrderAsnLineID { get; set; } // For ASN-based results
        public string PostalAddressID { get; set; }
        public string ToWarehouseCode { get; set; }
        public string SubCurrAccID { get; set; }
        public int Qty1 { get; set; } // Nebim satır miktarı (quantity-aware matching için)
    }

    public class ASNResult
    {
        public string OrderAsnLineID { get; set; }
        public string PostalAddressID { get; set; }
    }
}
