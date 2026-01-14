using System;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace NebimToUlustransIntegrator
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // Initialize Logger (file only initially)
            Logger.Initialize(null);

            if (args.Contains("-auto"))
            {
                try
                {
                    Logger.Log("Starting in CLI/Auto Mode...", Logger.LogType.Info);
                    
                    // Run full cycle synchronously for CLI
                    // Since Main is void, we wrap async in Task.Run.Wait()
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
                }
            }
            else
            {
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
    }
}
