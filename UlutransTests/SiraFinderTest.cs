using System;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Linq;
using Xunit;
using Xunit.Abstractions;
using NebimToUlustransIntegrator;

namespace UlutransTests
{
    public class SiraFinderTest
    {
        private readonly ITestOutputHelper _out;

        public SiraFinderTest(ITestOutputHelper output)
        {
            _out = output;
            Logger.Initialize(null);
            // Fallback setup inside the test
        }

        [Fact]
        public async Task SearchSiraEverywhere()
        {
            var soapClient = new SoapClient();
            string[] companies = { "1", "EF", "01" };
            string[] warehouses = { "5", "12", "1", "01" };
            
            // Try fetching literally last 200 days WITHOUT <OrderNumber> to hunt it down
            string dt = DateTime.Now.AddDays(-200).ToString("yyyy-MM-ddTHH:mm:ss");

            foreach (var company in companies)
            {
                foreach (var wh in warehouses)
                {
                    _out.WriteLine($"--- Trying Company: {company}, WH: {wh} ---");
                    
                    // Outbound Search
                    try 
                    {
                        string outQuery = $@"<OutboundDeliveryQuery xmlns=""""><CompanyCode>{company}</CompanyCode><WarehouseCode>{wh}</WarehouseCode><StartDate>{dt}</StartDate><MovementType>WMS_to_Host</MovementType></OutboundDeliveryQuery>";
                        string resp = await soapClient.SendSoapRequestAsync("getOutBoundDeliveryList", outQuery);
                        var doc = XDocument.Parse(resp);
                        var items = doc.Descendants().Where(x => x.Name.LocalName == "ENT006");
                        _out.WriteLine($"  [Outbound] Fetched {items.Count()} items.");
                        foreach(var ent in items) 
                        {
                            var sira = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S06SIRA")?.Value;
                            var stat = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S06STAT")?.Value;
                            var s06tesl = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S06TESL")?.Value;
                            
                            var lines = ent.Parent.Descendants().Where(x => x.Name.LocalName == "ENT007");
                            var s07tesls = lines.Select(l => l.Elements().FirstOrDefault(n => n.Name.LocalName == "S07TESL")?.Value).ToList();
                            
                            bool matchTesl = false;
                            if (s06tesl != null && (s06tesl.Contains("234") || s06tesl.Contains("117") || s06tesl.Contains("1-WS"))) matchTesl = true;
                            foreach (var t in s07tesls) {
                                if (t != null && (t.Contains("234") || t.Contains("117") || t.Contains("1-WS"))) matchTesl = true;
                            }

                            if(matchTesl) 
                            {
                                _out.WriteLine($"  => BINGO OUTBOUND! S06TESL: {s06tesl} | S07TESL: {string.Join(",", s07tesls)} | SIRA: {sira} | STAT: {stat}");
                            }
                        }
                    } catch {}

                    // Inbound Search
                    try 
                    {
                        string inQuery = $@"<InboundATFQuery xmlns=""""><CompanyCode>{company}</CompanyCode><WarehouseCode>{wh}</WarehouseCode><StartDate>{dt}</StartDate><MovementType>WMS_to_Host</MovementType></InboundATFQuery>";
                        string resp = await soapClient.SendSoapRequestAsync("getInboundATFList", inQuery);
                        var doc = XDocument.Parse(resp);
                        var items = doc.Descendants().Where(x => x.Name.LocalName == "ENT016_IRS");
                        _out.WriteLine($"  [Inbound] Fetched {items.Count()} items.");
                        foreach(var ent in items) 
                        {
                            var tesl = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16TESL")?.Value;
                            var irsn = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16IRSN")?.Value;
                            var sira = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16SIRA")?.Value;
                            var stat = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16STAT")?.Value;
                            
                            bool matchTesl = tesl != null && (tesl.Contains("234") || tesl.Contains("117") || tesl.Contains("1-WS"));
                            bool matchIrsn = irsn != null && (irsn.Contains("234") || irsn.Contains("117") || irsn.Contains("1-WS"));
                            if(matchTesl || matchIrsn) 
                            {
                                _out.WriteLine($"  => BINGO INBOUND! SipNo: {tesl} | Irs: {irsn} | SIRA: {sira} | STAT: {stat}");
                            }
                        }
                    } catch {}
                }
            }
        }

