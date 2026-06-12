using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using NebimToUlustransIntegrator;
using Xunit;
using Xunit.Abstractions;

namespace UlutransTests
{
    /// <summary>
    /// 1-WS-4-3704 ve 1-WS-4-3708 emirlerinin WMS'de neden bulunamadığını araştırır.
    /// OrderNo sorgusu 1-4 kayıt döndürüyor ama eşleşme başarısız — hangi alanda saklandığına bakar.
    /// </summary>
    public class DebugOrders3704Test
    {
        private readonly ITestOutputHelper _out;
        private const string COMPANY = "EF";
        private const string WH      = "01";
        private static readonly string[] HEDEF = { "1-WS-4-3704", "1-WS-4-3708" };

        public DebugOrders3704Test(ITestOutputHelper output)
        {
            _out = output;
            Logger.Initialize(null);
        }

        /// <summary>
        /// OrderNo=1-WS-4-3704 ile dönen ENT006 kayıtlarının TÜM alanlarını dump eder.
        /// Hangi alanda saklı olduğunu gösterir.
        /// </summary>
        [Fact(DisplayName = "DEBUG 3704/3708 ► OrderNo sorgusu dönen kayıtların TÜM alanlarını dump et")]
        public async Task DumpAllFields()
        {
            var soap = new SoapClient();
            string debugDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Debug3704");
            Directory.CreateDirectory(debugDir);

            foreach (var emir in HEDEF)
            {
                _out.WriteLine($"\n{'═', -70}");
                _out.WriteLine($"HEDEF: {emir}");
                _out.WriteLine($"{'═', -70}");

                var sorgular = new[]
                {
                    ($"Status=0 OrderNo={emir}",
                        $@"<OutboundDeliveryQuery xmlns=""""><CompanyCode>{COMPANY}</CompanyCode><WarehouseCode>{WH}</WarehouseCode><Status>0</Status><OrderNo>{emir}</OrderNo></OutboundDeliveryQuery>"),
                    ($"Status=1 OrderNo={emir}",
                        $@"<OutboundDeliveryQuery xmlns=""""><CompanyCode>{COMPANY}</CompanyCode><WarehouseCode>{WH}</WarehouseCode><Status>1</Status><OrderNo>{emir}</OrderNo></OutboundDeliveryQuery>"),
                    ($"Status=0 OrderNumber={emir}",
                        $@"<OutboundDeliveryQuery xmlns=""""><CompanyCode>{COMPANY}</CompanyCode><WarehouseCode>{WH}</WarehouseCode><Status>0</Status><OrderNumber>{emir}</OrderNumber></OutboundDeliveryQuery>"),
                    ($"Status=1 OrderNumber={emir}",
                        $@"<OutboundDeliveryQuery xmlns=""""><CompanyCode>{COMPANY}</CompanyCode><WarehouseCode>{WH}</WarehouseCode><Status>1</Status><OrderNumber>{emir}</OrderNumber></OutboundDeliveryQuery>"),
                    ($"Status=0 filtre yok",
                        $@"<OutboundDeliveryQuery xmlns=""""><CompanyCode>{COMPANY}</CompanyCode><WarehouseCode>{WH}</WarehouseCode><Status>0</Status></OutboundDeliveryQuery>"),
                };

                foreach (var (label, xml) in sorgular)
                {
                    _out.WriteLine($"\n--- Sorgu: {label} ---");
                    string resp;
                    try { resp = await soap.SendSoapRequestAsync("getOutBoundDeliveryList", xml); }
                    catch (Exception ex) { _out.WriteLine($"HATA: {ex.Message}"); continue; }

                    if (string.IsNullOrWhiteSpace(resp)) { _out.WriteLine("BOŞ YANIT"); continue; }
                    if (resp.Contains("more than 10000")) { _out.WriteLine("⚠️ 10.000 limit"); continue; }

                    // XML dosyaya kaydet
                    string safe = label.Replace(" ", "_").Replace("=", "").Replace("/", "");
                    File.WriteAllText(Path.Combine(debugDir, $"{safe}.xml"), resp);

                    XDocument doc;
                    try { doc = XDocument.Parse(resp); } catch { _out.WriteLine("XML parse hatası"); continue; }

                    var ent006List = doc.Descendants().Where(x => x.Name.LocalName == "ENT006").ToList();
                    _out.WriteLine($"ENT006 kayıt sayısı: {ent006List.Count}");

                    foreach (var ent006 in ent006List)
                    {
                        _out.WriteLine($"\n  [ENT006] TÜM ALANLAR:");
                        foreach (var el in ent006.Elements().Where(e => !string.IsNullOrWhiteSpace(e.Value)))
                            _out.WriteLine($"    {el.Name.LocalName,-15} = {el.Value}");

                        // Bu kayıt hedef emirle ilişkili mi?
                        string s06tesl = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06TESL")?.Value?.Trim() ?? "";
                        string s06sira = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06SIRA")?.Value?.Trim() ?? "";
                        bool contains3704 = ent006.Elements().Any(e => e.Value.Contains("3704") || e.Value.Contains("3708"));

                        if (contains3704)
                            _out.WriteLine($"  *** '{emir}' ile ilişkili ALAN BULUNDU! SIRA={s06sira}, TESL={s06tesl}");

                        // ENT009 alt kayıtları da göster
                        var outerDelivery = ent006.Ancestors()
                            .FirstOrDefault(x => x.Name.LocalName == "OutboundDelivery");
                        var ent009ler = outerDelivery?
                            .Descendants()
                            .Where(x => x.Name.LocalName == "ENT009")
                            .ToList() ?? new List<XElement>();

                        if (ent009ler.Count > 0)
                        {
                            _out.WriteLine($"  ENT009 bağlı irsaliyeler ({ent009ler.Count}):");
                            foreach (var e9 in ent009ler)
                            {
                                string s9sira  = e9.Elements().FirstOrDefault(x => x.Name.LocalName == "S09SIRA")?.Value?.Trim() ?? "?";
                                string s9tesl  = e9.Elements().FirstOrDefault(x => x.Name.LocalName == "S09TESL")?.Value?.Trim() ?? "";
                                string s9stat  = e9.Elements().FirstOrDefault(x => x.Name.LocalName == "S09STAT")?.Value?.Trim() ?? "?";
                                string s9eWay  = e9.Elements().FirstOrDefault(x => x.Name.LocalName == "S09EWAYBILLNO")?.Value?.Trim() ?? "";
                                string s9exirs = e9.Elements().FirstOrDefault(x => x.Name.LocalName == "S09EXIRSNO")?.Value?.Trim() ?? "";
                                _out.WriteLine($"    ENT009: SIRA={s9sira}  TESL={s9tesl}  STAT={s9stat}  e-İrsaliye={s9eWay}  EXIRSNO={s9exirs}");
                            }
                        }
                    }

                    // İlk sorguda yeterli veri geldiyse diğerlerini atla (filtre yok sorgusu hariç)
                    if (ent006List.Count > 0 && !label.Contains("filtre yok")) break;
                }
            }
        }

        /// <summary>
        /// Tüm Status=0 kuyruğundan "3704" veya "3708" içeren HERHANGİ bir alanı tarar.
        /// </summary>
        [Fact(DisplayName = "DEBUG 3704/3708 ► Status=0 kuyruğunu tamamen tara — 3704/3708 içeren tüm kayıtlar")]
        public async Task TopluTarama()
        {
            var soap = new SoapClient();

            string xml = $@"<OutboundDeliveryQuery xmlns="""">
  <CompanyCode>{COMPANY}</CompanyCode>
  <WarehouseCode>{WH}</WarehouseCode>
  <Status>0</Status>
</OutboundDeliveryQuery>";

            _out.WriteLine("Status=0 kuyruğu çekiliyor...");
            string resp = await soap.SendSoapRequestAsync("getOutBoundDeliveryList", xml);

            Assert.False(string.IsNullOrWhiteSpace(resp), "Boş yanıt");
            if (resp.Contains("more than 10000")) { _out.WriteLine("⚠️ 10.000 limit"); return; }

            var doc = XDocument.Parse(resp);
            var tümEnt006 = doc.Descendants().Where(x => x.Name.LocalName == "ENT006").ToList();
            _out.WriteLine($"Toplam ENT006 kayıt sayısı: {tümEnt006.Count}");

            var bulunanlar = tümEnt006
                .Where(e => e.Elements().Any(f =>
                    f.Value.Contains("3704", StringComparison.OrdinalIgnoreCase) ||
                    f.Value.Contains("3708", StringComparison.OrdinalIgnoreCase)))
                .ToList();

            _out.WriteLine($"'3704' veya '3708' içeren ENT006 kayıtları: {bulunanlar.Count}");

            foreach (var e6 in bulunanlar)
            {
                _out.WriteLine("\n  [EŞLEŞME]");
                foreach (var el in e6.Elements().Where(e => !string.IsNullOrWhiteSpace(e.Value)))
                    _out.WriteLine($"    {el.Name.LocalName,-15} = {el.Value}");
            }

            if (bulunanlar.Count == 0)
            {
                _out.WriteLine("\n❌ Status=0 kuyruğunda 3704/3708 içeren ENT006 BULUNAMADI.");
                _out.WriteLine("   → Bu emirler WMS'de mevcut değil ya da farklı bir company/warehouse altında.");
                _out.WriteLine("\n   Status=0 kuyruğundaki TÜM emirlerin S06TESL değerleri:");
                foreach (var e6 in tümEnt006)
                {
                    string tesl = e6.Elements().FirstOrDefault(x => x.Name.LocalName == "S06TESL")?.Value?.Trim() ?? "(boş)";
                    string sira = e6.Elements().FirstOrDefault(x => x.Name.LocalName == "S06SIRA")?.Value?.Trim() ?? "?";
                    string stat = e6.Elements().FirstOrDefault(x => x.Name.LocalName == "S06STAT")?.Value?.Trim() ?? "?";
                    _out.WriteLine($"    SIRA={sira}  TESL={tesl}  STAT={stat}");
                }
            }
        }
    }
}
