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
    /// Test: 1-WS-4-82 siparişini Ulutrans'ta sıfırla, ardından OP 9'u
    /// tekrar çalıştırarak Qty1 = 20 yazılıp yazılmadığını doğrula.
    ///
    /// ÇALIŞTIRMA SIRASI:
    ///   1) Step1_FindSiraAndResetStatus   — S06SIRA bul, STAT=0 yap
    ///   2) Step2_RunOp9_And_VerifyQty     — OP 9 çalıştır, Qty1=20 doğrula
    /// </summary>
    public class ResetAndRetryTest
    {
        private readonly ITestOutputHelper _out;
        private const string ORDER_NO     = "1-WS-4-82";
        private const string COMPANY_CODE = "EF";
        private const string WH_CODE      = "01";   // Outbound warehouse

        private static string LogFile =>
            Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Logs",
                $"integration_{DateTime.Now:yyyyMMdd}.log"
            );

        public ResetAndRetryTest(ITestOutputHelper output)
        {
            _out = output;
            Logger.Initialize(null);
        }

        // ─────────────────────────────────────────────────────────────────────
        // ADIM 1: getOutBoundDeliveryList ile S06SIRA'yı çek → STAT=0 yap
        // ─────────────────────────────────────────────────────────────────────
        [Fact(DisplayName = "ADIM-1 ► S06SIRA bul → 1-WS-4-82 STAT=0 yap")]
        public async Task Step1_FindSiraAndResetStatus()
        {
            _out.WriteLine($"[STEP1] Ulutrans'tan {ORDER_NO} icin S06SIRA cekiliyor...");

            var soap = new SoapClient();

            // Status tag VERMIYORUZ = tum statusler gelsin (0 ve 1)
            string xmlPayload = $@"<OutboundDeliveryQuery xmlns="""">
                <CompanyCode>{COMPANY_CODE}</CompanyCode>
                <WarehouseCode>{WH_CODE}</WarehouseCode>
            </OutboundDeliveryQuery>";

            string response = await soap.SendSoapRequestAsync("getOutBoundDeliveryList", xmlPayload);
            _out.WriteLine($"[STEP1] Response alindi ({response?.Length ?? 0} karakter).");

            // Yaniti diske yaz — debug icin
            string debugFile = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "outbound_debug.xml");
            File.WriteAllText(debugFile, response ?? "");
            _out.WriteLine($"[STEP1] Response dosyaya yazildi: {debugFile}");

            // XML parse
            XDocument doc;
            try { doc = XDocument.Parse(response); }
            catch (Exception ex)
            {
                _out.WriteLine($"[STEP1] XML Parse Hatasi: {ex.Message}");
                Assert.Fail("XML parse basarisiz.");
                return;
            }

            // Mevcut tum S06TESL degerlerini listele
            var teslValues = doc.Descendants()
                .Where(x => x.Name.LocalName == "S06TESL")
                .Select(x => x.Value.Trim())
                .Distinct()
                .ToList();
            _out.WriteLine($"[STEP1] Mevcut S06TESL degerleri ({teslValues.Count} adet):");
            foreach (var t in teslValues) _out.WriteLine($"  -> {t}");

            // Mevcut tum S07TESL degerlerini listele
            var s07teslValues = doc.Descendants()
                .Where(x => x.Name.LocalName == "S07TESL")
                .Select(x => x.Value.Trim())
                .Distinct()
                .ToList();
            _out.WriteLine($"[STEP1] Mevcut S07TESL degerleri ({s07teslValues.Count} adet):");
            foreach (var t in s07teslValues) _out.WriteLine($"  -> {t}");

            // ENT006 icinde S06TESL = ORDER_NO ara
            var ent006Match = doc.Descendants()
                .Where(x => x.Name.LocalName == "ENT006")
                .FirstOrDefault(e =>
                    e.Elements().Any(f =>
                        f.Name.LocalName == "S06TESL" &&
                        f.Value.Trim() == ORDER_NO));

            if (ent006Match == null)
            {
                _out.WriteLine($"[STEP1] ENT006.S06TESL={ORDER_NO} bulunamadi, ENT007.S07TESL ile deneniyor...");
                var ent007Match = doc.Descendants()
                    .Where(x => x.Name.LocalName == "ENT007")
                    .FirstOrDefault(e =>
                        e.Elements().Any(f =>
                            f.Name.LocalName == "S07TESL" &&
                            f.Value.Trim() == ORDER_NO));

                if (ent007Match != null)
                    ent006Match = ent007Match.Ancestors()
                        .FirstOrDefault(a => a.Name.LocalName == "ENT006");
            }

            if (ent006Match == null)
            {
                _out.WriteLine($"\n{ORDER_NO} Ulutrans listesinde bulunamadi.");
                _out.WriteLine("Tum ENT006 kayitlari (SIRA/TESL/STAT):");
                var allEnt006 = doc.Descendants()
                    .Where(x => x.Name.LocalName == "ENT006")
                    .Select(e => new {
                        Sira = e.Elements().FirstOrDefault(f => f.Name.LocalName == "S06SIRA")?.Value,
                        Tesl = e.Elements().FirstOrDefault(f => f.Name.LocalName == "S06TESL")?.Value,
                        Stat = e.Elements().FirstOrDefault(f => f.Name.LocalName == "S06STAT")?.Value
                    });
                foreach (var p in allEnt006)
                    _out.WriteLine($"  SIRA={p.Sira?.Trim(),-6} TESL={p.Tesl?.Trim(),-20} STAT={p.Stat?.Trim()}");

                Assert.Fail($"{ORDER_NO} Ulutrans'ta bulunamadi. Yukaridaki TESL listesine bakin.");
                return;
            }

            _out.WriteLine($"[STEP1] ENT006 bulundu.");
            string s06sira = ent006Match.Elements()
                .FirstOrDefault(x => x.Name.LocalName == "S06SIRA")?.Value?.Trim();
            string s06stat  = ent006Match.Elements()
                .FirstOrDefault(x => x.Name.LocalName == "S06STAT")?.Value?.Trim();

            _out.WriteLine($"[STEP1] S06SIRA = {s06sira ?? "(yok)"}");
            _out.WriteLine($"[STEP1] Mevcut S06STAT = {s06stat ?? "(yok)"}");

            Assert.False(string.IsNullOrEmpty(s06sira), "S06SIRA bos geldi.");

            // S06SIRA ile stat=0 guncelle
            _out.WriteLine($"[STEP1] SIRA={s06sira} -> S06STAT = 0 yapiliyor...");
            string result = await soap.UpdateStatusAsync(
                tableName   : "ENT006",
                idField     : "S06SIRA",
                idValues    : new List<string> { s06sira },
                statusField : "S06STAT",
                statusValue : "0"
            );

            _out.WriteLine($"[STEP1] API Yaniti: {result}");
            bool success = result != null && result.Contains("<state>0</state>");
            _out.WriteLine(success
                ? $"[STEP1] BASARILI: {ORDER_NO} (SIRA={s06sira}) STAT=0 yapildi!"
                : $"[STEP1] Yanit beklenen formatta degil, kontrol edin.");
        }

        // ─────────────────────────────────────────────────────────────────────
        // ADIM 2: OP 9 calistir → Log'da "Qty1":20 dogrula
        // ─────────────────────────────────────────────────────────────────────
        [Fact(DisplayName = "ADIM-2 ► OP 9 (Outbound Nebim Sync) calistir — Qty1=20 dogrula")]
        public async Task Step2_RunOp9_And_VerifyQty()
        {
            _out.WriteLine($"[OP9] {ORDER_NO} icin Outbound Nebim Sync basliyor...");

            int linesBefore = File.Exists(LogFile) ? File.ReadAllLines(LogFile).Length : 0;

            var service = new InboundIntegrationService();
            await service.SyncReturnsFromUlustrans(
                companyCode   : COMPANY_CODE,
                warehouseCode : WH_CODE,
                status        : "0",
                movementType  : "WMS_to_Host",
                days          : 30
            );

            string[] allLines = File.Exists(LogFile) ? File.ReadAllLines(LogFile) : Array.Empty<string>();
            string[] newLines = allLines.Skip(linesBefore).ToArray();

            _out.WriteLine($"\n====== YENI LOG ({newLines.Length} satir) ======");
            foreach (var line in newLines) _out.WriteLine(line);
            _out.WriteLine("=========================================");

            bool orderFound = newLines.Any(l => l.Contains(ORDER_NO));
            _out.WriteLine(orderFound
                ? $"\n{ORDER_NO} bu calismadam islendi."
                : $"\n{ORDER_NO} bu calismadam islenmedi — once Adim 1'i calistirin.");

            var payloadLine = newLines.FirstOrDefault(l =>
                l.Contains("[DEBUG] Payload for") && l.Contains(ORDER_NO));

            if (payloadLine != null)
            {
                _out.WriteLine($"\nPAYLOAD:\n{payloadLine}");
                bool hasQty20 = payloadLine.Contains("\"Qty1\":20");
                _out.WriteLine(hasQty20
                    ? "\nQty1=20 DOGRULANDI — decimal parse fix calisiyor!"
                    : "\nQty1=20 bulunamadi — hala yanlis deger veya gercek miktar farkli.");
                Assert.True(orderFound, $"{ORDER_NO} islenmedi — once Adim 1'i calistirin.");
                Assert.True(hasQty20, "HATA: Payload'da Qty1=20 yok!");
            }
            else
            {
                _out.WriteLine("\nPayload satiri bulunamadi.");
                Assert.True(orderFound, $"{ORDER_NO} islenmedi — once Adim 1'i calistirin.");
                Assert.Fail("Payload log satiri yok.");
            }
        }
    }
}
