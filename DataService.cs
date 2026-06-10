using System;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using NebimToUlustransIntegrator.Properties;
using NebimToUlustransIntegrator.Models;

namespace NebimToUlustransIntegrator
{
    public class DataService
    {
        private string GetConnectionString()
        {
            return ConfigManager.Instance.SqlConnectionString;
        }

        private DataTable ExecuteQuery(string procedureName, Dictionary<string, object> parameters)
        {
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(procedureName, conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                foreach (var param in parameters)
                {
                    cmd.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                }

                SqlDataAdapter da = new SqlDataAdapter(cmd);
                DataTable dt = new DataTable();
                
                try 
                {
                    conn.Open();
                    da.Fill(dt);
                    return dt;
                }
                catch (Exception ex)
                {
                    Logger.Log($"SQL Error in {procedureName}: {ex.Message}", Logger.LogType.Error);
                    throw;
                }
            }
        }

        private DataSet ExecuteQueryDataSet(string procedureName, Dictionary<string, object> parameters)
        {
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(procedureName, conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                foreach (var param in parameters)
                {
                    cmd.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                }

                SqlDataAdapter da = new SqlDataAdapter(cmd);
                DataSet ds = new DataSet();
                
                try 
                {
                    conn.Open();
                    da.Fill(ds);
                    return ds;
                }
                catch (Exception ex)
                {
                    Logger.Log($"SQL Error in {procedureName} (DataSet): {ex.Message}", Logger.LogType.Error);
                    throw;
                }
            }
        }

        // Generic XML Generator for flat tables
        private string GenerateXmlFromTable(DataTable dt, string rowTag)
        {
            StringBuilder sb = new StringBuilder();
            foreach (DataRow row in dt.Rows)
            {
                sb.Append($"<axat:{rowTag}>");
                foreach (DataColumn col in dt.Columns)
                {
                    string val = row[col]?.ToString() ?? "";
                    // Simple XML escaping
                    val = System.Security.SecurityElement.Escape(val);
                    sb.Append($"<{col.ColumnName}>{val}</{col.ColumnName}>");
                }
                sb.Append($"</axat:{rowTag}>");
            }
            return sb.ToString();
        }

        public DataTable GetFirmMasterTable(int lastNHours)
        {
            return ExecuteQuery("qry_ExportAccountForUlustrans", new Dictionary<string, object> { { "@LastNHour", lastNHours } });
        }

        public DataTable GetFirmAddressTable(int lastNHours)
        {
            return ExecuteQuery("qry_ExportAccountAddressForUlustrans", new Dictionary<string, object> { { "@LastNHour", lastNHours } });
        }

        public DataTable GetProductTable(int lastNHours)
        {
            return ExecuteQuery("qry_ExportProductForUlustrans", new Dictionary<string, object> { { "@LastNHour", lastNHours } });
        }

        public DataTable GetBarcodeTable(int lastNHours)
        {
            return ExecuteQuery("qry_ExportProductBarcodeForUlustrans", new Dictionary<string, object> { { "@LastNHour", lastNHours } });
        }

        public DataTable GetProductPropTable(int lastNHours)
        {
            return ExecuteQuery("qry_ExportProductPropertyForUlustrans", new Dictionary<string, object> { { "@LastNHour", lastNHours } });
        }

        public DataTable GetProductTreeTable(int lastNHours)
        {
            return ExecuteQuery("qry_ExportProductTreeForUlustrans", new Dictionary<string, object> { { "@LastNHour", lastNHours } });
        }

        // Complex: Inbound Order (Group by S13BNUM)
        // Master fields (ENT013_MST) - matching provided XML sample
        private static readonly string[] InboundMasterFieldsOrdered = new string[]
        {
            "S13SKOD", "S13HKOD", "S13BNUM", "S13SIPT", "S13TEST", "S13AKOD", "S13EHKD",
            "S13FIRM", "S13IRST", "S13NOT1", "S13KTIP", "S13ITAR", "S13IZMN", "ERP_ID", "S13STAT", "S13RCVDATE"
        };

