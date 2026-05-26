using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using Xunit;
using Xunit.Abstractions;
using NebimToUlustransIntegrator;

namespace UlutransTests
{
    public class DispOrderTest
    {
        private readonly ITestOutputHelper _out;

        public DispOrderTest(ITestOutputHelper output)
        {
            _out = output;
            Logger.Initialize(null);
        }

        [Fact]
        public async Task TestGetDispOrder_197_WithSKU()
        {
            var client = new NebimRestClient();
            bool connected = await client.ConnectAsync();
            _out.WriteLine($"Connected: {connected}");

            var parameters = new[]
            {
                new { Name = "DispOrderNumber", Value = "1-S-4-197" },
                new { Name = "SKU", Value = "10001_6UI_M4/W6" }
            };
            string jsonResponse = await client.RunProcAsync("GetDispOrder", parameters);
            _out.WriteLine($"1-S-4-197 WITH SKU Result: {jsonResponse}");
        }

        [Fact]
        public async Task TestGetDispOrder_200_WithoutSKU()
        {
            var client = new NebimRestClient();
            bool connected = await client.ConnectAsync();
            _out.WriteLine($"Connected: {connected}");

            // First try without SKU - to see error
            var paramsNoSku = new[]
            {
                new { Name = "DispOrderNumber", Value = "1-S-4-200" }
            };
            string r1 = await client.RunProcAsync("GetDispOrder", paramsNoSku);
            _out.WriteLine($"1-S-4-200 WITHOUT SKU: {r1?.Substring(0, Math.Min(200, r1?.Length ?? 0))}");
        }
    }
}
