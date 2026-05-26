using System;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Linq;
using Xunit;
using Xunit.Abstractions;
using NebimToUlustransIntegrator;

namespace UlutransTests
{
    public class DirectQueryTest
    {
        private readonly ITestOutputHelper _out;

        public DirectQueryTest(ITestOutputHelper output)
        {
            _out = output;
            Logger.Initialize(null);
        }

        [Fact]
        public async Task TestQueryNoOrderNumber()
        {
            var soapClient = new SoapClient();
            string company = "EF";
            string wh = "5"; // Actually, user said their warehouse is 5 or 12. Let's try 5.

            string dt = DateTime.Now.AddDays(-15).ToString("yyyy-MM-ddTHH:mm:ss");
            string query = $@"<OutboundDeliveryQuery xmlns=""""><CompanyCode>{company}</CompanyCode><WarehouseCode>{wh}</WarehouseCode><StartDate>{dt}</StartDate></OutboundDeliveryQuery>";

            _out.WriteLine($"Sending query for WH {wh}...");
            string resp = await soapClient.SendSoapRequestAsync("getOutBoundDeliveryList", query);
            
            var doc = XDocument.Parse(resp);
            var items = doc.Descendants().Where(x => x.Name.LocalName == "ENT006");
            _out.WriteLine($"Found {items.Count()} ENT006 records in last 15 days for wh {wh}.");

            foreach (var ent in items)
            {
                string tesl = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S06TESL")?.Value;
                if (tesl == "1-WS-4-234" || tesl == "1-WS-4-117")
                {
                    _out.WriteLine($"FOUND IT! {tesl}");
                }
            }

            // Also check WH=12
            wh = "12";
            query = $@"<OutboundDeliveryQuery xmlns=""""><CompanyCode>{company}</CompanyCode><WarehouseCode>{wh}</WarehouseCode><StartDate>{dt}</StartDate></OutboundDeliveryQuery>";
            _out.WriteLine($"Sending query for WH {wh}...");
            resp = await soapClient.SendSoapRequestAsync("getOutBoundDeliveryList", query);
            
            doc = XDocument.Parse(resp);
            items = doc.Descendants().Where(x => x.Name.LocalName == "ENT006");
            _out.WriteLine($"Found {items.Count()} ENT006 records in last 15 days for wh {wh}.");

            foreach (var ent in items)
            {
                string tesl = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S06TESL")?.Value;
                if (tesl == "1-WS-4-234" || tesl == "1-WS-4-117")
                {
                    _out.WriteLine($"FOUND IT! {tesl}");
                }
            }
        }

        [Fact]
        public async Task TestQueryBySiraDirectly()
        {
            var soapClient = new SoapClient();
            string siraToSearch = "14638";
            string[] tags = {
                "SIRA", "Sira", "SiraID", "SiraNo", "SiraNumber",
                "S16SIRA", "S06SIRA", "SequenceNo", "SequenceNumber",
                "OrderNumber", "OrderNo"
            };

            _out.WriteLine($"--- TESTING DIRECT SIRA QUERY FOR {siraToSearch} ---");

            foreach (var tag in tags)
            {
                try
                {
                    string query = $@"<InboundDeliveryQuery xmlns=""""><{tag}>{siraToSearch}</{tag}></InboundDeliveryQuery>";
                    _out.WriteLine($"Trying InboundDeliveryQuery with tag <{tag}>...");
                    string resp = await soapClient.SendSoapRequestAsync("getInboundATFList", query);
                    
                    var doc = XDocument.Parse(resp);
                    var items = doc.Descendants().Where(x => x.Name.LocalName == "ENT016_IRS");
                    _out.WriteLine($"Tag <{tag}> returned {items.Count()} items.");

                    if (items.Any())
                    {
                        foreach (var ent in items)
                        {
                            string irsn = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16IRSN")?.Value;
                            string sira = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16SIRA")?.Value;
                            _out.WriteLine($"  [BINGO!] Tag <{tag}> worked! Found IRSN={irsn}, SIRA={sira}");
                        }
                        return; // Found it!
                    }
                }
                catch (Exception ex)
                {
                    _out.WriteLine($"  Error with tag <{tag}>: {ex.Message}");
                }

                try
                {
                    string query = $@"<InboundATFQuery xmlns=""""><{tag}>{siraToSearch}</{tag}></InboundATFQuery>";
                    _out.WriteLine($"Trying InboundATFQuery with tag <{tag}>...");
                    string resp = await soapClient.SendSoapRequestAsync("getInboundATFList", query);
                    
                    var doc = XDocument.Parse(resp);
                    var items = doc.Descendants().Where(x => x.Name.LocalName == "ENT016_IRS");
                    _out.WriteLine($"InboundATFQuery Tag <{tag}> returned {items.Count()} items.");

                    if (items.Any())
                    {
                        foreach (var ent in items)
                        {
                            string irsn = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16IRSN")?.Value;
                            string sira = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16SIRA")?.Value;
                            _out.WriteLine($"  [BINGO!] InboundATFQuery Tag <{tag}> worked! Found IRSN={irsn}, SIRA={sira}");
                        }
                        return; // Found it!
                    }
                }
                catch (Exception ex)
                {
                    _out.WriteLine($"  Error with InboundATFQuery tag <{tag}>: {ex.Message}");
                }
            }

            _out.WriteLine("--- DIRECT SIRA QUERY CODES COMPLETED ---");
        }
    }
}
