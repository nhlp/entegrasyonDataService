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
    /// 1-WS-4-3790 ve 1-WS-4-3793 irsaliyelerini WMS'de bulmak için ham debug testi.
    /// ENT009 içindeki TÜM alanları dump edip hangi alanda sakladığını gösterir.
    /// </summary>
    public class IrsaliyeDebugTest
    {
        private readonly ITestOutputHelper _out;
        private static readonly string[] TARGET_IRSALIYELERI = { "1-WS-4-3790", "1-WS-4-3793" };
        private const string COMPANY = "EF";
        private const string WH = "01";

        public IrsaliyeDebugTest(ITestOutputHelper output)
        {
            _out = output;
            Logger.Initialize(null);
        }

        /// <summary>
        /// Tüm statülerde sorgular, ENT009 alanlarını tam dump eder.
        /// Hangi alanda saklı olduğunu gösterir.
        /// </summary>
        [Fact(DisplayName = "DEBUG ► WMS'de 1-WS-4-3790 ve 1-WS-4-3793 irsaliyelerini tüm alanlarda ara")]
        public async Task FindIrsaliyeInAllFields()
        {
            var soap = new SoapClient();

            // 1. OrderNo filtreli sorgular (her iki irsaliye için)
            var queries = new List<(string label, string xml)>();

            foreach (var irs in TARGET_IRSALIYELERI)
            {
                // OrderNo olarak ara (mevcut kod bunu yapıyor)
                queries.Add(($"Status=TÜMÜ OrderNo={irs}",
                    $@"<OutboundDeliveryQuery xmlns=""""><CompanyCode>{COMPANY}</CompanyCode><WarehouseCode>{WH}</WarehouseCode><OrderNo>{irs}</OrderNo></OutboundDeliveryQuery>"));

                queries.Add(($"Status=0 OrderNo={irs}",
                    $@"<OutboundDeliveryQuery xmlns=""""><CompanyCode>{COMPANY}</CompanyCode><WarehouseCode>{WH}</WarehouseCode><Status>0</Status><OrderNo>{irs}</OrderNo></OutboundDeliveryQuery>"));

                queries.Add(($"Status=1 OrderNo={irs}",
                    $@"<OutboundDeliveryQuery xmlns=""""><CompanyCode>{COMPANY}</CompanyCode><WarehouseCode>{WH}</WarehouseCode><Status>1</Status><OrderNo>{irs}</OrderNo></OutboundDeliveryQuery>"));

                // OrderNumber tag ile dene (bazı WMS'ler farklı tag kullanır)
                queries.Add(($"Status=TÜMÜ OrderNumber={irs}",
                    $@"<OutboundDeliveryQuery xmlns=""""><CompanyCode>{COMPANY}</CompanyCode><WarehouseCode>{WH}</WarehouseCode><OrderNumber>{irs}</OrderNumber></OutboundDeliveryQuery>"));
            }

            // 2. Tüm bekleme kuyruğunu çek (MovementType filtresi OLMADAN)
            queries.Add(("Status=0 TÜMÜ (filtre yok)",
                $@"<OutboundDeliveryQuery xmlns=""""><CompanyCode>{COMPANY}</CompanyCode><WarehouseCode>{WH}</WarehouseCode><Status>0</Status></OutboundDeliveryQuery>"));

            string debugDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "IrsDebug");
            Directory.CreateDirectory(debugDir);

            var foundRecords = new List<string>();

            foreach (var (label, xmlPayload) in queries)
            {
                _out.WriteLine($"\n{'=',-70}");
                _out.WriteLine($"SORGU: {label}");
                _out.WriteLine($"{'=',-70}");

                string resp;
                try
                {
                    resp = await soap.SendSoapRequestAsync("getOutBoundDeliveryList", xmlPayload);
                }
                catch (Exception ex)
                {
                    _out.WriteLine($"HATA: {ex.Message}");
                    continue;
                }

                // Diske kaydet
                string safeLabel = label.Replace("/", "-").Replace(":", "").Replace(" ", "_").Replace(">", "").Replace("<", "");
                string file = Path.Combine(debugDir, $"{safeLabel}.xml");
                File.WriteAllText(file, resp ?? "");
                _out.WriteLine($"Dosyaya yazıldı: {file}");

                if (string.IsNullOrEmpty(resp)) { _out.WriteLine("BOŞ YANIT"); continue; }

                if (resp.Contains("more than 10000") || resp.Contains("10000 kayıt"))
                {
                    _out.WriteLine("⚠️ 10.000 kayıt limiti aşıldı!");
                    continue;
                }

                XDocument doc;
                try { doc = XDocument.Parse(resp); }
                catch { _out.WriteLine("XML parse hatası"); continue; }

                var ent009List = doc.Descendants().Where(x => x.Name.LocalName == "ENT009").ToList();
                var ent006List = doc.Descendants().Where(x => x.Name.LocalName == "ENT006").ToList();
                _out.WriteLine($"ENT006 sayısı: {ent006List.Count}, ENT009 sayısı: {ent009List.Count}");

                // ENT006 kayıtlarını göster
                foreach (var ent006 in ent006List)
                {
                    string s06tesl  = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06TESL")?.Value ?? "";
                    string s06sipn  = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06SIPN")?.Value ?? "";
                    string s06sira  = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06SIRA")?.Value ?? "";
                    string s06stat  = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06STAT")?.Value ?? "";
                    string s06kamn  = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06KAMN")?.Value ?? "";
                    string s06firm  = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06FIRM")?.Value ?? "";
                    _out.WriteLine($"  [ENT006] SIRA={s06sira} TESL={s06tesl} SIPN={s06sipn} KAMN={s06kamn} FIRM={s06firm} STAT={s06stat}");
                }

                // ENT009 kayıtlarını TÜM alanlarıyla dump et
                foreach (var ent009 in ent009List)
                {
                    _out.WriteLine($"  [ENT009] --- TÜM ALANLAR ---");
                    foreach (var el in ent009.Elements())
                    {
                        if (!string.IsNullOrEmpty(el.Value))
                            _out.WriteLine($"    {el.Name.LocalName} = {el.Value}");
                    }

                    // Hedef irsaliyelerle eşleşiyor mu?
                    foreach (var irs in TARGET_IRSALIYELERI)
                    {
                        bool anyMatch = ent009.Elements().Any(e =>
                            e.Value.Trim().Equals(irs, StringComparison.OrdinalIgnoreCase));
                        if (anyMatch)
                        {
                            string hitField = ent009.Elements()
                                .FirstOrDefault(e => e.Value.Trim().Equals(irs, StringComparison.OrdinalIgnoreCase))
                                ?.Name.LocalName ?? "?";
                            string hitSira = ent009.Elements().FirstOrDefault(x => x.Name.LocalName == "S09SIRA")?.Value ?? "?";
                            string hitStat = ent009.Elements().FirstOrDefault(x => x.Name.LocalName == "S09STAT")?.Value ?? "?";
                            string msg = $"⭐ BULUNDU! '{irs}' → ALAN:{hitField}, S09SIRA={hitSira}, S09STAT={hitStat} [Sorgu: {label}]";
                            _out.WriteLine(msg);
                            foundRecords.Add(msg);
                        }
                    }
                }
            }

            _out.WriteLine("\n\n╔══════════════════════════════════════════════════╗");
            _out.WriteLine("║             ÖZET                                ║");
            _out.WriteLine("╚══════════════════════════════════════════════════╝");
            if (foundRecords.Count == 0)
            {
                _out.WriteLine("❌ Hiçbir sorguda hedef irsaliyeler BULUNAMADI.");
                _out.WriteLine("   → WMS'de bu irsaliyeler mevcut değil veya farklı bir alanda saklanıyor.");
                _out.WriteLine("   → IrsDebug klasöründeki XML dosyalarını inceleyin.");
            }
            else
            {
                foreach (var r in foundRecords)
                    _out.WriteLine(r);
            }
        }

        /// <summary>
        /// ENT009 statüsünü doğrudan S09SIRA ile günceller.
        /// Önce ADIM-1 testini çalıştırıp S09SIRA'yı bulun, sonra burada kullanın.
        /// </summary>
        [Fact(DisplayName = "GÜNCELLE ► Bilinen S09SIRA ile ENT009 statüsünü 0 yap")]
        public async Task ResetEnt009BySira()
        {
            // ADIM-1 testinden öğrenilen S09SIRA değerlerini buraya girin:
            var sirasToReset = new List<string>
            {
                // Örnek: "1234", "5678"
                // Boş bırakın → test atlanır
            };

            if (sirasToReset.Count == 0)
            {
                _out.WriteLine("S09SIRA listesi boş. Önce DEBUG testini çalıştırın, S09SIRA değerlerini bulun.");
                _out.WriteLine("Sonra bu listeye ekleyip testi tekrar çalıştırın.");
                return;
            }

            var soap = new SoapClient();
            string result = await soap.UpdateStatusAsync(
                tableName: "ENT009",
                idField: "S09SIRA",
                idValues: sirasToReset,
                statusField: "S09STAT",
                statusValue: "0"
            );

            _out.WriteLine($"API Yanıtı: {result}");
            bool success = result != null && result.Contains("<state>0</state>");
            _out.WriteLine(success
                ? $"✅ BAŞARILI: {sirasToReset.Count} ENT009 kaydı STAT=0 yapıldı."
                : "⚠️ Yanıt beklenen formatta değil, kontrol edin.");
        }
    }
}