        // Detail fields (ENT013) - matching provided XML sample
        private static readonly string[] InboundDetailFieldsOrdered = new string[]
        {
            "S13SKOD", "S13HKOD", "S13BNUM", "S13KALN", "S13AKOD", "S13SIPT", "S13TEST",
            "S13SKU", "S13LOT", "S13FIRM", "S13MIKT", "S13SIM", "S13TMIK", "S13OSMIK", 
            "S13KTIP", "S13ITAR", "S13IZMN", "S13TMTR", "S13TMZM", "S13IRST", "S13RAFOM",
            "S13REFT", "ERP_ID", "S13NOT2", "S13ISRESERVED", "S13STAT", "S13RCVDATE"
        };

        public string GetInboundOrderXml(int lastNDays, string warehouseCodes)
        {
            // Legacy: Returns all orders concatenated (for backward compatibility)
            var orderXmlDict = GetInboundOrderXmlList(lastNDays, warehouseCodes);
            if (orderXmlDict.Count == 0) return "";
            
            StringBuilder sb = new StringBuilder();
            foreach (var kvp in orderXmlDict)
            {
                sb.Append(kvp.Value);
            }
            return sb.ToString();
        }

        // NEW: Returns each inbound order as separate XML in a Dictionary (Key: OrderNo, Value: XML)
        // This allows sending each order as a separate SOAP request to avoid 10000 row limit
        public Dictionary<string, string> GetInboundOrderXmlList(int lastNDays, string warehouseCodes)
        {
            var result = new Dictionary<string, string>();
            
            var dt = ExecuteQuery("qry_GoodsInForUlustrans", new Dictionary<string, object> { 
                { "@LastNDay", lastNDays },
                { "@WarehouseCodes", warehouseCodes }
            });

            if (dt.Rows.Count == 0) return result;

            // Grouping logic based on S13BNUM (Order No)
            var groups = dt.AsEnumerable().GroupBy(r => r["S13BNUM"]);

            foreach (var group in groups)
            {
                StringBuilder sb = new StringBuilder();
                DataRow masterRow = group.First();
                string orderNo = masterRow["S13BNUM"]?.ToString() ?? "UNKNOWN";

                // Use wms: prefix as per reference image (left side)
                sb.Append("<wms:InboundOrderV1>"); 

                // Master Container with wms prefix
                sb.Append("<wms:ENT013_MST>");
                foreach (string fieldName in InboundMasterFieldsOrdered)
                {
                    object val = dt.Columns.Contains(fieldName) ? masterRow[fieldName] : null;

                    // FIX for "S13SKOD cannot be NULL"
                    if (fieldName == "S13SKOD" && (val == null || val == DBNull.Value || string.IsNullOrEmpty(val.ToString())))
                    {
                        // Fallback to config, or default "01" if config is also empty
                        string companyCode = ConfigManager.Instance.CompanyCode;
                        val = !string.IsNullOrEmpty(companyCode) ? companyCode : "EF";
                    }

                    sb.Append(FormatXmlNodeSmart(fieldName, val, null)); // Master alanları prefix olmadan
                }
                sb.Append("</wms:ENT013_MST>");

                // Detail List Container with wms prefix
                sb.Append("<wms:ENT013_List>");
                foreach (DataRow row in group)
                {
                    sb.Append("<ENT013>");
                    foreach (string fieldName in InboundDetailFieldsOrdered)
                    {
                        object val = dt.Columns.Contains(fieldName) ? row[fieldName] : null;
                        sb.Append(FormatXmlNodeSmart(fieldName, val, null)); // Detail alanları prefix olmadan
                    }
                    sb.Append("</ENT013>");
                }
                sb.Append("</wms:ENT013_List>");
                
                sb.Append("</wms:InboundOrderV1>");
                
                result[orderNo] = sb.ToString();
            }
            
            return result;
        }


        private string FormatXmlNode(string nodeName, object value, string prefix = null)
        {
            string pfx = string.IsNullOrEmpty(prefix) ? "" : prefix + ":";
            
            if (value == null || value == DBNull.Value)
            {
                return $"<{pfx}{nodeName} xsi:nil=\"true\" />";
            }
            
            string stringVal = value.ToString();
            // If empty string, check user preference. Sample shows <S13LOT /> for empty. 
            // For now, let's treat Empty string as empty tag, and Null as nil.
            if (string.IsNullOrEmpty(stringVal))
            {
                 return $"<{pfx}{nodeName} />";
            }

            return $"<{pfx}{nodeName}>{System.Security.SecurityElement.Escape(stringVal)}</{pfx}{nodeName}>";
        }

