using System;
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
            await RunTableStep("Product Tree", "ENT004PL", "addSKUProductTree", () => _dataService.GetProductTreeTable(timeWindow), isAuto: true);
            
            // 2. Orders (With Warehouse filter)
            // Note: We use the single timeWindow setting. 
            // Ideally should be Hours, but if SP expects Days, 1 Hour Setting = 1 Day Parameter = OK.
            await RunXmlStep("Inbound Orders", 
                () => _dataService.GetInboundOrderXml(dayWindow, warehouses), 
                "addInboundOrder", isAuto: true);
                
            await RunXmlStep("Outbound Orders", 
                () => _dataService.GetOutboundOrderXml(dayWindow, warehouses), 
                "addOutboundOrder", isAuto: true);

            Logger.Log("[AUTO] Full Integration Cycle Completed.", Logger.LogType.Success);
        }

        // --- DataTable Flow ---

        public async Task RunTableStep(string name, string tableName, string soapMethod, Func<System.Data.DataTable> dataFetcher, bool isAuto = false)
        {
             await RunSingleTableOperationAsync(name, tableName, soapMethod, dataFetcher, previewOnly: false, isAuto: isAuto);
        }

        public async Task RunSingleTableOperationAsync(string operationName, string tableName, string soapMethod, Func<System.Data.DataTable> dataFetcher, bool previewOnly, bool isAuto = false)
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
                    try
                    {
                        string response = await _soapClient.SendSoapRequestAsync(soapMethod, tableName, dt);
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
                
                int days = lastNDays > 0 ? lastNDays : 1;
                DateTime startDate = DateTime.Now.Date.AddDays(-days); 
                string startDateTag = $"<StartDate>{startDate:yyyy-MM-ddTHH:mm:ss}</StartDate>";

                // Bare Parameter Style - Root xmlns=""
                string xmlPayload = $@"<OutboundDeliveryQuery xmlns="""">
    <CompanyCode>{companyCode}</CompanyCode>
    <WarehouseCode>{warehouseCode}</WarehouseCode>
    {statusTag}
    {movementTag}
    {startDateTag}
</OutboundDeliveryQuery>";

                if (previewOnly)
                {
                    Logger.Log($"[PREVIEW] Outbound Delivery List Request for WH {warehouseCode} (Last {days} Days):\n{xmlPayload}", Logger.LogType.XmlPreview);
                    return;
                }

                Logger.Log($"Fetching Outbound Delivery List for WH {warehouseCode} (Last {days} Days, Start: {startDate:yyyy-MM-dd})...", Logger.LogType.Info);
                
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
                        var cari = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06CARI")?.Value; // Customer
                        Logger.Log($"    [ENT006] Order: {sipn}, Customer: {cari}", Logger.LogType.Info);
                    }

                    // ENT009: Waybills
                    foreach (var ent009 in ent009List)
                    {
                        // Guessing fields: S09IRSN (Waybill No), S09TARI (Date)
                        var irsn = ent009.Elements().FirstOrDefault(x => x.Name.LocalName == "S09IRSN" || x.Name.LocalName == "S09IRS")?.Value;
                         Logger.Log($"    [ENT009] Waybill No: {irsn}", Logger.LogType.Info);
                    }

                    // ENT007: Lines
                    var ent007List = delivery.Descendants().Where(x => x.Name.LocalName == "ENT007").ToList();
                    Logger.Log($"    [ENT007] Found {ent007List.Count} Line Items.", Logger.LogType.Info);
                    foreach(var ent007 in ent007List)
                    {
                         var sku = ent007.Elements().FirstOrDefault(x => x.Name.LocalName == "S07SKU")?.Value;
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
