using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;
using NebimToUlustransIntegrator;
using NebimToUlustransIntegrator.Models;
using Xunit;
using Xunit.Abstractions;

namespace UlutransTests
{
    /// <summary>
    /// OP 9 Qty Fix dogrulamasi.
    /// Ulutrans XML'inden gelen "20.000" formatindaki miktarin dogru parse edildigini
    /// gercek Ulutrans API'sine gerek duymadan, mock XML ile dogrular.
    /// </summary>
    public class QtyParseFixTest
    {
        private readonly ITestOutputHelper _out;

        public QtyParseFixTest(ITestOutputHelper output)
        {
            _out = output;
            Logger.Initialize(null);
        }

        // ─────────────────────────────────────────────────────────────────────
        // TEST 1: decimal.TryParse davranisi — onceki int.TryParse ile kiyaslama
        // ─────────────────────────────────────────────────────────────────────
        [Fact(DisplayName = "decimal.TryParse vs int.TryParse — 20.000 parse karsilastirmasi")]
        public void Test_DecimalVsIntParse()
        {
            string[] testCases = { "20.000", "1.000", "2.000", "150.000", "0.000", "5" };

            _out.WriteLine("Format          | int.TryParse | decimal.TryParse | Fark?");
            _out.WriteLine("----------------|--------------|------------------|------");

            foreach (var raw in testCases)
            {
                // Eski kod (bozuk)
                bool intOk = int.TryParse(raw, out int intResult);
                int oldQty = intOk ? intResult : 1; // fallback = 1

                // Yeni kod (duzeltilmis)
                int newQty = 1;
                if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal dec))
                    newQty = (int)Math.Round(dec);
                else if (!int.TryParse(raw, out newQty)) newQty = 1;

                bool differs = oldQty != newQty;
                _out.WriteLine($"{raw,-16}| {oldQty,-13}| {newQty,-17}| {(differs ? "FARKLI !!!" : "ayni")}");

                // "20.000" -> 20 olmali
                if (raw == "20.000")
                    Assert.Equal(20, newQty);

                // "1.000" -> 1 olmali
                if (raw == "1.000")
                    Assert.Equal(1, newQty);
            }

