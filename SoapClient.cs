using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using NebimToUlustransIntegrator.Properties;
using System.IO;
using System.IO.Compression;
using System.Data; // Added for DataTable
using System.Security; // Added for SecurityElement

namespace NebimToUlustransIntegrator
{
    public class SoapClient
    {
        private readonly HttpClient _client;
        public SoapClient()
        {
            _client = new HttpClient();
            _client.Timeout = TimeSpan.FromSeconds(300); // 5 dakika - büyük veri setleri için yeterli süre
        }

        // Exact pattern logic as requested by User
        public string ConstructSoapXml(string methodName, string tableName, System.Data.DataTable data)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            // 1. Header & Namespaces
            // Updated namespaces as per WSDL requirements + preserving sku/axat
            sb.Append("<soapenv:Envelope xmlns:soapenv=\"http://schemas.xmlsoap.org/soap/envelope/\" ");
            sb.Append("xmlns:tem=\"http://tempuri.org/\" ");
            sb.Append("xmlns:axat=\"http://axatawms\" ");
            sb.Append("xmlns:mod=\"http://schemas.datacontract.org/2004/07/WMSServiceCore.Models\" "); 
            sb.Append("xmlns:inb=\"http://schemas.datacontract.org/2004/07/WMSServiceCore.Models.Inbounds\" ");
            sb.Append("xmlns:out=\"http://schemas.datacontract.org/2004/07/WMSServiceCore.Models.Outbound\" ");
            sb.Append("xmlns:sku=\"http://schemas.datacontract.org/2004/07/WMSServiceCore.Models.SKUMaster\" "); 
            sb.Append("xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">");
            sb.Append("<soapenv:Header/>");
            sb.Append("<soapenv:Body>");

            // 2. Auth (Bare Style - Direct Child of Body)
            sb.Append($"<tem:username>{ConfigManager.Instance.ApiUsername}</tem:username>");
            sb.Append($"<tem:password>{ConfigManager.Instance.ApiPassword}</tem:password>");

            // 3. Payload Construction based on Method
            string listWrapper = "";
            string itemWrapper = "";
            string innerTable = tableName; // Default
            
            // Map Method to Schema Wrappers
            switch (methodName)
            {
                case "addFirmMaster":
                    listWrapper = "axat:FirmMasterList";
                    itemWrapper = "wms:FirmMaster";
                    innerTable = "wms:ENT002"; 
                    break;
                case "addFirmAddress":
                    listWrapper = "axat:FirmAddressList";
                    itemWrapper = "mod:FirmAddress";
                    innerTable = "mod:ENT002_ADR";
                    break;
                case "addSKUMaster":
                    listWrapper = "axat:SKUMasterList";
                    itemWrapper = "sku:SKUMaster";
                    innerTable = "sku:ENT004";
                    break;
                case "addSKUBarcode":
                    listWrapper = "axat:ENT003_List";
                    itemWrapper = "";
                    innerTable = "bare:ENT003";
                    break;
                case "addSKUProp":
                    listWrapper = "axat:ENT004_PROP_List";
                    itemWrapper = "";
                    innerTable = "sku:ENT004_PROP";
                    break;
                case "addSKUProductTree":
                    listWrapper = "axat:ENT022_List";
                    itemWrapper = "";
                    innerTable = "sku:ENT022";
                    break;
                default:
                    // Fallback to wrapper logic if unknown
                    sb.Append($"<axat:{methodName}>");
                    listWrapper = ""; 
                    break;
            }

            if (!string.IsNullOrEmpty(listWrapper))
            {
                sb.Append($"<{listWrapper}>");
            }

            // 4. Data Rows
            foreach (System.Data.DataRow row in data.Rows)
            {
                // Add namespace declaration for wms: prefix on parent element (like InboundOrder pattern)
                if (!string.IsNullOrEmpty(itemWrapper))
                {
                    if (methodName == "addFirmMaster")
                    {
                        sb.Append($"<{itemWrapper} xmlns:wms=\"http://schemas.datacontract.org/2004/07/WMSServiceCore.Models\">");
                    }
                    else
                    {
                        sb.Append($"<{itemWrapper}>");
                    }
                }
                
                // Ensure Inner Table Prefix
                string tableTag = innerTable;
                if (innerTable.StartsWith("bare:"))
                {
                    tableTag = innerTable.Substring(5);
                }
                else if (!innerTable.Contains(":"))
                {
                    tableTag = "axat:" + innerTable;
                }
                
                sb.Append($"<{tableTag}>");
        
                // Special handling for FirmMaster (ENT002) - Filter and Order columns
                if (methodName == "addFirmMaster")
                {
                    // Define column order and exclusions for ENT002
                    string[] orderedColumns = new string[] 
                    {
                        "S02SKOD", "S02BAYK", "S02BAYT", "S02MGRP", "S02MUSK", "S02MUSA",
                        "S02ADR1", "S02ADR2", /* S02ADR3 excluded */ 
                        "S02PKOD", "S02UKOD", "S02IKOD", 
                        "S02VERD", "S02VERN", /* S02TEL1, S02TEL2 excluded */
                        "S02IPTK", "S02EIEN", "S02EMAIL", 
                        "S02ITAR", "S02IZMN", "S02ILCK", 
                        "S02ENT1", "S02ENT2"
                    };
                    
                    foreach (string colName in orderedColumns)
                    {
                        if (!data.Columns.Contains(colName)) continue;
                        
                        var value = System.Security.SecurityElement.Escape(row[colName].ToString() ?? "");
                        
                        if (string.IsNullOrEmpty(value))
                        {
                            sb.Append($"<{colName} xsi:nil=\"true\" />");
                        }
                        else
                        {
                            sb.Append($"<{colName}>{value}</{colName}>");
                        }
                    }
                }
                else
                {
                    // Default behavior for other tables
                    foreach (System.Data.DataColumn col in data.Columns)
                    {
                        // Fields are BARE (Unqualified)
                        var value = System.Security.SecurityElement.Escape(row[col].ToString() ?? "");
                        
                        if (string.IsNullOrEmpty(value))
                        {
                            // Send xsi:nil="true" for empty fields instead of empty tag
                            // This prevents validation errors for non-string types and matches user payload
                            sb.Append($"<{col.ColumnName} xsi:nil=\"true\" />");
                        }
                        else
                        {
                            sb.Append($"<{col.ColumnName}>{value}</{col.ColumnName}>");
                        }
                    }
                }

                sb.Append($"</{tableTag}>"); // Close Inner
                
                if (!string.IsNullOrEmpty(itemWrapper)) sb.Append($"</{itemWrapper}>");
            }

            if (!string.IsNullOrEmpty(listWrapper))
            {
                sb.Append($"</{listWrapper}>");
            }
            else if (methodName != "addFirmMaster" && methodName != "addFirmAddress" && methodName != "addSKUMaster" && methodName != "addSKUBarcode" && methodName != "addSKUProp") 
            {
                 sb.Append($"</axat:{methodName}>");
            }

            sb.Append("</soapenv:Body>");
            sb.Append("</soapenv:Envelope>");

            return sb.ToString();
        }

