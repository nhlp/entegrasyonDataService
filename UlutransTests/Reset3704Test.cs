using System.Collections.Generic;
using System.Threading.Tasks;
using NebimToUlustransIntegrator;
using Xunit;
using Xunit.Abstractions;

namespace UlutransTests
{
    /// <summary>
    /// 1-WS-4-3704 (S06SIRA=4094) ve 1-WS-4-3708 (S06SIRA=4093) emirlerini
    /// ENT006.S06STAT=0 yaparak OP9'un tekrar okumasını sağlar.
    /// </summary>
    public class Reset3704Test
    {
        private readonly ITestOutputHelper _out;

        private static readonly (string emir, string sira)[] HEDEF = new[]
        {
            ("1-WS-4-3704", "4094"),
            ("1-WS-4-3708", "4093"),
        };

        public Reset3704Test(ITestOutputHelper output)
        {
            _out = output;
            Logger.Initialize(null);
        }

        [Fact(DisplayName = "SIFIRLA ► 1-WS-4-3704 ve 1-WS-4-3708 ENT006 S06STAT=0 yap")]
        public async Task Sifirla()
        {
            var soap = new SoapClient();
            foreach (var (emir, sira) in HEDEF)
            {
                string res = await soap.UpdateStatusAsync(
                    "ENT006", "S06SIRA",
                    new List<string> { sira },
                    "S06STAT", "0");

                bool ok = res != null && res.Contains("<state>0</state>");
                _out.WriteLine($"{emir} (S06SIRA={sira}) → S06STAT=0: {(ok ? "✅ BAŞARILI" : "❌ " + res)}");
                Assert.True(ok, $"{emir} sıfırlanamadı");
            }
        }

        [Fact(DisplayName = "DOĞRULA ► 1-WS-4-3704 ve 1-WS-4-3708 mevcut statüyü göster")]
        public async Task StatuGoster()
        {
            var soap = new SoapClient();
            foreach (var (emir, sira) in HEDEF)
            {
                string xml = $@"<OutboundDeliveryQuery xmlns="""">
  <CompanyCode>EF</CompanyCode>
  <WarehouseCode>01</WarehouseCode>
  <OrderNo>{emir}</OrderNo>
</OutboundDeliveryQuery>";
                string resp = await soap.SendSoapRequestAsync("getOutBoundDeliveryList", xml);
                if (string.IsNullOrWhiteSpace(resp)) { _out.WriteLine($"{emir}: BOŞ YANIT"); continue; }

                var doc = System.Xml.Linq.XDocument.Parse(resp);
                var e6 = doc.Descendants().FirstOrDefault(x => x.Name.LocalName == "ENT006" &&
                    x.Elements().Any(f => f.Name.LocalName == "S06SIRA" && f.Value.Trim() == sira));

                if (e6 == null) { _out.WriteLine($"{emir} (SIRA={sira}): ENT006 bulunamadı"); continue; }

                string stat = e6.Elements().FirstOrDefault(x => x.Name.LocalName == "S06STAT")?.Value?.Trim() ?? "?";
                string itar = e6.Elements().FirstOrDefault(x => x.Name.LocalName == "S06ITAR")?.Value?.Trim() ?? "";
                _out.WriteLine($"{emir} → S06SIRA={sira}, S06STAT={stat} ({(stat=="0"?"Beklemede":"İşlendi")}), ITAR={itar}");
            }
        }
    }
}
