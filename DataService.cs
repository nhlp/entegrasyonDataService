using System;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using NebimToUlustransIntegrator.Properties;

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
            "S13FIRM", "S13IRST", "S13KTIP", "S13ITAR", "S13IZMN", "ERP_ID", "S13STAT", "S13RCVDATE"
        };

        // Detail fields (ENT013) - matching provided XML sample
        private static readonly string[] InboundDetailFieldsOrdered = new string[]
        {
            "S13SKOD", "S13HKOD", "S13BNUM", "S13KALN", "S13AKOD", "S13SIPT", "S13TEST",
            "S13SKU", "S13LOT", "S13FIRM", "S13MIKT", "S13SIM", "S13TMIK", "S13OSMIK", 
            "S13KTIP", "S13ITAR", "S13IZMN", "S13TMTR", "S13TMZM", "S13IRST", "S13RAFOM",
            "S13REFT", "ERP_ID", "S13NOT1", "S13NOT2", "S13ISRESERVED", "S13STAT", "S13RCVDATE"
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
            var orderXmlDict = GetOutboundOrderXmlList(lastNDays, warehouseCodes);
            if (orderXmlDict.Count == 0) return "";
            
            // Concatenate all order XMLs for backward compatibility
            StringBuilder sb = new StringBuilder();
            foreach (var kvp in orderXmlDict)
            {
                sb.Append(kvp.Value);
            }
            return sb.ToString();
        }

        // NEW: Returns each order as separate XML in a Dictionary (Key: OrderNo, Value: XML)
        // This allows sending each order as a separate SOAP request
        public Dictionary<string, string> GetOutboundOrderXmlList(int lastNDays, string warehouseCodes)
        {
            var result = new Dictionary<string, string>();
            
            DataTable dt = ExecuteQuery("qry_GoodsOutForUlustrans", new Dictionary<string, object> { 
                { "@LastNDay", lastNDays },
                { "@WarehouseCodes", warehouseCodes }
            });

            if (dt.Rows.Count == 0) return result;

            // Key: S00TESN
            var groups = dt.AsEnumerable().GroupBy(r => r["S00TESN"]);

            // Definition of Strict Field Orders
            var headerFields = new List<string> { 
                "S00SKOD", "S00TESN", "S00DKAN", "S00SMUS", "S00TMUS", "S00FDRM", "S00SNOT", 
                "S00ACIN", 
                "S00ITAR", "S00IZMN", "S00IDOC", 
                "S00YUKN", 
                "S00HTP1", "S00HTP2", "S00CDAT", "S00STAT", "S00UDAT", 
                "S00PRIO", "ERP_ID", "S00CARGO", 
                "S00ISECOMM", "S00EC_ISKAPODEME", "S00EC_TUTAR", "S00EC_KARGOTESZMN", "S00EC_KARGOTESZMN2", "S00EC_ISGIFT"
            };

            var lineFields = new List<string> {
                "S01SKOD", "S01TESL", "S01KALN", "S01SKU", "S01LOTN", "S01MIKT", 
                "S01SIM", 
                "S01TMIK", 
                "S01MSTR", 
                "S01ITAR", "S01IZMN", "S01IDOC", "S01PRICE", "S01CDAT", "S01STAT", "S01UDAT", "ERP_ID", 
                "S01OSMIK", 
                "S01MYTR", "S01PICKSIM"
            };

            foreach (var group in groups)
            {
                StringBuilder sb = new StringBuilder();
                DataRow masterRow = group.First();
                string orderNo = masterRow["S00TESN"]?.ToString() ?? "UNKNOWN";
                
                // Inbound pattern'e göre: Tüm container'lar wms: prefix, field'lar bare
                sb.Append("<wms:OutboundOrderV1>"); 

                // Container: wms: prefix for ENT000
                sb.Append("<wms:ENT000>"); 
                
                foreach (var field in headerFields)
                {
                    if (field == "S00IZMN" || field == "S01IZMN") {
                        object val = dt.Columns.Contains(field) ? masterRow[field] : null;
                        string timeStr = val?.ToString()?.Replace(":", "") ?? "";
                        sb.Append(FormatXmlNodeSmart(field, timeStr, null)); // Field: no prefix
                    }
                    else {
                        object val = dt.Columns.Contains(field) ? masterRow[field] : null;

                        // FIX for "S00SKOD cannot be NULL"
                        if (field == "S00SKOD" && (val == null || val == DBNull.Value || string.IsNullOrEmpty(val.ToString())))
                        {
                            string companyCode = ConfigManager.Instance.CompanyCode;
                            val = !string.IsNullOrEmpty(companyCode) ? companyCode : "EF";
                        }

                        sb.Append(FormatXmlNodeSmart(field, val, null)); // Field: no prefix
                    }
                }
                

                sb.Append("</wms:ENT000>");

                // Container: wms: prefix for ENT001_List
                sb.Append("<wms:ENT001_List>");
                foreach (DataRow row in group)
                {
                    sb.Append("<ENT001>"); 
                    foreach (var field in lineFields)
                    {
                        object val = dt.Columns.Contains(field) ? row[field] : null;

                        // FIX for "S01SKOD cannot be NULL"
                        if (field == "S01SKOD" && (val == null || val == DBNull.Value || string.IsNullOrEmpty(val.ToString())))
                        {
                            string companyCode = ConfigManager.Instance.CompanyCode;
                            val = !string.IsNullOrEmpty(companyCode) ? companyCode : "EF";
                        }

                        sb.Append(FormatXmlNodeSmart(field, val, null)); // Field: no prefix
                    }
                    sb.Append("</ENT001>");
                }
                sb.Append("</wms:ENT001_List>");

                sb.Append("</wms:OutboundOrderV1>"); // Kapanış wms
                
                result[orderNo] = sb.ToString();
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

        public void SaveInboundATF(string irsNo, string sku, decimal qty, decimal orderQty, string atfNo, string orderNo, string lot, string status)
        {
             // Placeholder SP for importing Inbound ATF (GRN) to ERP
             // User Requirement: "S16SIPN ve S16SKU üzerinden eşleştirme yapıp, S16MIKT kadar irsaliye/giriş fişi oluşturmalısınız."
             // Assuming SP takes these parameters.
             var parameters = new Dictionary<string, object>
             {
                 { "@IRSNO", irsNo },
                 { "@SKU", sku },
                 { "@QTY", qty },
                 { "@ORDERQTY", orderQty },
                 { "@ATFNO", atfNo },
                 { "@ORDERNO", orderNo },
                 { "@LOT", lot },
                 { "@STATUS", status }
             };
             
             // Using ExecuteQuery but we might need ExecuteNonQuery if it's just an insert/update.
             // ExecuteQuery returns a DataTable, which is fine (result might be success/fail status).
             ExecuteQuery("sp_ImportInboundATF", parameters);
        }
    }
}