        // Complex: Outbound Order (Group by S00TESN) - Returns all orders as single concatenated XML (legacy)
        public string GetOutboundOrderXml(int lastNDays, string warehouseCodes)
        {
            var orderResultDict = GetOutboundOrderXmlList(lastNDays, warehouseCodes);
            if (orderResultDict.Count == 0) return "";
            
            // Concatenate all order XMLs for backward compatibility (Note: this drops FlowThroughXml)
            StringBuilder sb = new StringBuilder();
            foreach (var kvp in orderResultDict)
            {
                sb.Append(kvp.Value.OrderXml);
            }
            return sb.ToString();
        }

        // NEW: Returns concatenated string of E-Commerce outbound orders for preview
        public string GetOutboundRetailOrderXml(int lastNDays, string warehouseCodes)
        {
            var orderResultDict = GetOutboundOrderXmlList(lastNDays, warehouseCodes, "qry_GoodsOutForRetailUlustrans");
            if (orderResultDict.Count == 0) return "";
            
            StringBuilder sb = new StringBuilder();
            foreach (var kvp in orderResultDict)
            {
                sb.Append(kvp.Value.OrderXml);
            }
            return sb.ToString();
        }

        private static readonly string[] FlowThroughFieldsOrdered = new string[]
        {
            "S13SKOD", "S13HKOD", "S13BNUM", "S13DSIPNO", "S13KTIP", "S13ITAR", "S13IZMN"
        };

