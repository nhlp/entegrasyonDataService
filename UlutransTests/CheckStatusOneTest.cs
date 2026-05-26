using System;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Linq;
using Xunit;
using Xunit.Abstractions;
using NebimToUlustransIntegrator;

namespace UlutransTests
{
    public class CheckStatusOneTest
    {
        private readonly ITestOutputHelper _out;
        public CheckStatusOneTest(ITestOutputHelper output) { _out = output; Logger.Initialize(null); }

        [Fact]
        public async Task QueryStatusOne()
        {
            var soapClient = new SoapClient();
            string[] queries = {
                @"<InboundDeliveryQuery xmlns=""""><CompanyCode>EF</CompanyCode><WarehouseCode>01</WarehouseCode><Status>1</Status><OrderNo>10</OrderNo></InboundDeliveryQuery>",
                @"<InboundDeliveryQuery xmlns=""""><CompanyCode>EF</CompanyCode><WarehouseCode>01</WarehouseCode><Status>1</Status><OrderNumber>10</OrderNumber></InboundDeliveryQuery>",
                @"<InboundATFQuery xmlns=""""><CompanyCode>EF</CompanyCode><WarehouseCode>01</WarehouseCode><Status>1</Status><OrderNo>10</OrderNo></InboundATFQuery>",
                @"<InboundATFQuery xmlns=""""><CompanyCode>EF</CompanyCode><WarehouseCode>01</WarehouseCode><Status>1</Status><OrderNumber>10</OrderNumber></InboundATFQuery>",
            };

            foreach (var query in queries)
            {
                _out.WriteLine($"--- TESTING QUERY ---");
                _out.WriteLine(query);
                try {
                    string resp = await soapClient.SendSoapRequestAsync("getInboundATFList", query);
                    _out.WriteLine($"Response Length: {resp?.Length ?? 0}");
                    if (resp != null)
                    {
                        if (resp.Contains("10.000 kayıt limitini aştığı"))
                        {
                            _out.WriteLine("Result: Exceeded 10,000 records!");
                        }
                        else
                        {
                            var doc = XDocument.Parse(resp);
                            var items = doc.Descendants().Where(x => x.Name.LocalName == "ENT016_IRS");
                            _out.WriteLine($"Result: SUCCESS! Found {items.Count()} items.");
                            foreach (var ent in items)
                            {
                                string tesl = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16TESL")?.Value;
                                string sira = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16SIRA")?.Value;
                                string stat = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16STAT")?.Value;
                                _out.WriteLine($"Match: SIRA={sira}, TESL={tesl}, STAT={stat}");
                            }
                        }
                    }
                } catch(Exception e) {
                    _out.WriteLine($"Error: {e.Message}");
                }
            }
        }
    }
}
