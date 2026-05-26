using System;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using NebimToUlustransIntegrator;
using Xunit;

namespace UlutransTests
{
    public class InboundATFTests
    {
        [Fact]
        public async Task Test_GetInboundATFList_Combinations()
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

            // 1. Just the Order Number
            await Call(@"<InboundDeliveryQuery xmlns=""""><OrderNumber>1-IP-14</OrderNumber></InboundDeliveryQuery>");

            // 2. Order Number + WH 01
            await Call(@"<InboundDeliveryQuery xmlns=""""><WarehouseCode>01</WarehouseCode><OrderNumber>1-IP-14</OrderNumber></InboundDeliveryQuery>");

            // 3. Status 0 + Order
            await Call(@"<InboundDeliveryQuery xmlns=""""><WarehouseCode>01</WarehouseCode><Status>0</Status><OrderNumber>1-IP-14</OrderNumber></InboundDeliveryQuery>");

            // 4. Status 1 + Order
            await Call(@"<InboundDeliveryQuery xmlns=""""><WarehouseCode>01</WarehouseCode><Status>1</Status><OrderNumber>1-IP-14</OrderNumber></InboundDeliveryQuery>");

            throw new Exception("RESULTS:\n" + sb.ToString());
        }
    }
}
