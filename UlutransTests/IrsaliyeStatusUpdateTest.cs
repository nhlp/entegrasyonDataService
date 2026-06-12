using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Linq;
using NebimToUlustransIntegrator;
using Xunit;
using Xunit.Abstractions;

namespace UlutransTests
{
    /// <summary>
    /// WMS'deki mevcut ENT009 irsaliyelerini doğru şekilde bulup
    /// statü güncellemesinin çalışıp çalışmadığını test eder.
    ///
    /// WMS'de mevcut irsaliyeler:
    ///   S09SIRA=9,  S09TESL=1-S-4-7,   S09EXIRSNO=8,  e-irsaliye=EF120250000000006
    ///   S09SIRA=11, S09TESL=1-WS-4-61, S09EXIRSNO=9,  e-irsaliye=EF120250000000008
    ///   S09SIRA=10, S09TESL=1-WS-4-62, S09EXIRSNO=10, e-irsaliye=EF120250000000007
    /// </summary>
    public class IrsaliyeStatusUpdateTest
    {
        private readonly ITestOutputHelper _out;

        public IrsaliyeStatusUpdateTest(ITestOutputHelper output)
        {
            _out = output;
            Logger.Initialize(null);
        }

        /// <summary>
        /// e-İrsaliye numarasıyla ENT009 bul → üst ENT006 S06SIRA al → S06STAT=0 yap → geri 1 al
        /// (ENT009 güncellenemez; ENT006 üzerinden yapılır)
        /// </summary>
        [Fact(DisplayName = "ADIM-1 ► e-İrsaliye EF120250000000006 → ENT006 SIRA bul → S06STAT=0 yap, geri 1 al")]
        public async Task FindAndUpdateByEwaybillNo()
        {
            const string TARGET_EWAYBILL = "EF120250000000006";
            var soap = new SoapClient();

            // ENT006 Status=1 olduğu için Status=1 ile sorgula
            string xmlPayload = $@"<OutboundDeliveryQuery xmlns="""">
                <CompanyCode>EF</CompanyCode>
                <WarehouseCode>01</WarehouseCode>
                <Status>1</Status>
            </OutboundDeliveryQuery>";

            string resp = await soap.SendSoapRequestAsync("getOutBoundDeliveryList", xmlPayload);
            Assert.False(string.IsNullOrEmpty(resp), "WMS yanıt vermedi.");

            var doc = XDocument.Parse(resp);
            var ent009Match = doc.Descendants()
                .Where(x => x.Name.LocalName == "ENT009")
                .FirstOrDefault(e =>
                    e.Elements().Any(f =>
                        f.Name.LocalName == "S09EWAYBILLNO" &&
                        f.Value.Trim().Equals(TARGET_EWAYBILL, StringComparison.OrdinalIgnoreCase)));

            Assert.NotNull(ent009Match);

            string s09sira = ent009Match.Elements()
                .FirstOrDefault(x => x.Name.LocalName == "S09SIRA")?.Value?.Trim();
            string s09stat = ent009Match.Elements()
                .FirstOrDefault(x => x.Name.LocalName == "S09STAT")?.Value?.Trim();

            _out.WriteLine($"Bulundu: e-İrsaliye={TARGET_EWAYBILL}, S09SIRA={s09sira}, S09STAT={s09stat}");
            Assert.False(string.IsNullOrEmpty(s09sira), "S09SIRA boş geldi.");

            // ENT009 <ENT009_List> wrapper içinde → Parent=ENT009_List, Parent.Parent=OutboundDelivery
            var outerDelivery = ent009Match.Ancestors()
                .FirstOrDefault(x => x.Name.LocalName == "OutboundDelivery");
            var siblingEnt006 = outerDelivery?.Elements()
                .FirstOrDefault(x => x.Name.LocalName == "ENT006");
            string ent006sira = siblingEnt006?.Elements()
                .FirstOrDefault(x => x.Name.LocalName == "S06SIRA")?.Value?.Trim();
            string ent006stat = siblingEnt006?.Elements()
                .FirstOrDefault(x => x.Name.LocalName == "S06STAT")?.Value?.Trim();
            _out.WriteLine($"ENT006 SIRA={ent006sira}, S06STAT={ent006stat}");
            Assert.False(string.IsNullOrEmpty(ent006sira), "ENT006 S06SIRA alınamadı.");

            // ENT006 → STAT=0 yap (NOT: ENT009 API ile güncellenemiyor)
            string res0 = await soap.UpdateStatusAsync("ENT006", "S06SIRA", new List<string> { ent006sira }, "S06STAT", "0");
            _out.WriteLine($"ENT006 STAT=0 güncelleme yanıtı: {res0}");
            bool ok0 = res0 != null && res0.Contains("<state>0</state>");
            _out.WriteLine(ok0 ? "✅ ENT006 STAT=0 yapıldı (OP9 tekrar okuyabilir)." : "⚠️ Yanıt beklenen formatta değil.");

            // Geri STAT=1 al (orijinal durumu koru)
            string res1 = await soap.UpdateStatusAsync("ENT006", "S06SIRA", new List<string> { ent006sira }, "S06STAT", "1");
            _out.WriteLine($"ENT006 STAT=1 geri alma yanıtı: {res1}");
            bool ok1 = res1 != null && res1.Contains("<state>0</state>");
            _out.WriteLine(ok1 ? "✅ ENT006 STAT=1'e geri alındı." : "⚠️ Geri alma yanıtı beklenen formatta değil.");
            Assert.True(ok0, "ENT006 STAT=0 güncellemesi başarısız!");
        }

        /// <summary>
        /// S09EXIRSNO (kısa irsaliye no) ile S09SIRA bul
        /// </summary>
        [Fact(DisplayName = "ADIM-2 ► S09EXIRSNO=8 ile ENT009 bul")]
        public async Task FindByExirsno()
        {
            const string TARGET_EXIRSNO = "8";
            var soap = new SoapClient();

            string xmlPayload = $@"<OutboundDeliveryQuery xmlns="""">
                <CompanyCode>EF</CompanyCode>
                <WarehouseCode>01</WarehouseCode>
                <Status>1</Status>
            </OutboundDeliveryQuery>";

            string resp = await soap.SendSoapRequestAsync("getOutBoundDeliveryList", xmlPayload);
            var doc = XDocument.Parse(resp);

            var ent009Match = doc.Descendants()
                .Where(x => x.Name.LocalName == "ENT009")
                .FirstOrDefault(e =>
                    e.Elements().Any(f =>
                        f.Name.LocalName == "S09EXIRSNO" &&
                        f.Value.Trim() == TARGET_EXIRSNO));

            Assert.NotNull(ent009Match);

            string sira = ent009Match.Elements().FirstOrDefault(x => x.Name.LocalName == "S09SIRA")?.Value?.Trim();
            string tesl = ent009Match.Elements().FirstOrDefault(x => x.Name.LocalName == "S09TESL")?.Value?.Trim();
            string stat = ent009Match.Elements().FirstOrDefault(x => x.Name.LocalName == "S09STAT")?.Value?.Trim();
            _out.WriteLine($"✅ BULUNDU: S09EXIRSNO={TARGET_EXIRSNO} → SIRA={sira}, TESL={tesl}, STAT={stat}");
        }

