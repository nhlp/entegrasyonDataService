using System;
using System.Text;
using System.Threading.Tasks;
using NebimToUlustransIntegrator;
using Xunit;

namespace UlutransTests
{
    public class DateTests
    {
        [Fact]
        public async Task Test_Dates()
        {
            var soapClient = new SoapClient();
            var sb = new StringBuilder();
            
            async Task Call(string xml)
            {
                var response = await soapClient.SendSoapRequestAsync("getInboundATFList", xml);
                sb.AppendLine("Request:\n" + xml);
                sb.AppendLine("Response:\n" + response);
                sb.AppendLine("-------------");
            }

            // Test if any of these limit the response instead of throwing 10000 errors. We will just pass the tag and nothing else.
            string[] tags = { "OrderNumber", "OrderNo", "S16SIPN", "ReceiptNumber", "InboundDeliveryNumber", "WaybillNumber", "BillNo", "DocumentNo", "RecordId", "id", "SIRA", "Id" };
            
            foreach (var tag in tags) {
                await Call($@"<InboundDeliveryQuery xmlns=""""><{tag}>1-IP-14</{tag}></InboundDeliveryQuery>");
            }
            
            throw new Exception("Finished Dates test.\n" + sb.ToString());
        }
    }
}
