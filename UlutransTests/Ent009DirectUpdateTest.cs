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
    /// ENT009.S09STAT'ın WMS API aracılığıyla doğrudan güncellenip güncellenemeyeceğini test eder.
    /// (Daha önce "ENT009 güncellenemiyor" notu vardı; bu test gerçeği doğrular.)
    ///
    /// Önceki sorgu sonuçları:
    ///   1-WS-4-3790 → ENT006.S06SIRA=4050, ENT009.S09SIRA=2558, S09STAT=0
    ///   1-WS-4-3793 → ENT006.S06SIRA=4065, ENT009.S09SIRA=2575, S09STAT=0
    /// </summary>
    public class Ent009DirectUpdateTest
    {
        private readonly ITestOutputHelper _out;
        private const string COMPANY = "EF";
        private const string WH      = "01";

        private static readonly (string emir, string s09sira, string ent006sira)[] HEDEF = new[]
        {
            ("1-WS-4-3790", "2558", "4050"),
            ("1-WS-4-3793", "2575", "4065"),
        };

        public Ent009DirectUpdateTest(ITestOutputHelper output)
        {
            _out = output;
            Logger.Initialize(null);
        }

        /// <summary>
        /// ENT009.S09STAT'ı doğrudan 1 yapıp yanıtı kontrol eder.
        /// Başarılı olursa geri 0'a alır.
        /// </summary>
        [Fact(DisplayName = "ENT009 DOĞRUDAN GÜNCELLE ► S09SIRA ile S09STAT=1 yap, sonra geri al")]
        public async Task Ent009DogruGuncelle()
        {
            var soap = new SoapClient();

            foreach (var (emir, s09sira, ent006sira) in HEDEF)
            {
                _out.WriteLine($"\n{'─', -60}");
                _out.WriteLine($"Sevk Emri: {emir}  |  ENT009.S09SIRA={s09sira}");

                // --- ADIM 1: Mevcut S09STAT'ı oku ---
                string s09statOnce = await GetS09Stat(soap, emir);
                _out.WriteLine($"Önceki ENT009.S09STAT = {s09statOnce}");

                // --- ADIM 2: ENT009 doğrudan S09STAT=1 yap ---
                string res1 = await soap.UpdateStatusAsync(
                    tableName: "ENT009",
                    idField:   "S09SIRA",
                    idValues:  new List<string> { s09sira },
                    statusField: "S09STAT",
                    statusValue: "1");

                _out.WriteLine($"UpdateStatusAsync(ENT009, S09SIRA={s09sira}, S09STAT=1) → {res1}");
                bool ent009ok = res1 != null && res1.Contains("<state>0</state>");

                if (ent009ok)
                {
                    _out.WriteLine("✅ ENT009 doğrudan güncellenebiliyor! S09STAT=1 yapıldı.");

                    // Doğrulama: Tekrar sorgula
                    string s09statSonra = await GetS09Stat(soap, emir);
                    _out.WriteLine($"Güncelleme sonrası ENT009.S09STAT = {s09statSonra}");

                    // Geri al (S09STAT=0)
                    string resGeri = await soap.UpdateStatusAsync("ENT009", "S09SIRA",
                        new List<string> { s09sira }, "S09STAT", "0");
                    bool geriOk = resGeri != null && resGeri.Contains("<state>0</state>");
                    _out.WriteLine(geriOk
                        ? "↩️  S09STAT=0'a geri alındı (orijinal durum korundu)."
                        : $"⚠️  Geri alma yanıtı: {resGeri}");
                }
                else
                {
                    _out.WriteLine("⚠️ ENT009 doğrudan güncellenemiyor (API izin vermiyor).");
                    _out.WriteLine("   → ENT006 fallback denenecek...");

                    // Fallback: ENT006.S06STAT=0 yap → OP9 tekrar okuyacak → ENT009 güncellenecek
                    string resFallback = await soap.UpdateStatusAsync(
                        tableName: "ENT006",
                        idField:   "S06SIRA",
                        idValues:  new List<string> { ent006sira },
                        statusField: "S06STAT",
                        statusValue: "0");

                    bool fbOk = resFallback != null && resFallback.Contains("<state>0</state>");
                    _out.WriteLine(fbOk
                        ? $"✅ ENT006.S06SIRA={ent006sira} → S06STAT=0 yapıldı (OP9 tekrar işleyecek)."
                        : $"❌ ENT006 fallback da başarısız: {resFallback}");

                    if (fbOk)
                    {
                        // ENT006'yı geri al
                        await soap.UpdateStatusAsync("ENT006", "S06SIRA",
                            new List<string> { ent006sira }, "S06STAT", "1");
                        _out.WriteLine("↩️  ENT006 S06STAT=1'e geri alındı.");
                    }
                }
            }
        }

        /// <summary>
        /// ENT006 (üst sevk emri) statüsünü 0 yaparak OP9'un irsaliyeyi tekrar işlemesini sağlar.
        /// Bu yöntem ENT009'u doğrudan güncellemez; OP9 senkronizasyonu sırasında güncellenir.
        /// </summary>
        [Fact(DisplayName = "ENT006 FALLBACK ► S06STAT=0 yap (OP9 tekrar çalışınca ENT009 güncellenecek)")]
        public async Task Ent006FallbackIleS06Stat0Yap()
        {
            var soap = new SoapClient();

            foreach (var (emir, s09sira, ent006sira) in HEDEF)
            {
                _out.WriteLine($"\n{emir} → ENT006.S06SIRA={ent006sira}");

                string res = await soap.UpdateStatusAsync(
                    "ENT006", "S06SIRA",
                    new List<string> { ent006sira },
                    "S06STAT", "0");

                bool ok = res != null && res.Contains("<state>0</state>");
                _out.WriteLine(ok
                    ? $"✅ {emir} → ENT006 S06STAT=0 yapıldı. OP9 bir sonraki çevrimde irsaliyeyi tekrar işleyecek."
                    : $"❌ {emir} → Güncelleme başarısız: {res}");
            }

            _out.WriteLine("\n⚠️ NOT: Bu test ENT006'yı 0 bıraktı. Geri almak için aşağıdaki testi çalıştırın.");
        }

        [Fact(DisplayName = "ENT006 GERİ AL ► S06STAT=1'e geri getir")]
        public async Task Ent006GeriAl()
        {
            var soap = new SoapClient();

            foreach (var (emir, s09sira, ent006sira) in HEDEF)
            {
                string res = await soap.UpdateStatusAsync(
                    "ENT006", "S06SIRA",
                    new List<string> { ent006sira },
                    "S06STAT", "1");

                bool ok = res != null && res.Contains("<state>0</state>");
                _out.WriteLine($"{emir} → ENT006 S06STAT=1 geri alındı: {(ok ? "✅" : "❌")}");
            }
        }

        // Yardımcı: Sevk emrine ait ENT009.S09STAT değerini WMS API'den okur
        private async Task<string> GetS09Stat(SoapClient soap, string emirNo)
        {
            try
            {
                string xml = $@"<OutboundDeliveryQuery xmlns="""">
  <CompanyCode>{COMPANY}</CompanyCode>
  <WarehouseCode>{WH}</WarehouseCode>
  <OrderNo>{emirNo}</OrderNo>
</OutboundDeliveryQuery>";
                string resp = await soap.SendSoapRequestAsync("getOutBoundDeliveryList", xml);
                if (string.IsNullOrWhiteSpace(resp)) return "?";
                var doc = XDocument.Parse(resp);
                return doc.Descendants()
                    .Where(x => x.Name.LocalName == "ENT009")
                    .Select(e => e.Elements().FirstOrDefault(f => f.Name.LocalName == "S09STAT")?.Value?.Trim())
                    .FirstOrDefault(v => v != null) ?? "?";
            }
            catch { return "HATA"; }
        }
    }
}
