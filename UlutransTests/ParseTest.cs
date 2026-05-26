using System;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace UlutransTests
{
    public class ParseTest
    {
        [Fact]
        public void TestParse()
        {
            string xml = @"<s:Envelope xmlns:s=""http://schemas.xmlsoap.org/soap/envelope/""><s:Body><state>0</state><message>Success</message><InboundATFList xmlns:i=""http://www.w3.org/2001/XMLSchema-instance""><InboundATF><ENT016_IRS><S16SIRA>10090</S16SIRA><S16STAT>0</S16STAT></ENT016_IRS></InboundATF></InboundATFList></s:Body></s:Envelope>";
            
            var doc = XDocument.Parse(xml);
            var items = doc.Descendants().Where(x => x.Name.LocalName == "ENT016_IRS");
            Assert.Equal(1, items.Count());
        }
    }
}
