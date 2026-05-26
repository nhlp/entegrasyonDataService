using System;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;
using Topshelf;

namespace NebimToUlustransIntegrator
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // Initialize Logger (file only initially)
            Logger.Initialize(null);

            // Check for Windows Service mode
            // TopShelf CLI: install, uninstall, start, stop, run
            // SCM launch: -servicename "..." -displayname "..."
            // Non-interactive: Environment.UserInteractive == false (SCM started)
            bool isServiceMode = !Environment.UserInteractive
                || args.Any(a => a.Equals("install", StringComparison.OrdinalIgnoreCase) ||
                                  a.Equals("uninstall", StringComparison.OrdinalIgnoreCase) ||
                                  a.Equals("start", StringComparison.OrdinalIgnoreCase) ||
                                  a.Equals("stop", StringComparison.OrdinalIgnoreCase) ||
                                  a.Equals("run", StringComparison.OrdinalIgnoreCase) ||
                                  a.StartsWith("-servicename", StringComparison.OrdinalIgnoreCase) ||
                                  a.StartsWith("-displayname", StringComparison.OrdinalIgnoreCase));

            if (isServiceMode)
            {
                // Run as TopShelf Windows Service
                RunAsWindowsService(args);
                return;
            }

            // Existing CLI modes
            if (args.Contains("-auto"))
            {
                try
                {
                    Logger.Log("Starting in CLI/Auto Mode...", Logger.LogType.Info);
                    
                    // Run full cycle synchronously for CLI
                    var manager = new IntegrationManager();
                    int hours = Properties.Settings.Default.LastNHours > 0 ? Properties.Settings.Default.LastNHours : 100;
                    int days = Properties.Settings.Default.LastNDays > 0 ? Properties.Settings.Default.LastNDays : 7;
                    string wh = !string.IsNullOrEmpty(Properties.Settings.Default.WarehouseCodes) ? Properties.Settings.Default.WarehouseCodes : "5";
                    Task.Run(async () => await manager.RunFullCycleAsync(hours, days, wh)).Wait();
                    
                    Logger.Log("Auto Mode Completed. Exiting.", Logger.LogType.Success);
                }
                catch (Exception ex)
                {
                    Logger.Log($"Auto Mode Failed: {ex.Message}", Logger.LogType.Error);
                    Environment.ExitCode = 1;
                }
            }
            else if (args.Contains("--test-mock-sync"))
            {
                 Logger.Log("Starting Mock Sync Test...", Logger.LogType.Info);
                 var service = new InboundIntegrationService();
                 
                 string mockXml = @"<s:Envelope xmlns:s=""http://schemas.xmlsoap.org/soap/envelope/""><s:Body><state>0</state><message>Success</message><OutboundDeliveryList xmlns:i=""http://www.w3.org/2001/XMLSchema-instance""><OutboundDelivery><ENT006><S06STAT>0</S06STAT><S06SKOD>EF</S06SKOD><S06TESL>1-S-4-7</S06TESL><S06OHTP>C34</S06OHTP><S06HKOD/><S06DEPO>01</S06DEPO><S06RSIP/><S06FIRM>12</S06FIRM><S06TFIR>12</S06TFIR><S06STTU>1</S06STTU><S06HTIP/><S06INUM>0</S06INUM><S06KAMN>20263      </S06KAMN><S06REFN/><S06IRST>20260129</S06IRST><S06IRSZ>235147</S06IRSZ><S06SSIP/><S06GBEK/><S06PLKA/><S06KONT/><S06KAMT/><S06ACIN>FLO</S06ACIN><S06FSTR i:nil=""true""/><S06RPRT/><S06NTIP/><S06YUKN>3</S06YUKN><S06PERS>-1</S06PERS><S06ITAR>20260129</S06ITAR><S06IZMN>235147</S06IZMN><S06TMTR>0</S06TMTR><S06TMZM>0</S06TMZM><S06FNAME/><S06SIRA>14</S06SIRA><S06TMSSTAT>0</S06TMSSTAT><S06ODSSTAT>0</S06ODSSTAT><S06SURUCU/><S06PLKA2/><S06IPTKOD/><S06BAGR>0</S06BAGR><S06NAGR>0</S06NAGR><S06DESI>3</S06DESI><S06HACIM>0.000003</S06HACIM><S06KIMLIKNO/><S06EXPLAKA/><S06EXSEALNO/><S06EXAGR>0</S06EXAGR><S06NAKKOD i:nil=""true""/><DAGITIM_ADRESI i:nil=""true""/></ENT006><ENT007_List><ENT007><S07STAT>0</S07STAT><S07SIRK>EF</S07SIRK><S07TESL>1-S-4-7</S07TESL><S07KALN>4</S07KALN><S07HKOD/><S07SKOD>CJ030823212</S07SKOD><S07LOTN/><S07LOTN2/><S07LOTN3/><S07MIKT>1.000</S07MIKT><S07SIMM>1.000</S07SIMM><S07TOPM>1.000</S07TOPM><S07STTU> </S07STTU><S07YUKN>3</S07YUKN><S07KNED/><S07BNED/><S07MFIFO>0</S07MFIFO><S07ITAR>20260129</S07ITAR><S07IZMN>235147</S07IZMN><S07TMTR>0</S07TMTR><S07TMZM>0</S07TMZM><S07FNAME/><S07SIRA>26</S07SIRA><S07OSMIK>1.000</S07OSMIK><MSIST i:nil=""true""/></ENT007><ENT007><S07STAT>0</S07STAT><S07SIRK>EF</S07SIRK><S07TESL>1-S-4-7</S07TESL><S07KALN>5</S07KALN><S07HKOD/><S07SKOD>CJ030823213</S07SKOD><S07LOTN/><S07LOTN2/><S07LOTN3/><S07MIKT>2.000</S07MIKT><S07SIMM>1.000</S07SIMM><S07TOPM>2.000</S07TOPM><S07STTU> </S07STTU><S07YUKN>3</S07YUKN><S07KNED/><S07BNED/><S07MFIFO>0</S07MFIFO><S07ITAR>20260129</S07ITAR><S07IZMN>235147</S07IZMN><S07TMTR>0</S07TMTR><S07TMZM>0</S07TMZM><S07FNAME/><S07SIRA>27</S07SIRA><S07OSMIK>2.000</S07OSMIK><MSIST i:nil=""true""/></ENT007></ENT007_List><ENT009_List><ENT009><S09STAT>0</S09STAT><S09TESL>1-S-4-7</S09TESL><S09SIPN/><S09HTIP>C34</S09HTIP><S09EHTP/><S09SKOD>EF</S09SKOD><S09DEPO>01</S09DEPO><S09MALIK/><S09SYIL>2026</S09SYIL><S09SNO>3</S09SNO><S09YUKN>3</S09YUKN><S09INUM>1</S09INUM><S09IRTR>20260129</S09IRTR><S09IRZM>235228</S09IRZM><S09FSTR>20260129</S09FSTR><S09PLKA/><S09CONT/><S09CONA>0.000</S09CONA><S09ATEL/><S09SOFOR i:nil=""true""/><S09NAKL/><S09USER>-1</S09USER><S09ITIP>0</S09ITIP><S09BSNO>A</S09BSNO><S09GSNS>0</S09GSNS><S09AMBSAY i:nil=""true""/><S09DESI>0</S09DESI><S09ISTR>20260129</S09ISTR><S09ISZM>235411</S09ISZM><S09TMTR>0</S09TMTR><S09TMZM>0</S09TMZM><S09FNAME/><S09TMSSTAT>0</S09TMSSTAT><S09TMSTESSTAT>0</S09TMSTESSTAT><S09TMSTESTAR>0</S09TMSTESTAR><S09SIRA>9</S09SIRA><S09NAKTIPI/><S09ATIPI/><S09EXIRSNO>8</S09EXIRSNO><S09EWAYBILLNO>EF120250000000006</S09EWAYBILLNO><S09SEVKTIPI i:nil=""true""/><S09BRUTAGR>0.000</S09BRUTAGR><S09GUID i:nil=""true""/></ENT009></ENT009_List></OutboundDelivery></OutboundDeliveryList></s:Body></s:Envelope>";
                 
                 Task.Run(async () => await service.ProcessReturnsXml(mockXml)).Wait();
                 Console.WriteLine("MOCK_TEST_COMPLETED");
            }
            else if (args.Contains("--debug-sp"))
            {
                Logger.Log("Starting SP Debug...", Logger.LogType.Info);
                var client = new NebimRestClient();
                Task.Run(async () =>
                {
                    if (await client.ConnectAsync())
                    {
                        string order = "1-IP-7";
                        string sku = "10001014M6/W8";

                        Console.WriteLine($"[DEBUG] Testing GetDispOrder for Order: {order}, SKU: {sku}");
                        var p1 = new[] { new { Name = "DispOrderNumber", Value = order }, new { Name = "SKU", Value = sku } };
                        var r1 = await client.RunProcAsync("GetDispOrder", p1);
                        Console.WriteLine($"[DEBUG] GetDispOrder Result: {r1}");

                        Console.WriteLine($"[DEBUG] Testing GetASN for Order: {order}, SKU: {sku}");
                        var p2 = new[] { new { Name = "OrderAsnNumber", Value = order }, new { Name = "SKU", Value = sku } };
                        var r2 = await client.RunProcAsync("GetASN", p2);
                        Console.WriteLine($"[DEBUG] GetASN Result: {r2}");
                    }
                    else Console.WriteLine("Connect Failed");
                }).Wait();
            }
            else if (args.Contains("--test-nebim-connect"))
            {
                 Logger.Log("Starting Nebim Connection Test...", Logger.LogType.Info);
                 var service = new InboundIntegrationService();
                 bool success = Task.Run(async () => await service.VerifyNebimConnection()).GetAwaiter().GetResult();
                 if (success) 
                     Console.WriteLine("TEST_RESULT: SUCCESS");
                 else 
                     Console.WriteLine("TEST_RESULT: FAILURE");
            }
            else
            {
                // Default: Run Windows Forms UI
                try
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.Run(new MainForm());
                }
                catch (Exception ex)
                {
                    string msg = $"CRITICAL STARTUP ERROR: {ex.Message}\nStack Trace: {ex.StackTrace}";
                    Logger.Log(msg, Logger.LogType.Error);
                    MessageBox.Show(msg, "Startup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        /// <summary>
        /// Configure and run the application as a Windows Service using TopShelf
        /// </summary>
        private static void RunAsWindowsService(string[] args)
        {
            try
            {
                var exitCode = HostFactory.Run(config =>
                {
                    config.Service<NebimIntegrationService>(service =>
                    {
                        service.ConstructUsing(name => new NebimIntegrationService(intervalMinutes: 10));
                        service.WhenStarted(s => s.Start());
                        service.WhenStopped(s => s.Stop());
                    });

                    config.RunAsLocalSystem();
                    config.SetServiceName("NebimIntegrationService");
                    config.SetDisplayName("Nebim-Ulutrans Integration Service");
                    config.SetDescription("Automatically runs Nebim-Ulutrans WMS integration every 10 minutes");

                    config.StartAutomatically();
                    config.EnableServiceRecovery(recovery =>
                    {
                        recovery.RestartService(delayInMinutes: 1);
                        recovery.RestartService(delayInMinutes: 5);
                        recovery.RestartService(delayInMinutes: 10);
                        recovery.SetResetPeriod(days: 1);
                    });
                });

                int exitCodeValue = (int)Convert.ChangeType(exitCode, exitCode.GetTypeCode());
                Environment.ExitCode = exitCodeValue;
            }
            catch (Exception ex)
            {
                Logger.Log($"Service host failed: {ex.Message}", Logger.LogType.Error);
                Environment.ExitCode = 1;
            }
        }
    }
}
