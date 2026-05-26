using System;
using System.Data;
using System.Threading.Tasks;
using NebimToUlustransIntegrator.Properties;
using System.Xml.Linq;
using System.Linq;
using System.Collections.Generic;

namespace NebimToUlustransIntegrator
{
    public class IntegrationManager
    {
        private readonly DataService _dataService;
        private readonly SoapClient _soapClient;

        public IntegrationManager()
        {
            _dataService = new DataService();
            _soapClient = new SoapClient();

            // Ensure the logging table exists in the database
            _dataService.EnsureLogTableExists();
        }

        public async Task RunFullCycleAsync(int lastNHours, int lastNDays, string warehouseCodes)
        {
            Logger.Log("[AUTO] Starting Full Integration Cycle...", Logger.LogType.Info);

            int timeWindow = lastNHours;
            int dayWindow = lastNDays;
            string warehouses = warehouseCodes;

            Logger.Log($"[AUTO] Configuration -> TimeWindow: {timeWindow} (Hours), DayWindow: {dayWindow} (Days), Warehouses: {warehouses}", Logger.LogType.Info);

            // 1. Tables (No Warehouse filter)
            await RunTableStep("Firm Master", "ENT002", "addFirmMaster", () => _dataService.GetFirmMasterTable(timeWindow), isAuto: true);
            await RunTableStep("Firm Address", "ENT002_ADR", "addFirmAddress", () => _dataService.GetFirmAddressTable(timeWindow), isAuto: true);
            await RunTableStep("Product Master", "ENT004", "addSKUMaster", () => _dataService.GetProductTable(timeWindow), isAuto: true);
            await RunTableStep("Product Barcode", "ENT003", "addSKUBarcode", () => _dataService.GetBarcodeTable(timeWindow), isAuto: true);
            await RunTableStep("Product Property", "ENT004_PROP", "addSKUProp", () => _dataService.GetProductPropTable(timeWindow), isAuto: true);
            await RunTableStep("Product Tree", "ENT022", "addSKUProductTree", () => _dataService.GetProductTreeTable(timeWindow), isAuto: true);
            
            // 2. Orders (With Warehouse filter)
            // Note: We use the single timeWindow setting. 
            // Ideally should be Hours, but if SP expects Days, 1 Hour Setting = 1 Day Parameter = OK.
            
            // Inbound Orders - Each order sent as a separate SOAP request (to avoid 10000 limit)
            await RunInboundOrdersIndividuallyAsync(dayWindow, warehouses, isAuto: true);
                
            // Outbound Orders - Each order sent as a separate SOAP request
            await RunOutboundOrdersIndividuallyAsync(dayWindow, warehouses, isAuto: true);

            // 3. Nebim Integrations (Ulutrans -> Nebim)
            Logger.Log("[AUTO] Starting Nebim Inbound/Outbound Integrations...", Logger.LogType.Info);
            var inboundService = new InboundIntegrationService();
            string company = "EF"; // Configuration / default
            string status = "0"; // default changed to "0" instead of empty
            string mov = "WMS_to_Host";
            
            // OP 9 (Outbound): Ulutrans WMS Outbound API warehouse "5" -> "01" dönüşümü
            // Ulutrans'ta outbound delivery'ler WarehouseCode="01" altında kayıtlı
            string outboundWarehouse = (warehouses == "5") ? "01" : warehouses;
            Logger.Log($"[AUTO] OP 9 Parameters -> Company={company}, Warehouse={outboundWarehouse} (raw={warehouses}), Status={status}, Mov={mov}", Logger.LogType.Info);

            // Sync Outbound Returns (Sales / Delivery)
            await inboundService.SyncReturnsFromUlustrans(company, outboundWarehouse, status, mov, dayWindow);

            // OP 10 (Inbound): Ulutrans WMS Inbound API uses warehouse "5" directly
            Logger.Log($"[AUTO] OP 10 Parameters -> Company={company}, Warehouse={warehouses}, Status={status}, Mov={mov}", Logger.LogType.Info);

            // Sync Inbound (ATF Receipts)
            await inboundService.SyncInboundToNebim(company, warehouses, status, mov, dayWindow);

            SyncStateManager.Save();
            Logger.Log("[AUTO] Full Integration Cycle Completed.", Logger.LogType.Success);
        }

