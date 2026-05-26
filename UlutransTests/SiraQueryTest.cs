using System;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Linq;
using Xunit;
using Xunit.Abstractions;
using NebimToUlustransIntegrator;

namespace UlutransTests
{
    public class SiraQueryTest
    {
        private readonly ITestOutputHelper _out;

        public SiraQueryTest(ITestOutputHelper output)
        {
            _out = output;
            Logger.Initialize(null);
        }

        [Fact]
        public async Task TestFindSiraForOrder()
        {
            var soapClient = new SoapClient();
            string xmlPayload = @"<OutboundDeliveryQuery xmlns="""">
                <CompanyCode>EF</CompanyCode>
                <WarehouseCode>01</WarehouseCode>
                <Status>1</Status>
            </OutboundDeliveryQuery>";

            string response = await soapClient.SendSoapRequestAsync("getOutBoundDeliveryList", xmlPayload);
            var doc = XDocument.Parse(response);
            
            var deliveries = doc.Descendants().Where(x => x.Name.LocalName == "OutboundDelivery");
            bool foundAny = false;
            foreach (var delivery in deliveries)
            {
                var ent006 = delivery.Descendants().FirstOrDefault(x => x.Name.LocalName == "ENT006");
                if (ent006 != null)
                {
                    string tesl = ent006.Descendants().FirstOrDefault(x => x.Name.LocalName == "S06TESL")?.Value;
                    string sira = ent006.Descendants().FirstOrDefault(x => x.Name.LocalName == "S06SIRA")?.Value;
                    string stat = ent006.Descendants().FirstOrDefault(x => x.Name.LocalName == "S06STAT")?.Value;
                    
                    if (tesl == "1-WS-4-234" || tesl == "1-WS-4-117")
                    {
                        _out.WriteLine($"BULUNDU: Siparis={tesl}, SIRA={sira}, STAT={stat}");
                        foundAny = true;
                        
                        var updResponse = await soapClient.UpdateStatusAsync("ENT006", "S06SIRA", new System.Collections.Generic.List<string>{ sira }, "S06STAT", "1");
                    }
                }
            }
            if(!foundAny) {
                _out.WriteLine("1-WS-4-234 or 117 WAS NOT FOUND even in Status 1.");
            }
        }
    }
}
