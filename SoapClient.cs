using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using NebimToUlustransIntegrator.Properties;
using System.IO;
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
        }

        // Exact pattern logic as requested by User
        public string ConstructSoapXml(string methodName, string tableName, System.Data.DataTable data)
        {
            var sb = new StringBuilder();
            // 1. Header & Namespaces
            // Added xmlns:sku for SKUMaster and xmlns:xsi for nil attributes
            sb.Append("<soapenv:Envelope xmlns:soapenv=\"http://schemas.xmlsoap.org/soap/envelope/\" xmlns:tem=\"http://tempuri.org/\" xmlns:axat=\"http://axatawms\" xmlns:mod=\"http://schemas.datacontract.org/2004/07/WMSServiceCore.Models\" xmlns:sku=\"http://schemas.datacontract.org/2004/07/WMSServiceCore.Models.SKUMaster\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">");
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
                    itemWrapper = "mod:FirmMaster";
                    innerTable = "mod:ENT002"; 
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
                    listWrapper = "axat:ENT004PL_List";
                    itemWrapper = "";
                    innerTable = "sku:ENT004PL";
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
                if (!string.IsNullOrEmpty(itemWrapper)) sb.Append($"<{itemWrapper}>");
                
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
            string envelope = ConstructSoapXml(methodName, tableName, data);
            
            return await PostEnvelopeAsync(url, methodName, envelope);
        }

        // Legacy/Direct XML overload for Order methods (InboundOrder, OutboundOrder)
        // Uses same pattern as DataTable methods - axat: namespace for the method
        public async Task<string> SendSoapRequestAsync(string methodName, string xmlPayload, bool useExtService = false)
        {
             string url = useExtService ? ConfigManager.Instance.ApiUrlExt : ConfigManager.Instance.ApiUrl;
             
             var sb = new StringBuilder();
             sb.Append("<soapenv:Envelope xmlns:soapenv=\"http://schemas.xmlsoap.org/soap/envelope/\" xmlns:tem=\"http://tempuri.org/\" xmlns:axat=\"http://axatawms\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\">");
             sb.Append("<soapenv:Header/>");
             sb.Append("<soapenv:Body>");
             
             if (methodName == "addInboundOrder")
             {
                 // Bare Body Structure for InboundOrder (Validated V14)
                 sb.Append($"<tem:username>{ConfigManager.Instance.ApiUsername}</tem:username>");
                 sb.Append($"<tem:password>{ConfigManager.Instance.ApiPassword}</tem:password>");
                 
                 // Wrapper for the list
                 sb.Append("<axat:InboundOrderList>");
                 sb.Append(xmlPayload);
                 sb.Append("</axat:InboundOrderList>");
             }
             else if (methodName == "addOutboundOrder")
             {
                 // Verified working structure via Test script
                 // Bare Body: Credentials -> List Wrapper -> Payload
                 sb.Append($"<tem:username>{ConfigManager.Instance.ApiUsername}</tem:username>");
                 sb.Append($"<tem:password>{ConfigManager.Instance.ApiPassword}</tem:password>");
                 
                 // Wrapper for the list
                 sb.Append("<axat:OutboundOrderList>");
                 sb.Append(xmlPayload);
                 sb.Append("</axat:OutboundOrderList>");
             }
             else if (methodName == "getInboundATFList" || methodName == "getOutBoundDeliveryList")
             {
                 // Bare Structure (Validated)
                 sb.Append($"<tem:username>{ConfigManager.Instance.ApiUsername}</tem:username>");
                 sb.Append($"<tem:password>{ConfigManager.Instance.ApiPassword}</tem:password>");
                 sb.Append(xmlPayload);
             }
             else
             {
                 // Default Fallback
                 sb.Append($"<axat:{methodName}>");
                 sb.Append($"<tem:username>{ConfigManager.Instance.ApiUsername}</tem:username>");
                 sb.Append($"<tem:password>{ConfigManager.Instance.ApiPassword}</tem:password>");
                 sb.Append(xmlPayload);
                 sb.Append($"</axat:{methodName}>");
             }
             
             sb.Append("</soapenv:Body>");
             sb.Append("</soapenv:Envelope>");

             string envelope = sb.ToString();
             return await PostEnvelopeAsync(url, methodName, envelope);
        }

        private async Task<string> PostEnvelopeAsync(string url, string methodName, string envelope)
        {
            // Log the full envelope for debugging (mask password)
            string debugEnvelope = envelope.Replace(ConfigManager.Instance.ApiPassword, "*****");
            Logger.Log($"SOAP Envelope for {methodName}: {debugEnvelope}", Logger.LogType.Info);
            
            // Dump exact payload
            try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "last_soap_request.xml"), envelope); } catch {}

            try
            {
                var content = new StringContent(envelope, Encoding.UTF8, "text/xml");
                content.Headers.Add("SOAPAction", $"\"http://tempuri.org/IAxataServicePool/{methodName}\"");
                
                HttpResponseMessage response = await _client.PostAsync(url, content);
                string responseString = await response.Content.ReadAsStringAsync();

                if (responseString.Contains("Fault", StringComparison.OrdinalIgnoreCase) || 
                    responseString.Contains("Exception", StringComparison.OrdinalIgnoreCase) ||
                    responseString.Contains("Error", StringComparison.OrdinalIgnoreCase))
                {
                     // Allow clean validation failure if server returns explicit -1 or valid XML fault
                     // For now, logging it as exception if it looks like a hard fault
                     if (responseString.Contains("<faultcode>"))
                         throw new Exception($"SOAP Fault: {responseString}");
                }

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"HTTP Error {response.StatusCode}: {responseString}");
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