        // NEW: Send each inbound order as a separate SOAP request (to avoid 10000 limit)
        public async Task RunInboundOrdersIndividuallyAsync(int lastNDays, string warehouseCodes, bool isAuto = false, Action<int, int>? onProgress = null)
        {
            string logPrefix = isAuto ? "[AUTO] " : "";
            
            try
            {
                Logger.Log($"{logPrefix}=== INBOUND ORDERS (INDIVIDUAL SOAP MODE) ===", Logger.LogType.Info);
                
                // Get all orders as separate XMLs
                var orderXmlDict = await Task.Run(() => _dataService.GetInboundOrderXmlList(lastNDays, warehouseCodes));
                
                if (orderXmlDict.Count == 0)
                {
                    Logger.Log($"{logPrefix}No inbound orders found.", Logger.LogType.Info);
                    return;
                }

                int totalOrders = orderXmlDict.Count;
                Logger.Log($"{logPrefix}Found {totalOrders} inbound order(s). Each will be sent as SEPARATE SOAP request.", Logger.LogType.Info);

                int currentOrder = 0;
                int successCount = 0;
                int failCount = 0;

                // Send each order as a separate SOAP request
                foreach (var kvp in orderXmlDict)
                {
                    currentOrder++;
                    string orderNo = kvp.Key;
                    string orderXml = kvp.Value;

                    Logger.Log($"{logPrefix}[{currentOrder}/{totalOrders}] Sending inbound order [{orderNo}] as separate SOAP request...", Logger.LogType.Info);
                    
                    onProgress?.Invoke(currentOrder, totalOrders);

                    try
                    {
                        string response = await _soapClient.SendSoapRequestAsync("addInboundOrder", orderXml);
                        Logger.Log($"{logPrefix}[{currentOrder}/{totalOrders}] Inbound Order [{orderNo}] SUCCESS: {response}", Logger.LogType.Debug);
                        successCount++;
                    }
                    catch (Exception ex)
                    {
                        Logger.Log($"{logPrefix}[{currentOrder}/{totalOrders}] Inbound Order [{orderNo}] FAILED: {ex.Message}", Logger.LogType.Error);
                        failCount++;
                    }
                }
                
                SyncStateManager.Save();
                Logger.Log($"{logPrefix}=== INBOUND ORDERS COMPLETED === Success: {successCount}, Failed: {failCount}, Total: {totalOrders}", Logger.LogType.Info);
            }
            catch (Exception ex)
            {
                Logger.Log($"{logPrefix}Critical Error in Inbound Orders: {ex.Message}", Logger.LogType.Error);
            }
        }