        [Fact]
        public void SearchDatabaseForSira()
        {
            var ds = new DataService();
            // Let's reflection-invoke GetConnectionString to get the connection string
            var method = typeof(DataService).GetMethod("GetConnectionString", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            string connStr = (string)method.Invoke(ds, null);
            _out.WriteLine($"Connection String: {connStr}");

            string target = "14638";

            using (var conn = new System.Data.SqlClient.SqlConnection(connStr))
            {
                conn.Open();
                
                // Find all tables and character/numeric columns
                var dtCols = new System.Data.DataTable();
                string colsSql = @"
                    SELECT t.name AS TableName, c.name AS ColumnName
                    FROM sys.tables t
                    JOIN sys.columns c ON t.object_id = c.object_id
                    JOIN sys.types y ON c.user_type_id = y.user_type_id
                    WHERE y.name IN ('varchar', 'nvarchar', 'char', 'nchar', 'int', 'bigint')";

                using (var cmd = new System.Data.SqlClient.SqlCommand(colsSql, conn))
                using (var da = new System.Data.SqlClient.SqlDataAdapter(cmd))
                {
                    da.Fill(dtCols);
                }

                _out.WriteLine($"Found {dtCols.Rows.Count} columns to search in the database.");

                int checkedCols = 0;
                foreach (System.Data.DataRow row in dtCols.Rows)
                {
                    string tableName = row["TableName"].ToString();
                    string columnName = row["ColumnName"].ToString();

                    checkedCols++;
                    try
                    {
                        string checkSql = $"SELECT COUNT(*) FROM [{tableName}] WHERE CAST([{columnName}] AS NVARCHAR(MAX)) = @target";
                        using (var cmd = new System.Data.SqlClient.SqlCommand(checkSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@target", target);
                            int count = (int)cmd.ExecuteScalar();
                            if (count > 0)
                            {
                                _out.WriteLine($"[BINGO DATABASE!] Found match in Table: {tableName}, Column: {columnName} (Count={count})");
                            }
                        }
                    }
                    catch
                    {
                        // Ignore system or schema mismatch errors
                    }
                }
                _out.WriteLine($"Completed database search. Checked {checkedCols} columns.");
            }
        }

        [Fact]
        public async Task TestSiraHeuristic()
        {
            var soapClient = new SoapClient();
            string targetSira = "14638";
            string company = "EF";
            string wh = "01";

            _out.WriteLine($"--- Running Smart Heuristic for target SIRA={targetSira} ---");

            // 1. Fetch pending records (Status = 0)
            string inQuery = $@"<InboundDeliveryQuery xmlns="""">
                <CompanyCode>{company}</CompanyCode>
                <WarehouseCode>{wh}</WarehouseCode>
                <Status>0</Status>
                <MovementType>WMS_to_Host</MovementType>
            </InboundDeliveryQuery>";

            string resp = await soapClient.SendSoapRequestAsync("getInboundATFList", inQuery);
            var doc = XDocument.Parse(resp);
            var elements = doc.Descendants().Where(x => x.Name.LocalName == "ENT016_IRS");

            _out.WriteLine($"Fetched {elements.Count()} pending items from Status=0 queue.");

            if (elements.Any())
            {
                var firstEl = elements.First();
                _out.WriteLine("--- DUMPING FIRST ELEMENT TAGS ---");
                foreach (var el in firstEl.Elements())
                {
                    _out.WriteLine($"Tag: {el.Name.LocalName}, Value: {el.Value}");
                }
                _out.WriteLine("----------------------------------");
            }

            // Parse all pending items
            var pendingItems = elements.Select(ent => {
                string tesl = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16TESL")?.Value?.Trim();
                string irsn = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16IRSN")?.Value?.Trim();
                string sipn = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16SIPN")?.Value?.Trim();
                string sira = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16SIRA")?.Value?.Trim();
                
                string orderNo = tesl ?? sipn ?? irsn;
                int siraVal = 0;
                int.TryParse(sira, out siraVal);

                return new { OrderNo = orderNo, Sira = siraVal, RawSira = sira };
            }).Where(x => !string.IsNullOrEmpty(x.OrderNo) && x.Sira > 0).ToList();

            // Check if found directly
            var directMatch = pendingItems.FirstOrDefault(x => x.RawSira == targetSira);
            if (directMatch != null)
            {
                _out.WriteLine($"Found directly in pending queue! OrderNo={directMatch.OrderNo}");
                return;
            }

            int targetSiraInt = int.Parse(targetSira);

            // Group by OrderNo and find the minimum absolute difference to our target
            var candidateOrders = pendingItems
                .GroupBy(x => x.OrderNo)
                .Select(g => new {
                    OrderNo = g.Key,
                    MinDiff = g.Min(x => Math.Abs(x.Sira - targetSiraInt))
                })
                .OrderBy(x => x.MinDiff)
                .Take(20) // Only check the top 20 closest waybills
                .ToList();

            _out.WriteLine($"Found {candidateOrders.Count} candidate waybills with close sequence numbers.");

            foreach (var candidate in candidateOrders)
            {
                _out.WriteLine($"Candidate: {candidate.OrderNo} (MinDiff: {candidate.MinDiff})");
                
                // Do a direct query for this order
                string directQuery = $@"<InboundDeliveryQuery xmlns=""""><OrderNumber>{candidate.OrderNo}</OrderNumber></InboundDeliveryQuery>";
                string directResp = await soapClient.SendSoapRequestAsync("getInboundATFList", directQuery);
                var directDoc = XDocument.Parse(directResp);
                var directElements = directDoc.Descendants().Where(x => x.Name.LocalName == "ENT016_IRS");

                foreach (var ent in directElements)
                {
                    string sira = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16SIRA")?.Value?.Trim();
                    if (sira == targetSira)
                    {
                        _out.WriteLine($"[SUCCESS!] Mapped target SIRA={targetSira} to Waybill OrderNo={candidate.OrderNo}!");
                        return;
                    }
                }
            }

            _out.WriteLine("Smart heuristic completed without mapping target.");
        }

        [Fact]
        public async Task TestSiraHeuristicWithWaybill()
        {
            var soapClient = new SoapClient();
            string targetWaybill = "1690";
            string company = "EF";
            string wh = "01";

            _out.WriteLine($"--- Running Smart Heuristic for Waybill={targetWaybill} ---");

            // 1. Fetch pending records (Status = 0)
            string inQuery = $@"<InboundDeliveryQuery xmlns="""">
                <CompanyCode>{company}</CompanyCode>
                <WarehouseCode>{wh}</WarehouseCode>
                <Status>0</Status>
                <MovementType>WMS_to_Host</MovementType>
            </InboundDeliveryQuery>";

            string resp = await soapClient.SendSoapRequestAsync("getInboundATFList", inQuery);
            var doc = XDocument.Parse(resp);
            var elements = doc.Descendants().Where(x => x.Name.LocalName == "ENT016_IRS");

            var waybillMatch = elements.Select(ent => {
                string tesl = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16TESL")?.Value?.Trim();
                string irsn = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16IRSN")?.Value?.Trim();
                string sipn = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16SIPN")?.Value?.Trim();
                
                return new { Tesl = tesl, Irsn = irsn, Sipn = sipn };
            }).FirstOrDefault(x => 
                (x.Irsn != null && x.Irsn.Equals(targetWaybill, StringComparison.OrdinalIgnoreCase)) ||
                (x.Tesl != null && x.Tesl.EndsWith("-" + targetWaybill, StringComparison.OrdinalIgnoreCase)) ||
                (x.Sipn != null && x.Sipn.EndsWith("-" + targetWaybill, StringComparison.OrdinalIgnoreCase))
            );

            if (waybillMatch != null)
            {
                string matchedOrder = waybillMatch.Tesl ?? waybillMatch.Sipn ?? waybillMatch.Irsn;
                _out.WriteLine($"[SUCCESS!] Mapped numeric Waybill {targetWaybill} to full OrderNo {matchedOrder}!");
            }
            else
            {
                _out.WriteLine("Waybill mapping failed.");
            }
        }
    }
}