        // NEW: Returns each order as separate XML and FlowThrough data in a Dictionary (Key: OrderNo, Value: OutboundOrderResult)
        // This allows sending each order as a separate SOAP request
        public Dictionary<string, OutboundOrderResult> GetOutboundOrderXmlList(int lastNDays, string warehouseCodes, string spName = "qry_GoodsOutForUlustrans")
        {
            var result = new Dictionary<string, OutboundOrderResult>();
            
            DataSet ds = ExecuteQueryDataSet(spName, new Dictionary<string, object> { 
                { "@LastNDay", lastNDays },
                { "@WarehouseCodes", warehouseCodes }
            });

            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
            {
                Logger.Log("GetOutboundOrderXmlList: No data found in the first table (Outbound Orders).", Logger.LogType.Warning);
                return result;
            }

            DataTable dt = ds.Tables[0];
            DataTable? dtFlowThrough = ds.Tables.Count > 1 ? ds.Tables[1] : null;

            Logger.Log($"GetOutboundOrderXmlList: Found {dt.Rows.Count} rows in Orders table. FlowThrough table has {(dtFlowThrough?.Rows.Count ?? 0)} rows.", Logger.LogType.Info);
            
            if (dtFlowThrough == null)
            {
                Logger.Log("GetOutboundOrderXmlList: Second result set (FlowThrough) is MISSING from stored procedure.", Logger.LogType.Warning);
            }

            // Key: S00TESN - Use Trim to ensure consistent matching with second result set
            var groups = dt.AsEnumerable().GroupBy(r => (r["S00TESN"]?.ToString() ?? "UNKNOWN").Trim());

            bool isRetail = spName == "qry_GoodsOutForRetailUlustrans";

            // Definition of Strict Field Orders
            List<string> headerFields;
            List<string> lineFields;

            if (isRetail)
            {
                // E-TİCARET: Ulutrans'ın talep ettiği XML ile BİREBİR alan seti ve sırası.
                // Hedefte olmayan alanlar (S00SNOT, S00YUKN, S00CDAT, S00STAT, S00UDAT, S00IDOC,
                // S00PRIO, ERP_ID, S00EC_ISKAPODEME/TUTAR/KARGOTESZMN/KARGOTESZMN2/ISGIFT, S00EC_TEL2)
                // BİLİNÇLİ OLARAK gönderilmez.
                headerFields = new List<string> {
                    "S00SKOD", "S00TESN", "S00DKAN", "S00SMUS", "S00TMUS", "S00FDRM",
                    "S00INT1", "S00INT2", "S00ACIN", "S00ITAR", "S00IZMN",
                    "S00HTP1", "S00HTP2", "S00CARGO", "S00ISECOMM",
                    "S00EC_FIRADI", "S00EC_UKOD", "S00EC_ILKOD", "S00EC_ILCE", "S00EC_SEMT",
                    "S00EC_PKOD", "S00EC_TEL1", "S00EC_EMAIL", "S00EC_PLATFORM"
                };

                // Satır: hedef XML'deki alanlar ve sıra. S01SIM SP'den beklenmez, default "1" gider.
                lineFields = new List<string> {
                    "S01SKOD", "S01TESL", "S01KALN", "S01SKU", "S01MIKT", "S01SIM",
                    "S01TMIK", "S01ITAR", "S01IZMN", "S01OSMIK"
                };
            }
            else
            {
                headerFields = new List<string> {
                    "S00SKOD", "S00TESN", "S00DKAN", "S00SMUS", "S00TMUS", "S00FDRM", "S00SNOT",
                    "S00ACIN",
                    "S00ITAR", "S00IZMN", "S00IDOC",
                    "S00YUKN",
                    "S00HTP1", "S00HTP2", "S00CDAT", "S00STAT", "S00UDAT",
                    "S00PRIO", "ERP_ID", "S00CARGO",
                    "S00ISECOMM", "S00EC_ISKAPODEME", "S00EC_TUTAR", "S00EC_KARGOTESZMN", "S00EC_KARGOTESZMN2", "S00EC_ISGIFT"
                };

                lineFields = new List<string> {
                    "S01SKOD", "S01TESL", "S01KALN", "S01SKU", "S01LOTN", "S01MIKT",
                    "S01SIM",
                    "S01TMIK",
                    "S01MSTR",
                    "S01ITAR", "S01IZMN", "S01IDOC", "S01PRICE", "S01CDAT", "S01STAT", "S01UDAT", "ERP_ID",
                    "S01OSMIK",
                    "S01MYTR", "S01PICKSIM"
                };
            }

            foreach (var group in groups)
            {
                StringBuilder sb = new StringBuilder();
                DataRow masterRow = group.First();
                string orderNo = (masterRow["S00TESN"]?.ToString() ?? "UNKNOWN").Trim();
                
                // 1. Build Outbound Order XML
                sb.Append("<wms:OutboundOrderV1>"); 
                sb.Append("<wms:ENT000>"); 
                
                foreach (var field in headerFields)
                {
                    if (field == "S00IZMN" || field == "S01IZMN") {
                        object val = dt.Columns.Contains(field) ? masterRow[field] : null;
                        string timeStr = val?.ToString()?.Replace(":", "") ?? "";
                        sb.Append(FormatXmlNodeSmart(field, timeStr, null));
                    }
                    else {
                        object val = dt.Columns.Contains(field) ? masterRow[field] : null;
                        if (field == "S00SKOD" && (val == null || val == DBNull.Value || string.IsNullOrEmpty(val.ToString())))
                        {
                            string companyCode = ConfigManager.Instance.CompanyCode;
                            val = !string.IsNullOrEmpty(companyCode) ? companyCode : "EF";
                        }
                        // S00EC_PLATFORM boşsa varsayılan platform adı gönderilir.
                        if (field == "S00EC_PLATFORM" && (val == null || val == DBNull.Value || string.IsNullOrEmpty(val.ToString())))
                        {
                            val = "kendi web sayfası";
                        }
                        sb.Append(FormatXmlNodeSmart(field, val, null));
                    }
                }
                sb.Append("</wms:ENT000>");

                sb.Append("<wms:ENT001_List>");
                foreach (DataRow row in group)
                {
                    sb.Append("<ENT001>"); 
                    foreach (var field in lineFields)
                    {
                        object val = dt.Columns.Contains(field) ? row[field] : null;
                        if (field == "S01SKOD" && (val == null || val == DBNull.Value || string.IsNullOrEmpty(val.ToString())))
                        {
                            string companyCode = ConfigManager.Instance.CompanyCode;
                            val = !string.IsNullOrEmpty(companyCode) ? companyCode : "EF";
                        }
                        // S01SIM SP'den gelmez; boşsa varsayılan "1" gönderilir.
                        if (field == "S01SIM" && (val == null || val == DBNull.Value || string.IsNullOrEmpty(val.ToString())))
                        {
                            val = "1";
                        }
                        sb.Append(FormatXmlNodeSmart(field, val, null));
                    }
                    sb.Append("</ENT001>");
                }
                sb.Append("</wms:ENT001_List>");
                sb.Append("</wms:OutboundOrderV1>");
                
                string orderXml = sb.ToString();

                // 2. Build FlowThrough XML
                string flowThroughXml = "";
                
                // DATA SOURCE: 
                // A) Second table if provided (Legacy/Explicit)
                // B) Main table if columns S13_... exist (New SP structure)
                
                IEnumerable<DataRow> flowRows = Enumerable.Empty<DataRow>();
                DataTable? sourceTable = null;

                if (dtFlowThrough != null && dtFlowThrough.Rows.Count > 0)
                {
                    flowRows = dtFlowThrough.AsEnumerable().Where(r => (r["S13DSIPNO"]?.ToString() ?? "").Trim() == orderNo);
                    sourceTable = dtFlowThrough;
                }
                else if (dt.Columns.Contains("S13_DSIPNO"))
                {
                    // Extract from main group where S13_STAT is 1
                    flowRows = group.Where(r => r.Table.Columns.Contains("S13_STAT") && r["S13_STAT"]?.ToString() == "1");
                    sourceTable = dt;
                }

                if (flowRows.Any())
                {
                    StringBuilder sbFlow = new StringBuilder();
                    // Match Postman structure: InboundFlowThroughList with ax: namespace and xmlns declarations
                    sbFlow.Append("<InboundFlowThroughList xmlns:ax=\"http://axatawms\" xmlns:i=\"http://www.w3.org/2001/XMLSchema-instance\">");
                    
                    // We might have multiple lines for the same order, but we only need unique FlowThrough references?
                    // Usually yes, but we'll follow the distinct logic on S13_BNUM/S13BNUM
                    var uniqueFlowRows = flowRows.GroupBy(r => (r.Table.Columns.Contains("S13_BNUM") ? r["S13_BNUM"] : r["S13BNUM"])?.ToString() ?? Guid.NewGuid().ToString())
                                               .Select(g => g.First());

                    foreach (var fRow in uniqueFlowRows)
                    {
                        // Use ax: prefix for ENT013 element
                        sbFlow.Append("<ax:ENT013_MST_DSIP_REF>");
                        foreach (string fField in FlowThroughFieldsOrdered)
                        {
                            // Try XML tag name (S13SKOD) or Underscored name (S13_SKOD)
                            string underscored = fField.Length > 3 ? fField.Insert(3, "_") : fField;
                            object? fVal = null;
                            
                            if (sourceTable.Columns.Contains(fField)) fVal = fRow[fField];
                            else if (sourceTable.Columns.Contains(underscored)) fVal = fRow[underscored];
                            
                            // Fallbacks for missing required fields in SP
                            if (fVal == null || fVal == DBNull.Value)
                            {
                                if (fField == "S13KTIP") fVal = "0";
                                else if (fField == "S13ITAR") fVal = masterRow["S00ITAR"];
                                else if (fField == "S13IZMN") fVal = masterRow["S00IZMN"];
                            }

                            // CRITICAL FIX: Based on working Postman XML, only SOME fields have ax: prefix
                            // Fields WITH ax: prefix: S13SKOD, S13HKOD, S13BNUM, S13DSIPNO, S13KTIP, ERP_ID
                            // Fields WITHOUT ax: prefix: S13ITAR, S13IZMN
                            string prefix = (fField == "S13ITAR" || fField == "S13IZMN") ? null : "ax";
                            sbFlow.Append(FormatXmlNodeSmart(fField, fVal, prefix));
                        }
                        sbFlow.Append("</ax:ENT013_MST_DSIP_REF>");
                    }
                    sbFlow.Append("</InboundFlowThroughList>");
                    flowThroughXml = sbFlow.ToString();
                }
                else 
                {
                     // Explicitly log into the result if needed or handled in IntegrationManager
                }

                result[orderNo] = new OutboundOrderResult { 
                    OrderXml = orderXml, 
                    FlowThroughXml = flowThroughXml 
                };
            }

            return result;
        }