        // NEW: Send each outbound order as a separate SOAP request
        public async Task RunOutboundOrdersIndividuallyAsync(int lastNDays, string warehouseCodes, bool isAuto = false, Action<int, int>? onProgress = null)
        {
            string logPrefix = isAuto ? "[AUTO] " : "";
            
            try
            {
                Logger.Log($"{logPrefix}=== OUTBOUND ORDERS (INDIVIDUAL SOAP MODE) ===", Logger.LogType.Info);
                
                // Get all orders as separate XMLs
                var orderXmlDict = await Task.Run(() => _dataService.GetOutboundOrderXmlList(lastNDays, warehouseCodes));
                
                if (orderXmlDict.Count == 0)
                {
                    Logger.Log($"{logPrefix}No outbound orders found.", Logger.LogType.Info);
                    return;
                }

                int totalOrders = orderXmlDict.Count;
                Logger.Log($"{logPrefix}Found {totalOrders} outbound order(s). Each will be sent as SEPARATE SOAP request.", Logger.LogType.Info);

                int currentOrder = 0;
                int successCount = 0;
                int failCount = 0;

                // Send each order as a separate SOAP request
                foreach (var kvp in orderXmlDict)
                {
                    currentOrder++;
                    string orderNo = kvp.Key;
                    string orderXml = kvp.Value.OrderXml;

                    Logger.Log($"{logPrefix}[{currentOrder}/{totalOrders}] Sending order [{orderNo}] as separate SOAP request...", Logger.LogType.Info);
                    
                    onProgress?.Invoke(currentOrder, totalOrders);

                    try
                    {
                        string response = await _soapClient.SendSoapRequestAsync("addOutboundOrder", orderXml);
                        Logger.Log($"{logPrefix}[{currentOrder}/{totalOrders}] Order [{orderNo}] SUCCESS: {response}", Logger.LogType.Debug);
                        
                        // Check if FlowThrough needs to be sent
                        if (ConfigManager.Instance.EnableFlowThrough)
                        {
                            string flowXml = kvp.Value.FlowThroughXml;
                            if (!string.IsNullOrWhiteSpace(flowXml))
                            {
                                Logger.Log($"{logPrefix}[{currentOrder}/{totalOrders}] Sending FlowThrough references for [{orderNo}] as separate request...", Logger.LogType.Info);
                                try
                                {
                                    string flowResp = await _soapClient.SendSoapRequestAsync("addInboundFlowThrough", flowXml);
                                    Logger.Log($"{logPrefix}[{currentOrder}/{totalOrders}] FlowThrough [{orderNo}] SUCCESS: {flowResp}", Logger.LogType.Success);
                                }
                                catch (Exception fex)
                                {
                                    Logger.Log($"{logPrefix}[{currentOrder}/{totalOrders}] FlowThrough [{orderNo}] FAILED: {fex.Message}", Logger.LogType.Error);
                                    // Don't fail the whole order if only FlowThrough fails, or count as partial failure? 
                                    // We will just log the error to not disrupt the count.
                                }
                            }
                            else
                            {
                                Logger.Log($"{logPrefix}[{currentOrder}/{totalOrders}] No FlowThrough data found for [{orderNo}]. Skipping second request.", Logger.LogType.Info);
                            }
                        }

                        successCount++;
                    }
                    catch (Exception ex)
                    {
                        Logger.Log($"{logPrefix}[{currentOrder}/{totalOrders}] Order [{orderNo}] FAILED: {ex.Message}", Logger.LogType.Error);
                        failCount++;
                    }
                }

                SyncStateManager.Save();
                Logger.Log($"{logPrefix}=== OUTBOUND ORDERS COMPLETED === Success: {successCount}, Failed: {failCount}, Total: {totalOrders}", Logger.LogType.Info);
            }
            catch (Exception ex)
            {
                Logger.Log($"{logPrefix}Critical Error in Outbound Orders: {ex.Message}", Logger.LogType.Error);
            }
        }

        // NEW: Send each E-Commerce outbound order as a separate SOAP request
        public async Task RunOutboundRetailOrdersIndividuallyAsync(int lastNDays, string warehouseCodes, bool isAuto = false, Action<int, int>? onProgress = null)
        {
            string logPrefix = isAuto ? "[AUTO] " : "";
            
            try
            {
                Logger.Log($"{logPrefix}=== E-COMMERCE OUTBOUND ORDERS ===", Logger.LogType.Info);
                
                // Get all orders as separate XMLs using Retail SP
                var orderXmlDict = await Task.Run(() => _dataService.GetOutboundOrderXmlList(lastNDays, warehouseCodes, "qry_GoodsOutForRetailUlustrans"));
                
                if (orderXmlDict.Count == 0)
                {
                    Logger.Log($"{logPrefix}No E-Commerce outbound orders found.", Logger.LogType.Info);
                    return;
                }

                int totalOrders = orderXmlDict.Count;
                Logger.Log($"{logPrefix}Found {totalOrders} E-Commerce outbound order(s).", Logger.LogType.Info);

                int currentOrder = 0;
                int successCount = 0;
                int failCount = 0;

                // Send each order as a separate SOAP request
                foreach (var kvp in orderXmlDict)
                {
                    currentOrder++;
                    string orderNo = kvp.Key;
                    string orderXml = kvp.Value.OrderXml;

                    Logger.Log($"{logPrefix}[{currentOrder}/{totalOrders}] Sending e-commerce order [{orderNo}]...", Logger.LogType.Info);
                    
                    onProgress?.Invoke(currentOrder, totalOrders);

                    try
                    {
                        string response = await _soapClient.SendSoapRequestAsync("addOutboundOrder", orderXml);
                        Logger.Log($"{logPrefix}[{currentOrder}/{totalOrders}] Order [{orderNo}] SUCCESS: {response}", Logger.LogType.Debug);
                        
                        successCount++;
                    }
                    catch (Exception ex)
                    {
                        Logger.Log($"{logPrefix}[{currentOrder}/{totalOrders}] Order [{orderNo}] FAILED: {ex.Message}", Logger.LogType.Error);
                        failCount++;
                    }
                }

                Logger.Log($"{logPrefix}=== E-COMMERCE OUTBOUND COMPLETED === Success: {successCount}, Failed: {failCount}, Total: {totalOrders}", Logger.LogType.Info);
            }
            catch (Exception ex)
            {
                Logger.Log($"{logPrefix}Critical Error in E-Commerce Outbound: {ex.Message}", Logger.LogType.Error);
            }
        }

