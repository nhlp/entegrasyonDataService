using System;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;
using NebimToUlustransIntegrator;

namespace UlutransTests
{
    /// <summary>
    /// 1-WS-6-158 ve 1-WS-6-159 siparişlerinin Ulutrans getOutBoundDeliveryList'te
    /// olup olmadığını ve S09ISTR tarihini kontrol eder.
    /// </summary>
    public class WsShippingDateTest
    {
        private readonly ITestOutputHelper _out;
        public WsShippingDateTest(ITestOutputHelper output) => _out = output;

        [Fact(DisplayName = "Ulutrans OutBound → 1-WS-6-158 / 1-WS-6-159 ve S09ISTR kontrolü")]
        public async Task CheckWsOrdersInOutboundDelivery()
        {
            // Ulutrans'tan getOutBoundDeliveryList çek
            var soap = new SoapClient();

            // Status boş = tüm durumlari getir, ya da 0 = işlenmemiş
            string xmlPayload = @"<OutboundDeliveryQuery xmlns="""">
                <CompanyCode>EF</CompanyCode>
                <WarehouseCode>01</WarehouseCode>
            </OutboundDeliveryQuery>";

            _out.WriteLine("=== Ulutrans'tan OutBound Delivery listesi çekiliyor (tüm statüler) ===");
            
            string response;
            try
            {
                response = await soap.SendSoapRequestAsync("getOutBoundDeliveryList", xmlPayload);
            }
            catch (Exception ex)
            {
                _out.WriteLine($"HATA: {ex.Message}");
                return;
            }

            // 1-WS-6-158 var mı?
            bool has158 = response.Contains("1-WS-6-158");
            bool has159 = response.Contains("1-WS-6-159");

            _out.WriteLine($"1-WS-6-158 bulundu: {has158}");
            _out.WriteLine($"1-WS-6-159 bulundu: {has159}");

            // S09ISTR değerlerini bul
            if (has158 || has159)
            {
                // XML'den S09ISTR değerlerini çıkar
                var doc = System.Xml.Linq.XDocument.Parse(response);
                var deliveries = doc.Descendants().Where(x => x.Name.LocalName == "OutboundDelivery");

                foreach (var delivery in deliveries)
                {
                    var ent007List = delivery.Descendants().Where(x => x.Name.LocalName == "ENT007");
                    var teslNos = ent007List.Select(e => e.Descendants().FirstOrDefault(x => x.Name.LocalName == "S07TESL")?.Value).Distinct();
                    
                    bool isRelevant = teslNos.Any(t => t == "1-WS-6-158" || t == "1-WS-6-159");
                    if (!isRelevant) continue;

                    var ent009 = delivery.Descendants().FirstOrDefault(x => x.Name.LocalName == "ENT009");
                    string s09istr = ent009?.Descendants().FirstOrDefault(x => x.Name.LocalName == "S09ISTR")?.Value ?? "(YOK)";
                    string s09fstr = ent009?.Descendants().FirstOrDefault(x => x.Name.LocalName == "S09FSTR")?.Value ?? "(YOK)";
                    string s06tesl = delivery.Descendants().FirstOrDefault(x => x.Name.LocalName == "S06TESL")?.Value ?? "?";
                    string s06stat = delivery.Descendants().FirstOrDefault(x => x.Name.LocalName == "S06STAT")?.Value ?? "?";

                    _out.WriteLine($"\n=== Delivery: S06TESL={s06tesl}, S06STAT={s06stat} ===");
                    _out.WriteLine($"  S09ISTR (ShippingDate)  = {s09istr}");
                    _out.WriteLine($"  S09FSTR (FaturaTarihi)  = {s09fstr}");
                    
                    // Tüm ENT009 alanlarını listele
                    if (ent009 != null)
                    {
                        _out.WriteLine("  --- Tüm ENT009 alanları ---");
                        foreach (var el in ent009.Elements())
                        {
                            _out.WriteLine($"  {el.Name.LocalName} = {el.Value}");
                        }
                    }
                    else
                    {
                        _out.WriteLine("  ⚠️ ENT009 BÖLÜMÜ YOK!");
                    }

                    // İlgili S07TESL'leri listele
                    _out.WriteLine("  --- S07TESL değerleri ---");
                    foreach (var t in teslNos)
                        _out.WriteLine($"    {t}");
                }
            }
            else
            {
                _out.WriteLine("\n⚠️ 1-WS-6-158 ve 1-WS-6-159 Ulutrans OutBound Delivery listesinde BULUNAMADI!");
                _out.WriteLine("Bu siparişler henüz irsaliye olarak oluşturulmamış veya farklı bir WarehouseCode/CompanyCode ile getirilebilir.");
                
                // Belki farklı warehouse? 5 deneyelim
                _out.WriteLine("\n=== WarehouseCode=5 ile tekrar deneniyor ===");
                string xmlPayload2 = @"<OutboundDeliveryQuery xmlns="""">
                    <CompanyCode>EF</CompanyCode>
                    <WarehouseCode>5</WarehouseCode>
                </OutboundDeliveryQuery>";

                try
                {
                    string response2 = await soap.SendSoapRequestAsync("getOutBoundDeliveryList", xmlPayload2);
                    bool has158_wh5 = response2.Contains("1-WS-6-158");
                    bool has159_wh5 = response2.Contains("1-WS-6-159");
                    _out.WriteLine($"WarehouseCode=5 → 1-WS-6-158 bulundu: {has158_wh5}");
                    _out.WriteLine($"WarehouseCode=5 → 1-WS-6-159 bulundu: {has159_wh5}");
                }
                catch (Exception ex2)
                {
                    _out.WriteLine($"WarehouseCode=5 HATA: {ex2.Message}");
                }
            }
        }
    }
}
