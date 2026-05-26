using System;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;
using NebimToUlustransIntegrator;

namespace UlutransTests
{
    public class FinalTest
    {
        private readonly ITestOutputHelper _out;
        public FinalTest(ITestOutputHelper output) { _out = output; Logger.Initialize(null); }

        [Fact]
        public async Task UpdateSpecificSiras()
        {
            var soapClient = new SoapClient();
            try {
                // SIRA 1056 -> 1-WS-4-234
                string resp1 = await soapClient.UpdateStatusAsync("ENT006", "S06SIRA", new System.Collections.Generic.List<string> { "1056" }, "S06STAT", "1");
                _out.WriteLine($"1-WS-4-234 SIRA 1056 Update: {resp1}");
                
                // SIRA 1169 -> 1-WS-4-117-1
                string resp2 = await soapClient.UpdateStatusAsync("ENT006", "S06SIRA", new System.Collections.Generic.List<string> { "1169" }, "S06STAT", "1");
                _out.WriteLine($"1-WS-4-117-1 SIRA 1169 Update: {resp2}");
            } catch(Exception e) {
                _out.WriteLine($"Error: {e.Message}");
            }
        }
    }
}