        // --- DataTable Flow ---

        public async Task RunTableStep(string name, string tableName, string soapMethod, Func<System.Data.DataTable> dataFetcher, bool isAuto = false)
        {
             await RunSingleTableOperationAsync(name, tableName, soapMethod, dataFetcher, previewOnly: false, isAuto: isAuto);
        }

        public async Task RunSingleTableOperationAsync(string operationName, string tableName, string soapMethod, Func<System.Data.DataTable> dataFetcher, bool previewOnly, bool isAuto = false, Action<int, int>? onProgress = null)
        {
            string logPrefix = isAuto ? "[AUTO] " : "";
            try
            {
                Logger.Log($"{logPrefix}Starting {operationName}...", Logger.LogType.Info);
                var dt = await Task.Run(dataFetcher); 

                if (dt == null || dt.Rows.Count == 0)
                {
                    Logger.Log($"{logPrefix}No data found for {operationName}.", Logger.LogType.Info);
                    return;
                }

                if (previewOnly)
                {
                    // Generate Preview of XML logic
                    string xmlEnvelope = _soapClient.ConstructSoapXml(soapMethod, tableName, dt);
                    
                    // Mask Password for display
                    string debugEnvelope = xmlEnvelope.Replace(ConfigManager.Instance.ApiPassword, "*****");

                    Logger.Log($"Preview: Found {dt.Rows.Count} records for {operationName}.", Logger.LogType.Info);
                    Logger.Log($"XML Preview:\n{debugEnvelope}", Logger.LogType.XmlPreview);
                }
                else
                {
                    // BATCH PROCESSING: Split data into batches to avoid API limit (max 10000)
                    int batchSize = ConfigManager.Instance.BatchSize;
                    int totalRows = dt.Rows.Count;
                    int totalBatches = (int)Math.Ceiling((double)totalRows / batchSize);
                    
                    Logger.Log($"{logPrefix}{operationName}: {totalRows} total records, BatchSize={batchSize}, Batches={totalBatches}", Logger.LogType.Info);
                    
                    int successCount = 0;
                    int failCount = 0;
                    
                    for (int batchIndex = 0; batchIndex < totalBatches; batchIndex++)
                    {
                        try
                        {
                            // Slice the DataTable for this batch
                            var batchRows = dt.AsEnumerable()
                                .Skip(batchIndex * batchSize)
                                .Take(batchSize);
                            
                            // Handle case where Skip/Take returns empty (edge case safety)
                            if (!batchRows.Any()) continue;
                            
                            System.Data.DataTable batchTable = batchRows.CopyToDataTable();
                            
                            Logger.Log($"{logPrefix}[BATCH {batchIndex + 1}/{totalBatches}] Sending {batchTable.Rows.Count} records for {operationName}...", Logger.LogType.Info);
                            
                            onProgress?.Invoke(batchIndex + 1, totalBatches);
                            
                            string response = await _soapClient.SendSoapRequestAsync(soapMethod, tableName, batchTable);
                            Logger.Log($"{logPrefix}[BATCH {batchIndex + 1}/{totalBatches}] {operationName} Success: {response}", Logger.LogType.Success);
                            successCount++;
                        }
                        catch (Exception batchEx)
                        {
                            Logger.Log($"{logPrefix}[BATCH {batchIndex + 1}/{totalBatches}] {operationName} Failed: {batchEx.Message}", Logger.LogType.Error);
                            failCount++;
                        }
                    }
                    
                    // Summary
                    if (totalBatches > 1)
                    {
                        Logger.Log($"{logPrefix}{operationName} COMPLETED: {successCount}/{totalBatches} batches succeeded, {failCount} failed.", 
                            failCount == 0 ? Logger.LogType.Success : Logger.LogType.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"{logPrefix}Critical Error in {operationName}: {ex.Message}", Logger.LogType.Error);
            }
        }


        // --- XML Flow ---

        public async Task RunXmlStep(string name, Func<string> xmlGen, string method, bool isAuto = false)
        {
            await RunSingleXmlOperationAsync(name, xmlGen, method, previewOnly: false, isAuto: isAuto);
        }

        public async Task RunSingleXmlOperationAsync(string operationName, Func<string> xmlGenerator, string soapMethod, bool previewOnly, bool isAuto = false)
        {
            string logPrefix = isAuto ? "[AUTO] " : "";
             try
            {
                Logger.Log($"{logPrefix}Starting {operationName}...", Logger.LogType.Info);
                string xml = await Task.Run(xmlGenerator); 

                if (string.IsNullOrWhiteSpace(xml))
                {
                    Logger.Log($"{logPrefix}No data found for {operationName}.", Logger.LogType.Info);
                    return;
                }

                if (previewOnly)
                {
                    Logger.Log($"XML Preview for {operationName}:\n{xml}", Logger.LogType.XmlPreview);
                }
                else
                {
                    try
                    {
                        string response = await _soapClient.SendSoapRequestAsync(soapMethod, xml);
                        Logger.Log($"{logPrefix}{operationName} Success: {response}", Logger.LogType.Success);
                    }
                    catch (Exception ex)
                    {
                        Logger.Log($"{logPrefix}{operationName} Failed: {ex.Message}", Logger.LogType.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"{logPrefix}Critical Error in {operationName}: {ex.Message}", Logger.LogType.Error);
            }
        }
        public async Task RunGetATFListAsync(string title, string method, string companyCode, string warehouseCode, string status, string movementType, string orderNo, bool previewOnly)
        {
            try
            {
               // Construct Payload with explicit parameters
               // OrderNumber is optional, check if empty
               string orderTag = string.IsNullOrWhiteSpace(orderNo) ? "" : $"<OrderNumber>{orderNo}</OrderNumber>";
               
               // Status: If "All" or empty, maybe don't send tag? Or send empty? 
               // User provided combo: 0 or 1. If empty, we send empty.
               string statusTag = $"<Status>{status}</Status>";

               string xmlPayload = $@"<InboundDeliveryQuery xmlns="""">
    <CompanyCode>{companyCode}</CompanyCode>
    <WarehouseCode>{warehouseCode}</WarehouseCode>
    {statusTag}
    {orderTag}
    <MovementType>{movementType}</MovementType>
</InboundDeliveryQuery>";

                if (previewOnly)
                {
                    Logger.Log($"[PREVIEW] {title} Request for WH {warehouseCode}:\n{xmlPayload}", Logger.LogType.XmlPreview);
                    return; 
                }

                Logger.Log($"Fetching Inbound ATF List for WH {warehouseCode}...", Logger.LogType.Info);
                string response = await _soapClient.SendSoapRequestAsync(method, xmlPayload);

                // Log Raw Response for Debugging (User requested this specifically)
                Logger.Log($"[RAW RESPONSE] {title}:\n{response}", Logger.LogType.Info);

                // Parse Response
                XDocument doc = XDocument.Parse(response);
                
                // Check if Fault or Error
                var stateVal = doc.Descendants().FirstOrDefault(x => x.Name.LocalName == "state" || x.Name.LocalName == "State")?.Value;
                var messageVal = doc.Descendants().FirstOrDefault(x => x.Name.LocalName == "message" || x.Name.LocalName == "Message")?.Value;
                
                if (!string.IsNullOrEmpty(stateVal) && stateVal != "0" && stateVal != "1")
                {
                    Logger.Log($"Service returned Error State: {stateVal}, Message: {messageVal}", Logger.LogType.Error);
                    // Don't continue if error
                    return;
                }

                var resultList = doc.Descendants().Where(x => x.Name.LocalName == "ENT016_IRS");

                if (!resultList.Any())
                {
                    Logger.Log("No ENT016_IRS records found in response.", Logger.LogType.Warning);
                    return;
                }

                int count = resultList.Count();
                Logger.Log($"Found {count} ATF records.", Logger.LogType.Info);
                
                // Just Log the Details (View Only)
                foreach (var irs in resultList)
                {
                        var irsn = irs.Elements().FirstOrDefault(x => x.Name.LocalName == "S16IRSN")?.Value;
                        var sku = irs.Elements().FirstOrDefault(x => x.Name.LocalName == "S16SKU")?.Value;
                        var atfn = irs.Elements().FirstOrDefault(x => x.Name.LocalName == "S16ATFN")?.Value;
                        var sipn = irs.Elements().FirstOrDefault(x => x.Name.LocalName == "S16SIPN")?.Value;
                        var mikt = irs.Elements().FirstOrDefault(x => x.Name.LocalName == "S16MIKT")?.Value;
                        var stat = irs.Elements().FirstOrDefault(x => x.Name.LocalName == "S16STAT")?.Value;
                        
                        Logger.Log($" -> Detail: IRS={irsn}, SKU={sku}, Qty={mikt}, Order={sipn}, ATF={atfn}, Stat={stat}", Logger.LogType.Info);

                        // ERP Save Logic (Commented out as per user request to just view data)
                        /*
                        _dataService.SaveInboundATF(irsn, sku, decimal.Parse(mikt), 0, atfn, sipn, "", stat);
                        */
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"Error in {title}: {ex.Message}", Logger.LogType.Error);
            }
        }
        public async Task RunGetOutboundListAsync(string companyCode, string warehouseCode, string status, string movementType, int lastNDays, bool previewOnly)
        {
            try
            {
                string statusTag = string.IsNullOrEmpty(status) ? "" : $"<Status>{status}</Status>";
                string movementTag = string.IsNullOrEmpty(movementType) ? "" : $"<MovementType>{movementType}</MovementType>";
                
                // int days = lastNDays > 0 ? lastNDays : 1;
                // DateTime startDate = DateTime.Now.Date.AddDays(-days); 
                // string startDateTag = $"<StartDate>{startDate:yyyy-MM-ddTHH:mm:ss}</StartDate>";
                // Tarih kısıtı kaldırıldı, statü bazlı çalışılacak

                // Bare Parameter Style - Root xmlns=""
                string xmlPayload = $@"<OutboundDeliveryQuery xmlns="""">
    <CompanyCode>{companyCode}</CompanyCode>
    <WarehouseCode>{warehouseCode}</WarehouseCode>
    {statusTag}
    {movementTag}
</OutboundDeliveryQuery>";

                if (previewOnly)
                {
                    Logger.Log($"[PREVIEW] Outbound Delivery List Request for WH {warehouseCode} (Statü Bazlı):\n{xmlPayload}", Logger.LogType.XmlPreview);
                    return;
                }

                Logger.Log($"Fetching Outbound Delivery List for WH {warehouseCode} (Statü Bazlı)...", Logger.LogType.Info);
                
                // Assuming "getOutBoundDeliveryList" is the correct SOAP Action code
                string response = await _soapClient.SendSoapRequestAsync("getOutBoundDeliveryList", xmlPayload);

                Logger.Log($"[RAW RESPONSE] Outbound Delivery List:\n{response}", Logger.LogType.Info);

                XDocument doc = XDocument.Parse(response);
                
                // Check if Fault
                if (response.Contains("Fault") || response.Contains("<faultcode>"))
                {
                     var faultString = doc.Descendants().FirstOrDefault(x => x.Name.LocalName == "faultstring")?.Value;
                     Logger.Log($"SOAP Fault: {faultString}", Logger.LogType.Error);
                     return;
                }

                // Re-parsing is not needed, 'doc' is already parsed at line 260

                var deliveryList = doc.Descendants().Where(x => x.Name.LocalName == "OutboundDelivery");
                int count = deliveryList.Count();
                Logger.Log($"Found {count} Outbound Delivery root records.", Logger.LogType.Info);

                if (count == 0 && !string.IsNullOrEmpty(companyCode))
                {
                    Logger.Log($"[HINT] No records found. You provided CompanyCode='{companyCode}'. Try clearing the Company Code field to see if that helps.", Logger.LogType.Warning);
                }

                foreach (var delivery in deliveryList)
                {
                    // 3. Check Condition: ENT009 (Waybill) must exist
                    var ent009List = delivery.Descendants().Where(x => x.Name.LocalName == "ENT009").ToList();
                    
                    if (!ent009List.Any())
                    {
                        Logger.Log(" -> Skipping Record: No ENT009 (Waybill) data found (Empty ENT009 check).", Logger.LogType.Warning);
                        continue;
                    }

                    Logger.Log(" -> Processing Record (Has ENT009 data):", Logger.LogType.Info);

                    // ENT006: Master Info
                    var ent006 = delivery.Descendants().FirstOrDefault(x => x.Name.LocalName == "ENT006");
                    if (ent006 != null)
                    {
                        var sipn = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06SIPN")?.Value; // Order No
                        if (string.IsNullOrEmpty(sipn)) sipn = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06TESL")?.Value; // Delivery No
                        if (string.IsNullOrEmpty(sipn)) sipn = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06KAMN")?.Value; // Kampanya/Ref
                        
                        var cari = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06CARI")?.Value; // Customer
                        if (string.IsNullOrEmpty(cari)) cari = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06ACIN")?.Value; // Customer Name
                        
                        Logger.Log($"    [ENT006] Order: {sipn}, Customer: {cari}", Logger.LogType.Info);
                    }

                    // ENT009: Waybills
                    foreach (var ent009 in ent009List)
                    {
                        // Guessing fields: S09IRSN (Waybill No), S09TARI (Date)
                        var irsn = ent009.Elements().FirstOrDefault(x => x.Name.LocalName == "S09IRSN" || x.Name.LocalName == "S09IRS" || x.Name.LocalName == "S09EWAYBILLNO")?.Value;
                         Logger.Log($"    [ENT009] Waybill No: {irsn}", Logger.LogType.Info);
                    }

                    // ENT007: Lines
                    var ent007List = delivery.Descendants().Where(x => x.Name.LocalName == "ENT007").ToList();
                    Logger.Log($"    [ENT007] Found {ent007List.Count} Line Items.", Logger.LogType.Info);
                    foreach(var ent007 in ent007List)
                    {
                         var sku = ent007.Elements().FirstOrDefault(x => x.Name.LocalName == "S07SKU")?.Value;
                         if (string.IsNullOrEmpty(sku)) sku = ent007.Elements().FirstOrDefault(x => x.Name.LocalName == "S07SKOD")?.Value;
                         
                         var qty = ent007.Elements().FirstOrDefault(x => x.Name.LocalName == "S07MIKT")?.Value;
                         if (!string.IsNullOrEmpty(sku))
                            Logger.Log($"       Line: SKU={sku}, Qty={qty}", Logger.LogType.Info);
                    }
                }
            }
            catch (Exception ex)
            {
               Logger.Log($"Error in GetOutboundDeliveryList: {ex.Message}", Logger.LogType.Error);
            }
        }
    }
}