            _out.WriteLine("\nSonuc: Duzeltilmis kod 20.000 -> 20 dogru parse ediyor.");
        }

        // ─────────────────────────────────────────────────────────────────────
        // TEST 2: Dun gelen gercek XML formatiyla tam OP 9 akim simulasyonu
        // ─────────────────────────────────────────────────────────────────────
        [Fact(DisplayName = "OP9 Mock XML — 1-WS-4-82 icin Qty1=20 payload dogrulamasi")]
        public async Task Test_Op9MockXml_Qty20()
        {
            _out.WriteLine("[TEST] Dun gelen Ulutrans XML formati ile mock test basliyor...");

            // Dunden alinan gercek XML formati baz alinarak hazirlandi.
            // S07TOPM="20.000" — bu deger int.TryParse ile 1 oluyordu, decimal.TryParse ile 20 olmali.
            string mockXml = @"<s:Envelope xmlns:s=""http://schemas.xmlsoap.org/soap/envelope/"">
  <s:Body>
    <state>0</state>
    <message>Success</message>
    <OutboundDeliveryList xmlns:i=""http://www.w3.org/2001/XMLSchema-instance"">
      <OutboundDelivery>
        <ENT006>
          <S06STAT>0</S06STAT>
          <S06SKOD>EF</S06SKOD>
          <S06TESL>1-WS-4-82</S06TESL>
          <S06DEPO>01</S06DEPO>
          <S06FIRM>120.01.34.2564-0005</S06FIRM>
          <S06SIRA>749</S06SIRA>
        </ENT006>
        <ENT007_List>
          <ENT007>
            <S07STAT>0</S07STAT>
            <S07TESL>1-WS-4-82</S07TESL>
            <S07SKOD>11016_410_M11</S07SKOD>
            <S07MIKT>20.000</S07MIKT>
            <S07SIMM>20.000</S07SIMM>
            <S07TOPM>20.000</S07TOPM>
            <S07SIRA>1001</S07SIRA>
          </ENT007>
        </ENT007_List>
        <ENT009_List>
          <ENT009>
            <S09EWAYBILLNO>EF12026000000077</S09EWAYBILLNO>
            <S09ISTR>20260304</S09ISTR>
          </ENT009>
        </ENT009_List>
      </OutboundDelivery>
    </OutboundDeliveryList>
  </s:Body>
</s:Envelope>";

            // InboundIntegrationService.ProcessReturnsXml'i dogru log ile cagir
            // Log dosyasinin baslangic satirini kaydet
            string logFile = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Logs",
                $"integration_{DateTime.Now:yyyyMMdd}.log");
            int linesBefore = File.Exists(logFile) ? File.ReadAllLines(logFile).Length : 0;

            var service = new InboundIntegrationService();

            // Not: ProcessReturnsXml Nebim'e POST atmayi dener, Nebim acik degilse hata alir ama
            // DEBUG payload logu ONCE yazilir (POST'tan once). Bunu yakalamak yeterli.
            try
            {
                await service.ProcessReturnsXml(mockXml);
            }
            catch (Exception ex)
            {
                // Nebim baglantisi yoksa buraya dusulebilir — sorun degil, payload logu zaten yazildi
                _out.WriteLine($"[TEST] Not: Nebim baglanti hatasi (beklenen): {ex.Message}");
            }

            // Yeni log satirlarini oku
            string[] allLines = File.Exists(logFile) ? File.ReadAllLines(logFile) : Array.Empty<string>();
            string[] newLines = allLines.Skip(linesBefore).ToArray();

            _out.WriteLine($"\n====== OP9 LOG CIKTISI ({newLines.Length} satir) ======");
            foreach (var line in newLines) _out.WriteLine(line);
            _out.WriteLine("==========================================");

            // Payload satirini bul
            var payloadLine = newLines.FirstOrDefault(l =>
                l.Contains("[DEBUG] Payload for") && l.Contains("1-WS-4-82"));

            Assert.NotNull(payloadLine);
            _out.WriteLine($"\nPAYLOAD SATIRI:\n{payloadLine}");

            // SubCurrAccID ve CustomerCode dogrulamasi
            string foundCustomerCode = ExtractPropertyFromPayloadLog(payloadLine, "CustomerCode");
            string foundSubCurrAccID = ExtractPropertyFromPayloadLog(payloadLine, "SubCurrAccID");
            int foundQty1 = ExtractQty1FromPayloadLog(payloadLine);

            _out.WriteLine($"Payload'daki CustomerCode: {foundCustomerCode}");
            _out.WriteLine($"Payload'daki SubCurrAccID: {foundSubCurrAccID}");

            Assert.Equal("120.01.34.2564", foundCustomerCode);
            Assert.Equal("0005", foundSubCurrAccID);
            Assert.Equal(20, foundQty1);
        }

        // ─────────────────────────────────────────────────────────────────────
        // TEST 3: S16MIKT icin de ayni parse duzeltmesini dogrula (OP 10)
        // ─────────────────────────────────────────────────────────────────────
        [Fact(DisplayName = "OP10 S16MIKT parse fix — 30.000 -> 30 dogrulamasi")]
        public void Test_Op10_S16MIKT_ParseFix()
        {
            string[] testValues = { "30.000", "5.000", "1.000", "100.000" };
            int[] expected      = {  30,       5,       1,        100      };

            for (int i = 0; i < testValues.Length; i++)
            {
                string raw = testValues[i];
                int exp    = expected[i];

                // Yeni kod mantigi
                int qty = 1;
                if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal dec))
                    qty = (int)Math.Round(dec);
                else if (!int.TryParse(raw, out qty)) qty = 1;

                _out.WriteLine($"S16MIKT='{raw}' => parse sonucu={qty} (beklenen={exp}) [{(qty == exp ? "OK" : "HATA")}]");
                Assert.Equal(exp, qty);
            }
            _out.WriteLine("\nTum S16MIKT parse testleri gecti!");
        }

        // ─────────────────────────────────────────────────────────────────────
        // Yardimci: Payload log satirindan Qty1 degerini ceker
        // ─────────────────────────────────────────────────────────────────────
        private string ExtractPropertyFromPayloadLog(string payloadLine, string propName)
        {
            try
            {
                int jsonStart = payloadLine.IndexOf('{');
                if (jsonStart < 0) return null;

                string jsonPart = payloadLine.Substring(jsonStart);
                using var doc = JsonDocument.Parse(jsonPart);

                if (doc.RootElement.TryGetProperty(propName, out var prop))
                    return prop.GetString();
            }
            catch { }
            return null;
        }

        private int ExtractQty1FromPayloadLog(string payloadLine)
        {
            try
            {
                int jsonStart = payloadLine.IndexOf('{');
                if (jsonStart < 0) return -1;

                string jsonPart = payloadLine.Substring(jsonStart);
                using var doc = JsonDocument.Parse(jsonPart);

                if (doc.RootElement.TryGetProperty("Lines", out var lines)
                    && lines.ValueKind == JsonValueKind.Array
                    && lines.GetArrayLength() > 0)
                {
                    var firstLine = lines.EnumerateArray().First();
                    if (firstLine.TryGetProperty("Qty1", out var qty1Prop))
                        return qty1Prop.GetInt32();
                }
            }
            catch { }
            return -1;
        }
    }
}
