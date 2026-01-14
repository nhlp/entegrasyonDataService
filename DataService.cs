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
        // Master fields (ENT013_MST) - in WSDL schema order
        private static readonly string[] InboundMasterFieldsOrdered = new string[]
        {
            "S13SKOD", "S13HKOD", "S13BNUM", "S13SIPT", "S13TEST", "S13AKOD", "S13EHKD",
            "S13REFN", "S13FIRM", "S13MALIK", "S13SSIP", "S13IRSN", "S13IRST", "S13PLKA",
            "S13SOFOR", "S13TEL1", "S13TEL2", "S13SIST", "S13NOT1", "S13NOT2", "S13NOT3",
            "S13KTIP", "S13ITAR", "S13IZMN", "ERP_ID", "S13SFIRM", "S13STAT", "S13RCVDATE"
        };

        // Detail fields (ENT013) - in WSDL schema order
        private static readonly string[] InboundDetailFieldsOrdered = new string[]
        {
            "S13SKOD", "S13HKOD", "S13BNUM", "S13KALN", "S13AKOD", "S13SIPT", "S13TEST",
            "S13SKU", "S13LOT", "S13LOT2", "S13LOT3", "S13FIRM", "S13MIKT", "S13SIM",
            "S13TMIK", "S13OSMIK", "S13KTIP", "S13ITAR", "S13IZMN", "S13TMTR", "S13TMZM",
            "S13UYER", "S13TESS", "S13MAKK", "S13MALIK", "S13IRSN", "S13IRST", "S13RAFOM",
            "S13REFT", "ERP_ID", "S13NOT1", "S13NOT2", "S13ISRESERVED", "S13STAT", "S13RCVDATE"
        };

        public string GetInboundOrderXml(int lastNDays, string warehouseCodes)
        {
             var dt = ExecuteQuery("qry_GoodsInForUlustrans", new Dictionary<string, object> { 
                { "@LastNDay", lastNDays },
                { "@WarehouseCodes", warehouseCodes }
            });

            if (dt.Rows.Count == 0) return "";

            // Grouping logic based on S13BNUM (Order No)
            var groups = dt.AsEnumerable().GroupBy(r => r["S13BNUM"]);
            var sb = new StringBuilder();

            // Namespaces
            // InboundOrderV1 -> Axata (tag)
            // ENT013_MST -> Inbounds
            // Fields -> Models
            string nsDef = " xmlns:inb=\"http://schemas.datacontract.org/2004/07/WMSServiceCore.Models.Inbounds\" xmlns:mod=\"http://schemas.datacontract.org/2004/07/WMSServiceCore.Models\"";

            foreach (var group in groups)
            {
                DataRow masterRow = group.First();

                // Wrap in InboundOrderV1 (Axata namespace, assumed axat prefix from envelope or local inheritance, but we use axat prefix here)
                // Note: DataService relies on SoapClient to provide valid envelope namespaces, but for specific inner types we should declare them or use prefixes if defined in envelope.
                // To be safe and self-contained, we define inb and mod here. axat is expected from envelope.
                sb.Append($"<axat:InboundOrderV1{nsDef}>");

                // Master Record in Inbounds namespace
                sb.Append("<inb:ENT013_MST>");
                foreach (string fieldName in InboundMasterFieldsOrdered)
                {
                    if (dt.Columns.Contains(fieldName))
                    {
                        // Fields in Models namespace
                        sb.Append(FormatXmlNode(fieldName, masterRow[fieldName], "mod"));
                    }
                    else
                    {
                        // Field not in SP result - output as nil
                        sb.Append($"<mod:{fieldName} xsi:nil=\"true\" />");
                    }
                }
                sb.Append("</inb:ENT013_MST>");

                // Detail List in Inbounds namespace
                sb.Append("<inb:ENT013_List>");
                foreach (DataRow row in group)
                {
                    // ENT013 Item in Models namespace
                    sb.Append("<mod:ENT013>");
                    foreach (string fieldName in InboundDetailFieldsOrdered)
                    {
                        if (dt.Columns.Contains(fieldName))
                        {
                            sb.Append(FormatXmlNode(fieldName, row[fieldName], "mod"));
                        }
                        else
                        {
                            sb.Append($"<mod:{fieldName} xsi:nil=\"true\" />");
                        }
                    }
                    sb.Append("</mod:ENT013>");
                }
                sb.Append("</inb:ENT013_List>");
                
                sb.Append("</axat:InboundOrderV1>");
            }
            
            return sb.ToString();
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

        // Complex: Outbound Order (Group by S00TESN)
        public string GetOutboundOrderXml(int lastNDays, string warehouseCodes)
        {
            DataTable dt = ExecuteQuery("qry_GoodsOutForUlustrans", new Dictionary<string, object> { 
                { "@LastNDay", lastNDays },
                { "@WarehouseCodes", warehouseCodes }
            });

            if (dt.Rows.Count == 0) return "";

            // Key: S00TESN
            var groups = dt.AsEnumerable().GroupBy(r => r["S00TESN"]);
            StringBuilder sb = new StringBuilder();

            foreach (var group in groups)
            {
                DataRow masterRow = group.First();
                
                // Root Element for the Order
                // Using No Prefix as per User provided working sample, but ensuring xsi/xsd definitions if needed.
                // However, they will be inherited if defined in Envelope, or we can add them here to be safe.
                // The User sample has them on OutboundOrderV1.
                sb.Append("<OutboundOrderV1 xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\">");

                // --- ENT000 (Master) ---
                sb.Append("<ENT000>"); 
                foreach (DataColumn col in dt.Columns)
                {
                    // Filter: S00 prefix or ERP_ID
                    if (col.ColumnName.StartsWith("S00") || col.ColumnName == "ERP_ID")
                    {
                        sb.Append(FormatXmlNode(col.ColumnName, masterRow[col]));
                    }
                }
                sb.Append("</ENT000>");

                // --- ENT001_List (Details) ---
                sb.Append("<ENT001_List>");
                foreach (DataRow row in group)
                {
                    sb.Append("<ENT001>"); 
                    foreach (DataColumn col in dt.Columns)
                    {
                        // Filter: S01 prefix or ERP_ID
                        if (col.ColumnName.StartsWith("S01") || col.ColumnName == "ERP_ID")
                        {
                            sb.Append(FormatXmlNode(col.ColumnName, row[col]));
                        }
                    }
                    sb.Append("</ENT001>");
                }
                sb.Append("</ENT001_List>");

                sb.Append("</OutboundOrderV1>");
            }

            return sb.ToString();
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
