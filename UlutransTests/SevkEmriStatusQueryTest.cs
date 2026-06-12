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
    /// WMS'den 1-WS-4-3790 ve 1-WS-4-3793 sevk emirlerinin anlık statüsünü sorgular.
    ///
    /// ENT006.S06STAT değerleri:
    ///   0 = Beklemede (host henüz okumadı)
    ///   1 = İşlendi (host okudu)
    ///
    /// ENT009.S09STAT değerleri:
    ///   0 = Beklemede
    ///   1 = İşlendi
    /// </summary>
    public class SevkEmriStatusQueryTest
    {
        private readonly ITestOutputHelper _out;
        private const string COMPANY = "EF";
        private const string WH      = "01";
        private static readonly string[] HEDEF_EMIRLER = { "1-WS-4-3790", "1-WS-4-3793" };

        public SevkEmriStatusQueryTest(ITestOutputHelper output)
        {
            _out = output;
            Logger.Initialize(null);
        }

        /// <summary>
        /// Her iki sevk emrini WMS'de bulur ve mevcut statülerini raporlar.
        /// Status=0, Status=1 ve filtre yok sırasıyla denenir; ilk bulunan kullanılır.
        /// </summary>
        [Fact(DisplayName = "STATÜ SORGU ► 1-WS-4-3790 ve 1-WS-4-3793 WMS statülerini göster")]
        public async Task SevkEmriStatuleriSorgula()
        {
            var soap    = new SoapClient();
            var sonuclar = new Dictionary<string, (string ent006Sira, string ent006Stat, List<(string sira, string exirsno, string ewaybill, string stat)> ent009ler)>();

            // Her sevk emri için sırasıyla 0 → 1 → filtre yok dene
            foreach (var emirNo in HEDEF_EMIRLER)
            {
                _out.WriteLine($"\n{'─', -60}");
                _out.WriteLine($"Sevk Emri: {emirNo}");
                _out.WriteLine($"{'─', -60}");

                bool bulundu = false;

                foreach (var status in new[] { "0", "1", "" })
                {
                    string statusTag = string.IsNullOrEmpty(status) ? "" : $"<Status>{status}</Status>";
                    string xml = $@"<OutboundDeliveryQuery xmlns="""">
  <CompanyCode>{COMPANY}</CompanyCode>
  <WarehouseCode>{WH}</WarehouseCode>
  {statusTag}
  <OrderNo>{emirNo}</OrderNo>
</OutboundDeliveryQuery>";

                    string resp;
                    try { resp = await soap.SendSoapRequestAsync("getOutBoundDeliveryList", xml); }
                    catch (Exception ex) { _out.WriteLine($"  ⚠️  HTTP HATA (Status={status}): {ex.Message}"); continue; }

                    if (string.IsNullOrWhiteSpace(resp)) { _out.WriteLine($"  Status={status}: Boş yanıt"); continue; }

                    XDocument doc;
                    try { doc = XDocument.Parse(resp); }
                    catch { _out.WriteLine($"  Status={status}: XML parse hatası"); continue; }

                    // ENT006 içinde S06TESL veya S06SIPN alanında ara
                    var ent006 = doc.Descendants()
                        .Where(x => x.Name.LocalName == "ENT006")
                        .FirstOrDefault(e =>
                            e.Elements().Any(f =>
                                (f.Name.LocalName == "S06TESL" || f.Name.LocalName == "S06SIPN") &&
                                f.Value.Trim().Equals(emirNo, StringComparison.OrdinalIgnoreCase)));

                    if (ent006 == null) { _out.WriteLine($"  Status={status}: ENT006'da bulunamadı"); continue; }

                    string s06sira = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06SIRA")?.Value?.Trim() ?? "?";
                    string s06stat = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06STAT")?.Value?.Trim() ?? "?";
                    string s06tesl = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06TESL")?.Value?.Trim() ?? "";
                    string s06kamn = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06KAMN")?.Value?.Trim() ?? "";
                    string s06itar = ent006.Elements().FirstOrDefault(x => x.Name.LocalName == "S06ITAR")?.Value?.Trim() ?? "";

                    _out.WriteLine($"  ✅ BULUNDU (Status filtresi={status})");
                    _out.WriteLine($"  ENT006 → SIRA={s06sira}  TESL={s06tesl}  KAMN={s06kamn}  ITAR={s06itar}");
                    _out.WriteLine($"  ENT006.S06STAT = {s06stat}  ({StatAcikla(s06stat)})");

                    // Bağlı ENT009 irsaliyelerini topla
                    var outerDelivery = ent006.Ancestors()
                        .FirstOrDefault(x => x.Name.LocalName == "OutboundDelivery");
                    var ent009ler = outerDelivery?
                        .Descendants()
                        .Where(x => x.Name.LocalName == "ENT009")
                        .Select(e => (
                            sira:     e.Elements().FirstOrDefault(x => x.Name.LocalName == "S09SIRA")?.Value?.Trim()     ?? "?",
                            exirsno:  e.Elements().FirstOrDefault(x => x.Name.LocalName == "S09EXIRSNO")?.Value?.Trim()  ?? "",
                            ewaybill: e.Elements().FirstOrDefault(x => x.Name.LocalName == "S09EWAYBILLNO")?.Value?.Trim() ?? "",
                            stat:     e.Elements().FirstOrDefault(x => x.Name.LocalName == "S09STAT")?.Value?.Trim()     ?? "?"))
                        .ToList()
                        ?? new List<(string, string, string, string)>();

                    if (ent009ler.Count > 0)
                    {
                        _out.WriteLine($"  ENT009 İrsaliyeler ({ent009ler.Count} adet):");
                        foreach (var (sira, exirsno, ewaybill, stat) in ent009ler)
                            _out.WriteLine($"    S09SIRA={sira}  EXIRSNO={exirsno}  e-İrsaliye={ewaybill}  STAT={stat} ({StatAcikla(stat)})");
                    }
                    else
                    {
                        _out.WriteLine("  ENT009: Bağlı irsaliye kaydı yok.");
                    }

                    sonuclar[emirNo] = (s06sira, s06stat, ent009ler);
                    bulundu = true;
                    break;
                }

                if (!bulundu)
                    _out.WriteLine($"  ❌ {emirNo} hiçbir statüde BULUNAMADI. WMS'de bu sevk emri mevcut değil.");
            }

            // Özet
            _out.WriteLine($"\n\n{'═', -60}");
            _out.WriteLine("ÖZET");
            _out.WriteLine($"{'═', -60}");
            foreach (var emir in HEDEF_EMIRLER)
            {
                if (sonuclar.TryGetValue(emir, out var r))
                    _out.WriteLine($"  {emir}  →  ENT006.S06STAT={r.ent006Stat} ({StatAcikla(r.ent006Stat)})  [S06SIRA={r.ent006Sira}, {r.ent009ler.Count} irsaliye]");
                else
                    _out.WriteLine($"  {emir}  →  ❌ BULUNAMADI");
            }

            // Test başarılı sayılması için en az birinin bulunmuş olması yeterli
            Assert.True(sonuclar.Count > 0,
                $"Sorgulanan sevk emirlerinden hiçbiri WMS'de bulunamadı: {string.Join(", ", HEDEF_EMIRLER)}");
        }

        /// <summary>
        /// Her iki emri tek bir toplu sorguda çeker (OrderNo filtresi olmadan, Status=0).
        /// Kuyruktaki tüm emirlerin içinde bu ikisini arar — OrderNo filtresi çalışmıyorsa kullanın.
        /// </summary>
        [Fact(DisplayName = "TOPLU SORGU ► Status=0 kuyruğunda 1-WS-4-3790 ve 1-WS-4-3793 ara")]
        public async Task TopluKuyrukSorgusu()
        {
            var soap = new SoapClient();

            foreach (var status in new[] { "0", "1" })
            {
                string xml = $@"<OutboundDeliveryQuery xmlns="""">
  <CompanyCode>{COMPANY}</CompanyCode>
  <WarehouseCode>{WH}</WarehouseCode>
  <Status>{status}</Status>
</OutboundDeliveryQuery>";

                _out.WriteLine($"\nStatus={status} toplu sorgu çekiliyor...");
                string resp = await soap.SendSoapRequestAsync("getOutBoundDeliveryList", xml);

                if (string.IsNullOrWhiteSpace(resp)) { _out.WriteLine("  Boş yanıt"); continue; }
                if (resp.Contains("more than 10000")) { _out.WriteLine("  ⚠️ 10.000 kayıt limiti!"); continue; }

                XDocument doc;
                try { doc = XDocument.Parse(resp); } catch { _out.WriteLine("  XML parse hatası"); continue; }

                var ent006Ler = doc.Descendants().Where(x => x.Name.LocalName == "ENT006").ToList();
                _out.WriteLine($"  Toplam ENT006 sayısı: {ent006Ler.Count}");

                foreach (var emir in HEDEF_EMIRLER)
                {
                    var esle = ent006Ler.FirstOrDefault(e =>
                        e.Elements().Any(f =>
                            (f.Name.LocalName == "S06TESL" || f.Name.LocalName == "S06SIPN") &&
                            f.Value.Trim().Equals(emir, StringComparison.OrdinalIgnoreCase)));

                    if (esle != null)
                    {
                        string sira = esle.Elements().FirstOrDefault(x => x.Name.LocalName == "S06SIRA")?.Value?.Trim() ?? "?";
                        string stat = esle.Elements().FirstOrDefault(x => x.Name.LocalName == "S06STAT")?.Value?.Trim() ?? "?";
                        _out.WriteLine($"  ✅ {emir} → S06SIRA={sira}, S06STAT={stat} ({StatAcikla(stat)})");
                    }
                    else
                    {
                        _out.WriteLine($"  ─ {emir} bu kuyrukte yok");
                    }
                }
            }
        }

        private static string StatAcikla(string stat) => stat switch
        {
            "0" => "Beklemede / Okunmadı",
            "1" => "İşlendi / Okundu",
            _   => "Bilinmiyor"
        };
    }
}
