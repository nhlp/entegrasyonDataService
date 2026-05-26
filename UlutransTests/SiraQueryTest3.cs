using System;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Linq;
using Xunit;
using Xunit.Abstractions;
using NebimToUlustransIntegrator;

namespace UlutransTests
{
    public class SiraQueryTest3
    {
        private readonly ITestOutputHelper _out;

        public SiraQueryTest3(ITestOutputHelper output)
        {
            _out = output;
            Logger.Initialize(null);
        }

        [Fact]
        public async Task FindOrderWithMovement()
        {
            var soapClient = new SoapClient();
            string dt = DateTime.Now.AddDays(-60).ToString("yyyy-MM-ddTHH:mm:ss");

            string xmlPayload = $@"<OutboundDeliveryQuery xmlns="""">
                <CompanyCode>EF</CompanyCode>
                <WarehouseCode>01</WarehouseCode>
                <Status>0</Status>
                <MovementType>WMS_to_Host</MovementType>
                <StartDate>{dt}</StartDate>
            </OutboundDeliveryQuery>";

            _out.WriteLine("Sending OP 9 Query exact replica...");
            string response = await soapClient.SendSoapRequestAsync("getOutBoundDeliveryList", xmlPayload);
            var doc = XDocument.Parse(response);
            var items = doc.Descendants().Where(x => x.Name.LocalName == "ENT006");
            _out.WriteLine($"Found {items.Count()} ENT006 records");
            
            foreach (var ent in items) {
                var tesl = ent.Elements().FirstOrDefault(x => x.Name.LocalName == "S06TESL")?.Value;
                var sira = ent.Elements().FirstOrDefault(x => x.Name.LocalName == "S06SIRA")?.Value;
                if(tesl == "1-WS-4-234" || tesl == "1-WS-4-117") {
                    _out.WriteLine($"BINGO OUTBOUND! SipNo={tesl} -> SIRA={sira}");
                    await soapClient.UpdateStatusAsync("ENT006", "S06SIRA", new System.Collections.Generic.List<string>{sira}, "S06STAT", "1");
                    return;
                }
            }

            string inPayload = $@"<InboundATFQuery xmlns="""">
                <CompanyCode>EF</CompanyCode>
                <WarehouseCode>01</WarehouseCode>
                <Status>0</Status>
            </InboundATFQuery>";

            _out.WriteLine("Sending OP 10 Query exact replica...");
            string inResponse = await soapClient.SendSoapRequestAsync("getInboundATFList", inPayload);
            var inDoc = XDocument.Parse(inResponse);
            var inItems = inDoc.Descendants().Where(x => x.Name.LocalName == "ENT016_IRS");
            _out.WriteLine($"Found {inItems.Count()} ENT016_IRS records");

            foreach(var ent in inItems) {
                var tesl = ent.Elements().FirstOrDefault(x => x.Name.LocalName == "S16TESL")?.Value;
                var irsn = ent.Elements().FirstOrDefault(x => x.Name.LocalName == "S16IRSN")?.Value;
                var sira = ent.Elements().FirstOrDefault(x => x.Name.LocalName == "S16SIRA")?.Value;
                if (tesl == "1-WS-4-234" || irsn == "1-WS-4-234" || tesl == "1-WS-4-117" || irsn == "1-WS-4-117") {
                    _out.WriteLine($"BINGO INBOUND! SipNo={tesl}/IRSN={irsn} -> SIRA={sira}");
                    await soapClient.UpdateStatusAsync("ENT016_IRS", "S16SIRA", new System.Collections.Generic.List<string>{sira}, "S16STAT", "1");
                    return;
                }
            }
        }
    }
}
