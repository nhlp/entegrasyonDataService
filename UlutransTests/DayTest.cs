using System;
using System.Text;
using System.Threading.Tasks;
using NebimToUlustransIntegrator;
using Xunit;

namespace UlutransTests
{
    public class DayTest
    {
        [Fact]
        public async Task Test_Days()
        {
            var soapClient = new SoapClient();
            var sb = new StringBuilder();
            
            async Task Call(int days)
            {
                DateTime startDate = DateTime.Now.Date.AddDays(-days);
                string xml = $@"<InboundDeliveryQuery xmlns="""">
    <CompanyCode>EF</CompanyCode>
    <WarehouseCode>01</WarehouseCode>
    <Status>0</Status>
    <MovementType>WMS_to_Host</MovementType>
    <StartDate>{startDate:yyyy-MM-ddTHH:mm:ss}</StartDate>
</InboundDeliveryQuery>";

                var response = await soapClient.SendSoapRequestAsync("getInboundATFList", xml);
                sb.AppendLine($"Days: {days} (No OrderNumber)");
                int len = Math.Min(response.Length, 150);
                sb.AppendLine("Response: " + response.Substring(0, len));
                sb.AppendLine("-------------");
            }

            await Call(30);
            await Call(15);
            await Call(10);
            await Call(60);
            
            throw new Exception("Finished.\n" + sb.ToString());
        }
    }
}
