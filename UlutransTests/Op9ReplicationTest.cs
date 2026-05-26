using System;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Linq;
using Xunit;
using Xunit.Abstractions;
using NebimToUlustransIntegrator;

namespace UlutransTests
{
    public class Op9ReplicationTest
    {
        private readonly ITestOutputHelper _out;

        public Op9ReplicationTest(ITestOutputHelper output)
        {
            _out = output;
            Logger.Initialize(null);
        }

        [Fact]
        public async Task TestQueryExactOp9()
        {
            var soapClient = new SoapClient();
            string[] companies = { "EF", "1", "01" };
            string[] warehouses = { "1", "01", "5", "12" };

            foreach (var company in companies)
            {
                foreach (var wh in warehouses)
                {
                    string query = $@"<OutboundDeliveryQuery xmlns=""""><CompanyCode>{company}</CompanyCode><WarehouseCode>{wh}</WarehouseCode><Status>0</Status><MovementType>WMS_to_Host</MovementType></OutboundDeliveryQuery>";
                    
                    try 
                    {
                        string resp = await soapClient.SendSoapRequestAsync("getOutBoundDeliveryList", query);
                        var doc = XDocument.Parse(resp);
                        var items = doc.Descendants().Where(x => x.Name.LocalName == "ENT006");
                        if(items.Any()) 
                        {
                            _out.WriteLine($"[Outbound] SUCCESS with Company={company}, WH={wh} -> {items.Count()} pending results.");
                            foreach(var item in items) {
                                var tesl = item.Elements().FirstOrDefault(n => n.Name.LocalName == "S06TESL")?.Value;
                                if(tesl == "1-WS-4-234" || tesl == "1-WS-4-117") {
                                    _out.WriteLine($"!!! MATCH OUTBOUND: {tesl}");
                                }
                            }
                        }
                    } catch {}

                    string inQuery = $@"<InboundDeliveryQuery xmlns=""""><CompanyCode>{company}</CompanyCode><WarehouseCode>{wh}</WarehouseCode><Status>0</Status><MovementType>WMS_to_Host</MovementType></InboundDeliveryQuery>";
                    try 
                    {
                        string resp = await soapClient.SendSoapRequestAsync("getInboundATFList", inQuery);
                        var doc = XDocument.Parse(resp);
                        var items = doc.Descendants().Where(x => x.Name.LocalName == "ENT016_IRS");
                        if(items.Any()) 
                        {
                            _out.WriteLine($"[Inbound] SUCCESS with Company={company}, WH={wh} -> {items.Count()} pending results.");
                            foreach(var item in items) {
                                var tesl = item.Elements().FirstOrDefault(n => n.Name.LocalName == "S16TESL")?.Value;
                                var irsn = item.Elements().FirstOrDefault(n => n.Name.LocalName == "S16IRSN")?.Value;
                                if(tesl == "1-WS-4-234" || irsn == "1-WS-4-234" || tesl == "1-WS-4-117" || irsn == "1-WS-4-117") {
                                    _out.WriteLine($"!!! MATCH INBOUND: Sip={tesl}, Irs={irsn}");
                                }
                            }
                        }
                    } catch {}
                }
            }
        }
    }
}