        private string FormatXmlNodeSmart(string nodeName, object? value, string prefix = null)
        {
            string pfx = string.IsNullOrEmpty(prefix) ? "" : prefix + ":";

            // Rule 1: If value is hard null (DBNull or null), use xsi:nil="true"
            if (value == null || value == DBNull.Value)
            {
                return $"<{pfx}{nodeName} xsi:nil=\"true\" />";
            }
            
            string stringVal = value.ToString();
            
            // Rule 2: If value is Empty String, use simplified tag <Tag /> (No nil)
            if (string.IsNullOrEmpty(stringVal))
            {
                 return $"<{pfx}{nodeName} />";
            }

            // Normal value
            return $"<{pfx}{nodeName}>{System.Security.SecurityElement.Escape(stringVal)}</{pfx}{nodeName}>";
        }

        public void EnsureLogTableExists()
        {
            string sql = @"
                -- Tablo yoksa oluştur
                IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[zt_Ulus_Error_Logs]') AND type in (N'U'))
                BEGIN
                    CREATE TABLE [zt_Ulus_Error_Logs] (
                        ID INT IDENTITY(1,1) PRIMARY KEY,
                        LogDate DATETIME DEFAULT GETDATE(),
                        OperationID NVARCHAR(50),
                        Order_Code NVARCHAR(50),
                        RawMessage NVARCHAR(MAX),
                        ItemCode NVARCHAR(100),
                        ItemDescription NVARCHAR(255),
                        RequiredQty DECIMAL(18,2),
                        ConstraintMessage NVARCHAR(500),
                        OccurrenceCount INT NOT NULL DEFAULT 1,
                        IsResolved BIT DEFAULT 0,
                        ResolutionNote NVARCHAR(MAX)
                    )
                END
                ELSE
                BEGIN
                    -- Tablo zaten varsa ve OccurrenceCount kolonu yoksa ekle (migration)
                    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[zt_Ulus_Error_Logs]') AND name = 'OccurrenceCount')
                    BEGIN
                        ALTER TABLE [zt_Ulus_Error_Logs] ADD OccurrenceCount INT NOT NULL DEFAULT 1
                    END
                END";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                try
                {
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
                catch (Exception ex)
                {
                    Logger.Log($"SQL Error in EnsureLogTableExists: {ex.Message}", Logger.LogType.Error);
                }
            }
        }

