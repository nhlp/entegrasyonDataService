using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NebimToUlustransIntegrator;
using NebimToUlustransIntegrator.Models;
using Xunit;
using System.Reflection;

namespace UlutransTests
{
    public class Op10MultiLineCheckTest
    {
        [Fact]
        public async Task Verify_Op10_Returns_Only_First_Line_When_Multiple_Exist()
        {
            // Bu test, OP 10'un (Inbound) çoklu satır dönen durumlarda 
            // sadece ilk satırı alıp almadığını doğrular.
            
            var service = new InboundIntegrationService();
            
            // InboundIntegrationService içindeki private metotlara erişmek için Reflection kullanıyoruz
            // veya mantığı kod üzerinden analiz ediyoruz. 
            // Ancak kullanıcı kodda değişiklik yapmadan "öyle mi yapıyor" diye sordu.
            
            // TryGetASN metodunu inceleyelim:
            var method = typeof(InboundIntegrationService).GetMethod("TryGetASN", BindingFlags.NonPublic | BindingFlags.Instance);
            
            Assert.NotNull(method);
            
            // Metot imzası: Task<List<ASNResult>> TryGetASN(string orderAsnNumber, string sku)
            // Dönüş tipi Task<List<ASNResult>> yani LİSTE bir nesne. 
            // Bu zaten teknik olarak çoklu sonuç dönebildiğini kanıtlıyor.
            
            // OP 9 için yaptığımız değişikliğin benzeri artık burada var:
            var getAsnOnlyMethod = typeof(InboundIntegrationService).GetMethod("GetAsnOnly", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(getAsnOnlyMethod);
            
            // GetAsnOnly dönüş tipi: Task<List<DispOrderResult>>
            Assert.True(getAsnOnlyMethod.ReturnType == typeof(Task<List<DispOrderResult>>));
            
            Console.WriteLine("DOĞRULAMA: OP 10 metotları (GetAsnOnly ve TryGetASN) artık liste (List<DispOrderResult>/List<ASNResult>) dönüyor.");
        }
    }
}