        /// <summary>
        /// Sevk emri numarasıyla (S09TESL) S09SIRA bul
        /// </summary>
        [Fact(DisplayName = "ADIM-3 ► Sevk Emri 1-WS-4-61 ile ENT009 bul")]
        public async Task FindBySevkEmriNo()
        {
            const string TARGET_TESL = "1-WS-4-61";
            var soap = new SoapClient();

            // Önce Status=0 sorgula (ENT006 statüsü - başlangıç durumu)
            // Sonra Status=1 ile dene
            string found_sira = null;
            string found_stat = null;

            foreach (var status in new[] { "0", "1", "" })
            {
                string statusTag = string.IsNullOrEmpty(status) ? "" : $"<Status>{status}</Status>";
                string xmlPayload = $@"<OutboundDeliveryQuery xmlns="""">
                    <CompanyCode>EF</CompanyCode>
                    <WarehouseCode>01</WarehouseCode>
                    {statusTag}
                    <OrderNo>{TARGET_TESL}</OrderNo>
                </OutboundDeliveryQuery>";

                string resp = await soap.SendSoapRequestAsync("getOutBoundDeliveryList", xmlPayload);
                if (string.IsNullOrEmpty(resp)) continue;

                XDocument doc;
                try { doc = XDocument.Parse(resp); } catch { continue; }

                var ent009Match = doc.Descendants()
                    .Where(x => x.Name.LocalName == "ENT009")
                    .FirstOrDefault(e =>
                        e.Elements().Any(f =>
                            f.Name.LocalName == "S09TESL" &&
                            f.Value.Trim().Equals(TARGET_TESL, StringComparison.OrdinalIgnoreCase)));

                if (ent009Match != null)
                {
                    found_sira = ent009Match.Elements().FirstOrDefault(x => x.Name.LocalName == "S09SIRA")?.Value?.Trim();
                    found_stat = ent009Match.Elements().FirstOrDefault(x => x.Name.LocalName == "S09STAT")?.Value?.Trim();
                    _out.WriteLine($"✅ BULUNDU (Status={status}): TESL={TARGET_TESL}, S09SIRA={found_sira}, S09STAT={found_stat}");
                    break;
                }
                else
                {
                    _out.WriteLine($"Status={status} sorgusunda bulunamadı.");
                }
            }

            Assert.False(string.IsNullOrEmpty(found_sira), $"{TARGET_TESL} için ENT009 bulunamadı.");
        }
    }
}
