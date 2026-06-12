using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using NebimToUlustransIntegrator;
using Xunit;
using Xunit.Abstractions;

namespace UlutransTests
{
    /// <summary>
    /// 1-WS-4-3704 ve 1-WS-4-3708 emirleri Status=1 kuyruğunda var mı?
    /// Tarih filtresi olmadan geniş kapsamlı tarama yapar.
    /// </summary>
    public class DebugOrders3704StatusOneTest
    {
        private readonly ITestOutputHelper _out;
        private const string COMPANY = "EF";
        private const string WH      = "01";
        private static readonly string[] HEDEF = { "1-WS-4-3704", "1-WS-4-3708" };

        public DebugOrders3704StatusOneTest(ITestOutputHelper output)
        {
            _out = output;
            Logger.Initialize(null);
        }

        [Fact(DisplayName = "DEBUG 3704/3708 ► Status=1 kuyruğunda tarih filtresi OLMADAN ara")]
        public async Task StatusBirTarifsizTara()
        {
            var soap = new SoapClient();

            // Tarih filtresi olmadan Status=1 → tüm geçmiş kayıtlar
            string xml = $@"<OutboundDeliveryQuery xmlns="""">
  <CompanyCode>{COMPANY}</CompanyCode>
  <WarehouseCode>{WH}</WarehouseCode>
  <Status>1</Status>
</OutboundDeliveryQuery>";

            _out.WriteLine("Status=1 (tarifsiz) sorgu çekiliyor...");
            string resp = await soap.SendSoapRequestAsync("getOutBoundDeliveryList", xml);

            Assert.False(string.IsNullOrWhiteSpace(resp), "Boş yanıt");

            if (resp.Contains("more than 10000"))
            {
                _out.WriteLine("⚠️ 10.000 kayıt limiti — aşağıdaki OrderNo filtreli sorguları dene");
                // OrderNo filtreli ama tarifsiz dene
                foreach (var emir in HEDEF)
                {
                    string q = $@"<OutboundDeliveryQuery xmlns="""">
  <CompanyCode>{COMPANY}</CompanyCode>
  <WarehouseCode>{WH}</WarehouseCode>
  <Status>1</Status>
  <OrderNo>{emir}</OrderNo>
</OutboundDeliveryQuery>";
                    string r2 = await soap.SendSoapRequestAsync("getOutBoundDeliveryList", q);
                    _out.WriteLine($"\nOrderNo={emir}, Status=1 tarifsiz → {r2?.Length ?? 0} karakter");
                    if (string.IsNullOrWhiteSpace(r2) || r2.Contains("more than 10000")) continue;
                    var d2 = XDocument.Parse(r2);
                    foreach (var e6 in d2.Descendants().Where(x => x.Name.LocalName == "ENT006"))
                    {
                        _out.WriteLine($"  SIRA={e6.Elements().FirstOrDefault(x=>x.Name.LocalName=="S06SIRA")?.Value}  " +
                                       $"TESL={e6.Elements().FirstOrDefault(x=>x.Name.LocalName=="S06TESL")?.Value}  " +
                                       $"STAT={e6.Elements().FirstOrDefault(x=>x.Name.LocalName=="S06STAT")?.Value}");
                    }
                }
                return;
            }

            var doc = XDocument.Parse(resp);
            var ent006Ler = doc.Descendants().Where(x => x.Name.LocalName == "ENT006").ToList();
            _out.WriteLine($"Status=1 toplam ENT006 kayıt sayısı: {ent006Ler.Count}");

            // Tüm TESL değerlerini listele
            _out.WriteLine("\nTüm S06TESL değerleri:");
            foreach (var e6 in ent006Ler)
            {
                string sira = e6.Elements().FirstOrDefault(x => x.Name.LocalName == "S06SIRA")?.Value?.Trim() ?? "?";
                string tesl = e6.Elements().FirstOrDefault(x => x.Name.LocalName == "S06TESL")?.Value?.Trim() ?? "(boş)";
                string itar = e6.Elements().FirstOrDefault(x => x.Name.LocalName == "S06ITAR")?.Value?.Trim() ?? "";
                _out.WriteLine($"  SIRA={sira}  TESL={tesl}  ITAR={itar}");
            }

            // Hedef emirleri ara
            _out.WriteLine("\nHedef emirler aranıyor:");
            foreach (var emir in HEDEF)
            {
                var esle = ent006Ler.FirstOrDefault(e =>
                    e.Elements().Any(f => f.Value.Trim().Equals(emir, StringComparison.OrdinalIgnoreCase)));

                if (esle != null)
                {
                    string sira = esle.Elements().FirstOrDefault(x => x.Name.LocalName == "S06SIRA")?.Value?.Trim() ?? "?";
                    string stat = esle.Elements().FirstOrDefault(x => x.Name.LocalName == "S06STAT")?.Value?.Trim() ?? "?";
                    _out.WriteLine($"  ✅ {emir} → SIRA={sira}, S06STAT={stat}");
                }
                else
                {
                    _out.WriteLine($"  ❌ {emir} Status=1 kuyruğunda da bulunamadı.");
                }
            }
        }
    }
}
