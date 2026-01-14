using System;
using System.Threading.Tasks;

namespace NebimToUlustransIntegrator
{
    public static class DebugTools
    {
        public static async Task RunOutboundTestAsync()
        {
            var soap = new SoapClient();
            string xml = @"<OutboundOrderV1 xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance"" xmlns:xsd=""http://www.w3.org/2001/XMLSchema""><ENT000><S00SKOD>EF</S00SKOD><S00TESN>1-S-4-2</S00TESN><S00DKAN>01</S00DKAN><S00SMUS>12</S00SMUS><S00TMUS>12</S00TMUS><S00FDRM /><S00SNOT /><S00ACIN>FLO</S00ACIN><S00ITAR>20260106</S00ITAR><S00IZMN>142755</S00IZMN><S00IDOC /><S00YUKN xsi:nil=""true"" /><S00HTP1 /><S00HTP2>C87</S00HTP2><S00CDAT xsi:nil=""true"" /><S00STAT xsi:nil=""true"" /><S00UDAT xsi:nil=""true"" /><S00PRIO xsi:nil=""true"" /><ERP_ID xsi:nil=""true"" /><S00CARGO>FLO</S00CARGO><S00ISECOMM xsi:nil=""true"" /><S00EC_ISKAPODEME xsi:nil=""true"" /><S00EC_TUTAR xsi:nil=""true"" /><S00EC_KARGOTESZMN xsi:nil=""true"" /></ENT000><ENT001_List><ENT001><S01SKOD>EF</S01SKOD><S01TESL>1-S-4-2</S01TESL><S01KALN>1</S01KALN><S01SKU>100010HZM8/W10</S01SKU><S01LOTN /><S01MIKT>1</S01MIKT><S01SIM xsi:nil=""true"" /><S01TMIK>64</S01TMIK><S01MSTR xsi:nil=""true"" /><S01ITAR>20260106</S01ITAR><S01IZMN>142755</S01IZMN><S01IDOC /><S01PRICE xsi:nil=""true"" /><S01CDAT xsi:nil=""true"" /><S01STAT xsi:nil=""true"" /><S01UDAT xsi:nil=""true"" /><ERP_ID xsi:nil=""true"" /><S01OSMIK xsi:nil=""true"" /><S01MYTR xsi:nil=""true"" /><S01PICKSIM xsi:nil=""true"" /></ENT001></ENT001_List></OutboundOrderV1>";
            
            try 
            {
                string result = await soap.SendSoapRequestAsync("addOutboundOrder", xml);
                Logger.Log($"DEBUG TEST Success: {result}", Logger.LogType.Success);
            }
            catch (Exception ex)
            {
                Logger.Log($"DEBUG TEST Failed: {ex.Message}", Logger.LogType.Error);
            }
        }
    }
}