        public void LogNebimErrorToDb(string opId, string orderCode, string rawMessage)
        {
            if (string.IsNullOrEmpty(rawMessage)) return;

            // Split by && if multiple errors are joined
            var errorSegments = rawMessage.Split(new[] { "&&" }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var segment in errorSegments)
            {
                string itemCode = "";
                string itemDesc = "";
                decimal reqQty = 0;
                string constraintMsg = "";

                try
                {
                    string trimmedSegment = segment.Trim();
                    if (trimmedSegment.StartsWith("{") || trimmedSegment.StartsWith("["))
                    {
                        using (JsonDocument doc = JsonDocument.Parse(trimmedSegment))
                        {
                            JsonElement root = doc.RootElement;
                            
                            // Extract basic message as constraint message
                            if (root.TryGetProperty("Message", out JsonElement msgEl))
                                constraintMsg = msgEl.GetString() ?? "";

                            // Parse ItemInfo if nested
                            if (root.TryGetProperty("ItemInfo", out JsonElement itemInfoEl))
                            {
                                string itemInfoJson = itemInfoEl.GetString() ?? "";
                                if (!string.IsNullOrEmpty(itemInfoJson))
                                {
                                    using (JsonDocument itemDoc = JsonDocument.Parse(itemInfoJson))
                                    {
                                        JsonElement itemRoot = itemDoc.RootElement;
                                        if (itemRoot.TryGetProperty("ItemCode", out JsonElement codeEl))
                                            itemCode = codeEl.GetString() ?? "";
                                        
                                        if (itemRoot.TryGetProperty("Qty1", out JsonElement qtyEl))
                                        {
                                            if (qtyEl.ValueKind == JsonValueKind.Number)
                                                reqQty = qtyEl.GetDecimal();
                                            else if (qtyEl.ValueKind == JsonValueKind.String && decimal.TryParse(qtyEl.GetString(), out decimal d))
                                                reqQty = d;
                                        }
                                        
                                        // Sometimes description is in ModelDescription or similar
                                        if (itemRoot.TryGetProperty("ItemDescription", out JsonElement descEl))
                                            itemDesc = descEl.GetString() ?? "";
                                        else if (itemRoot.TryGetProperty("ModelDescription", out JsonElement mDescEl))
                                            itemDesc = mDescEl.GetString() ?? "";
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        // Not JSON, just plain text
                        constraintMsg = segment;
                    }
                }
                catch (Exception ex)
                {
                    // If JSON parsing fails for a segment, we still log the raw segment but with empty detail fields
                    Logger.Log($"Error parsing Nebim JSON segment: {ex.Message}", Logger.LogType.Debug);
                    if (string.IsNullOrEmpty(constraintMsg)) constraintMsg = segment; 
                }

                // Duplicate check: Aynı hata (OperationID + Order_Code + ConstraintMessage) zaten
                // tabloda çözümlenmemişse (IsResolved=0) tekrar INSERT etme;
                // sadece en güncel satırın LogDate + OccurrenceCount'ını artır, fazla kopyaları sil.
                string checkAndUpsertSql = @"
                    DECLARE @canonicalId INT = NULL;

                    SELECT @canonicalId = MAX(ID)
                    FROM   zt_Ulus_Error_Logs
                    WHERE  OperationID       = @opId
                      AND  Order_Code        = @orderCode
                      AND  ConstraintMessage = @constraintMsg
                      AND  IsResolved        = 0;

                    IF @canonicalId IS NOT NULL
                    BEGIN
                        -- Eski duplicate satırları sil (en güncel ID hariç)
                        DELETE FROM zt_Ulus_Error_Logs
                        WHERE  OperationID       = @opId
                          AND  Order_Code        = @orderCode
                          AND  ConstraintMessage = @constraintMsg
                          AND  IsResolved        = 0
                          AND  ID               <> @canonicalId;

                        -- Sadece kalan tek satırı güncelle
                        UPDATE zt_Ulus_Error_Logs
                        SET    LogDate         = GETDATE(),
                               OccurrenceCount = OccurrenceCount + 1
                        WHERE  ID = @canonicalId;
                    END
                    ELSE
                    BEGIN
                        INSERT INTO zt_Ulus_Error_Logs 
                        (OperationID, Order_Code, RawMessage, ItemCode, ItemDescription, RequiredQty, ConstraintMessage, OccurrenceCount)
                        VALUES (@opId, @orderCode, @raw, @itemCode, @itemDesc, @reqQty, @constraintMsg, 1)
                    END";

                using (SqlConnection conn = new SqlConnection(GetConnectionString()))
                using (SqlCommand cmd = new SqlCommand(checkAndUpsertSql, conn))
                {
                    cmd.Parameters.AddWithValue("@opId",           opId);
                    cmd.Parameters.AddWithValue("@orderCode",      orderCode);
                    cmd.Parameters.AddWithValue("@raw",            segment);
                    cmd.Parameters.AddWithValue("@itemCode",       itemCode);
                    cmd.Parameters.AddWithValue("@itemDesc",       itemDesc);
                    cmd.Parameters.AddWithValue("@reqQty",         reqQty);
                    cmd.Parameters.AddWithValue("@constraintMsg",  string.IsNullOrEmpty(constraintMsg) ? segment.Trim() : constraintMsg);

                    try
                    {
                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                    catch (Exception ex)
                    {
                        Logger.Log($"SQL Error in LogNebimErrorToDb: {ex.Message}", Logger.LogType.Error);
                    }
                }
            }
        }
    }
}