        public async Task<string> SendSoapRequestAsync(string methodName, string tableName, System.Data.DataTable data, bool useExtService = false)
        {
            string url = useExtService ? ConfigManager.Instance.ApiUrlExt : ConfigManager.Instance.ApiUrl;
            
            // Run ConstructSoapXml on background thread to avoid UI freeze with large datasets
            string envelope = await Task.Run(() => ConstructSoapXml(methodName, tableName, data));
            
            return await PostEnvelopeAsync(url, methodName, envelope, useExtService);
        }

        public async Task<string> UpdateStatusAsync(string tableName, string idField, List<string> idValues, string statusField, string statusValue = "1")
        {
            if (idValues == null || idValues.Count == 0) return null;

            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.Append("<soapenv:Envelope xmlns:soapenv=\"http://schemas.xmlsoap.org/soap/envelope/\" xmlns:tem=\"http://tempuri.org/\" xmlns:axat=\"http://axatawms\">");
            sb.Append("<soapenv:Header/>");
            sb.Append("<soapenv:Body>");
            
            // Credentials as direct children of Body (Bare style)
            sb.Append($"<tem:username>{ConfigManager.Instance.ApiUsername}</tem:username>");
            sb.Append($"<tem:password>{ConfigManager.Instance.ApiPassword}</tem:password>");
            
            // Table object with axat prefix
            sb.Append("<axat:Table>");
            sb.Append($"<TableName>{tableName}</TableName>");
            sb.Append($"<UpdateField>{statusField}</UpdateField>");
            sb.Append($"<UpdateValue>{statusValue}</UpdateValue>");
            sb.Append($"<IDField>{idField}</IDField>");
            sb.Append("<IDValues>");
            foreach (var val in idValues.Distinct())
            {
                if (!string.IsNullOrEmpty(val))
                    sb.Append($"<IDValue>{val}</IDValue>");
            }
            sb.Append("</IDValues>");
            sb.Append("</axat:Table>");
            
            sb.Append("</soapenv:Body>");
            sb.Append("</soapenv:Envelope>");

            string envelope = sb.ToString();
            // Use the EXT URL
            return await PostEnvelopeAsync(ConfigManager.Instance.ApiUrlExt, "updIntegrationTable", envelope, true);
        }

        // Legacy/Direct XML overload for Order methods (InboundOrder, OutboundOrder)
        // Uses same pattern as DataTable methods - axat: namespace for the method
        public async Task<string> SendSoapRequestAsync(string methodName, string xmlPayload, string? flowThroughXml = null, bool useExtService = false)
        {
             string url = useExtService ? ConfigManager.Instance.ApiUrlExt : ConfigManager.Instance.ApiUrl;
             
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            
             if (methodName == "addInboundOrder")
             {
                 // Use wms: prefix as per reference image (left side)
                 // Add xsi back - required for xsi:nil="true" attributes
                 sb.Append("<soapenv:Envelope xmlns:soapenv=\"http://schemas.xmlsoap.org/soap/envelope/\" ");
                 sb.Append("xmlns:tem=\"http://tempuri.org/\" ");
                 sb.Append("xmlns:axat=\"http://axatawms\" ");
                 sb.Append("xmlns:wms=\"http://schemas.datacontract.org/2004/07/WMSServiceCore.Models.Inbounds\" ");
                 sb.Append("xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">");
                 sb.Append("<soapenv:Header/>");
                 sb.Append("<soapenv:Body>");
                 
                 sb.Append($"<tem:username>{ConfigManager.Instance.ApiUsername}</tem:username>");
                 sb.Append($"<tem:password>{ConfigManager.Instance.ApiPassword}</tem:password>");
                 
                 // Wrapper for the list
                 sb.Append("<axat:InboundOrderList>");
                 sb.Append(xmlPayload);
                 sb.Append("</axat:InboundOrderList>");
                 
                 sb.Append("</soapenv:Body>");
                 sb.Append("</soapenv:Envelope>");
             }
             else if (methodName == "addOutboundOrder")
             {
                 // Full namespaces for Outbound (keep existing format)
                 sb.Append("<soapenv:Envelope xmlns:soapenv=\"http://schemas.xmlsoap.org/soap/envelope/\" ");
                 sb.Append("xmlns:tem=\"http://tempuri.org/\" ");
                 sb.Append("xmlns:axat=\"http://axatawms\" ");
                 sb.Append("xmlns:wms=\"http://schemas.datacontract.org/2004/07/WMSServiceCore.Models.Outbound\" ");
                 sb.Append("xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">");
                 sb.Append("<soapenv:Header/>");
                 sb.Append("<soapenv:Body>");
                 
                 // Verified working structure via Test script
                 // Bare Body: Credentials -> List Wrapper -> Payload
                 sb.Append($"<tem:username>{ConfigManager.Instance.ApiUsername}</tem:username>");
                 sb.Append($"<tem:password>{ConfigManager.Instance.ApiPassword}</tem:password>");
                 
                 // Wrapper for the list
                // Wrapper for the list
                sb.Append("<axat:OutboundOrderList>");
                // Remove XML Declaration if present (since it's invalid inside SOAP Body)
                // User requires the declaration for file generation/preview, but we must strip it for transport
                string sanitizedPayload = xmlPayload.Replace("<?xml version=\"1.0\" encoding=\"utf-8\"?>", "").Trim();
                sb.Append(sanitizedPayload);
                sb.Append("</axat:OutboundOrderList>");
                 
                 sb.Append("</soapenv:Body>");
                 sb.Append("</soapenv:Envelope>");
             }
             else if (methodName == "getInboundATFList" || methodName == "getOutBoundDeliveryList")
             {
                 // Minimal namespaces for GET operations
                 sb.Append("<soapenv:Envelope xmlns:soapenv=\"http://schemas.xmlsoap.org/soap/envelope/\" ");
                 sb.Append("xmlns:tem=\"http://tempuri.org/\" ");
                 sb.Append("xmlns:axat=\"http://axatawms\" ");
                 sb.Append("xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">");
                 sb.Append("<soapenv:Header/>");
                 sb.Append("<soapenv:Body>");
                 
                 // Bare Structure (Validated for GET operations)
                 sb.Append($"<tem:username>{ConfigManager.Instance.ApiUsername}</tem:username>");
                 sb.Append($"<tem:password>{ConfigManager.Instance.ApiPassword}</tem:password>");
                 sb.Append(xmlPayload);
                 
                 sb.Append("</soapenv:Body>");
                 sb.Append("</soapenv:Envelope>");
             }
             else if (methodName == "addInboundFlowThrough")
             {
                 // DIAGNOSTIC: Check if credentials are actually populated
                 string username = ConfigManager.Instance.ApiUsername;
                 string password = ConfigManager.Instance.ApiPassword;
                 
                 if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                 {
                     Logger.Log($"ERROR: FlowThrough credentials are NULL or EMPTY! Username: [{username ?? "NULL"}], Password: [{(password == null ? "NULL" : password.Length == 0 ? "EMPTY" : "***SET***")}]", Logger.LogType.Error);
                 }
                 else
                 {
                     Logger.Log($"FlowThrough credentials check: Username=[{username}] (length:{username.Length}), Password=****** (length:{password.Length})", Logger.LogType.Info);
                 }
                 
                 // FlowThrough uses very specific namespace structure (verified in Postman)
                 sb.Append("<soapenv:Envelope xmlns:soapenv=\"http://schemas.xmlsoap.org/soap/envelope/\">");
                 sb.Append("<soapenv:Header/>");
                 sb.Append("<soapenv:Body>");
                 
                 // Method wrapper with default namespace
                 sb.Append("<addInboundFlowThrough xmlns=\"http://tempuri.org/\">");
                 // Credentials without prefix - XML escape to handle special characters
                 sb.Append($"<username>{System.Security.SecurityElement.Escape(username)}</username>");
                 sb.Append($"<password>{System.Security.SecurityElement.Escape(password)}</password>");
                 // Payload - xmlPayload should contain InboundFlowThroughList with proper namespaces
                 sb.Append(xmlPayload);
                 sb.Append("</addInboundFlowThrough>");
                 
                 sb.Append("</soapenv:Body>");
                 sb.Append("</soapenv:Envelope>");
             }
             else
             {
                 // Default Fallback - full namespaces
                 sb.Append("<soapenv:Envelope xmlns:soapenv=\"http://schemas.xmlsoap.org/soap/envelope/\" ");
                 sb.Append("xmlns:tem=\"http://tempuri.org/\" ");
                 sb.Append("xmlns:axat=\"http://axatawms\" ");
                 sb.Append("xmlns:mod=\"http://schemas.datacontract.org/2004/07/WMSServiceCore.Models\" "); 
                 sb.Append("xmlns:inb=\"http://schemas.datacontract.org/2004/07/WMSServiceCore.Models.Inbounds\" ");
                 sb.Append("xmlns:out=\"http://schemas.datacontract.org/2004/07/WMSServiceCore.Models.Outbound\" ");
                 sb.Append("xmlns:sku=\"http://schemas.datacontract.org/2004/07/WMSServiceCore.Models.SKUMaster\" "); 
                 sb.Append("xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">");
                 sb.Append("<soapenv:Header/>");
                 sb.Append("<soapenv:Body>");
                 
                 // Default Fallback
                 sb.Append($"<axat:{methodName}>");
                 sb.Append($"<tem:username>{ConfigManager.Instance.ApiUsername}</tem:username>");
                 sb.Append($"<tem:password>{ConfigManager.Instance.ApiPassword}</tem:password>");
                 sb.Append(xmlPayload);
                 sb.Append($"</axat:{methodName}>");
                 
                 sb.Append("</soapenv:Body>");
                 sb.Append("</soapenv:Envelope>");
             }
             
             string envelope = sb.ToString();
             return await PostEnvelopeAsync(url, methodName, envelope, useExtService);
        }

         private async Task<string> PostEnvelopeAsync(string url, string methodName, string envelope, bool isExt = false)
        {
            if (url.Contains("?")) url = url.Split('?')[0];
            
            // Conditional verbose XML logging (controlled by config)
            if (ConfigManager.Instance.EnableVerboseXmlLog)
            {
                string debugEnvelope = envelope.Replace(ConfigManager.Instance.ApiPassword, "*****");
                Logger.Log($"SOAP Envelope for {methodName} (Ext={isExt}):\n{debugEnvelope}", Logger.LogType.XmlPreview);
                try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "last_soap_request.xml"), envelope); } catch {}
            }
            else
            {
                Logger.Log($"SOAP Request for {methodName} (Ext={isExt}): {envelope.Length:N0} chars", Logger.LogType.Info);
            }

            try
            {
                var content = new StringContent(envelope, Encoding.UTF8, "text/xml");
                // Explicitly set the media type to ensure charset=utf-8 is correctly placed
                content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/xml") { CharSet = "utf-8" };
                
                // Determine Action Prefix (EXT service uses IAxataServicePoolEXT)
                string actionPrefix = isExt ? "IAxataServicePoolEXT" : "IAxataServicePool";
                string soapActionValue = $"\"http://tempuri.org/{actionPrefix}/{methodName}\"";
                content.Headers.Add("SOAPAction", soapActionValue);
                
                HttpResponseMessage response = await _client.PostAsync(url, content);
                string responseString = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    var sbErr = new StringBuilder();
                    sbErr.AppendLine($"--- HTTP ERROR DETAYI ({response.StatusCode}) ---");
                    sbErr.AppendLine($"URL: {url}");
                    sbErr.AppendLine($"Method: {methodName}");
                    sbErr.AppendLine($"Reason: {response.ReasonPhrase}");
                    sbErr.AppendLine($"SOAPAction Header: {soapActionValue}");
                    sbErr.AppendLine($"Content-Type: {content.Headers.ContentType}");
                    sbErr.AppendLine($"Response Body: {responseString}");
                    
                    // Log the request body too on failure (mask password)
                    string maskedEnvelope = envelope.Replace(ConfigManager.Instance.ApiPassword, "*****");
                    sbErr.AppendLine($"Request Body (Masked): {maskedEnvelope}");
                    
                    Logger.Log(sbErr.ToString(), Logger.LogType.Error);
                    throw new Exception($"HTTP Error {response.StatusCode}: {response.ReasonPhrase}");
                }

                if (responseString.Contains("Fault", StringComparison.OrdinalIgnoreCase) || 
                    responseString.Contains("Exception", StringComparison.OrdinalIgnoreCase) ||
                    responseString.Contains("Error", StringComparison.OrdinalIgnoreCase))
                {
                     if (responseString.Contains("<faultcode>"))
                         throw new Exception($"SOAP Fault: {responseString}");
                }

                return responseString;
            }
            catch (Exception ex)
            {
                Logger.Log($"Error sending SOAP request to {methodName}: {ex.Message}", Logger.LogType.Error);
                throw;
            }
        }
    }
}
