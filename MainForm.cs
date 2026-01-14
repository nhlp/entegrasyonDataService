using System;
using System.Drawing;
using System.Windows.Forms;
using NebimToUlustransIntegrator.Properties;

namespace NebimToUlustransIntegrator
{
    public partial class MainForm : Form
    {
        private IntegrationManager _manager;
        public static MainForm? Instance { get; private set; }

        public string GetManualWarehouseCode()
        {
             // Must be called on UI thread ideally, or use Invoke if needed. 
             // Since integration manager runs on tasks captured from UI context, simple access might work 
             // providing no cross-thread collision. For safety, we can use Invoke.
             if (this.InvokeRequired)
             {
                 return (string)this.Invoke(new Func<string>(() => txtWarehouseManual.Text));
             }
             return txtWarehouseManual.Text;
        }

        public string GetManualCompanyCode()
        {
             if (this.InvokeRequired)
             {
                 return (string)this.Invoke(new Func<string>(() => txtCompanyManual.Text));
             }
             return txtCompanyManual.Text;
        }

        public string GetManualMovementType()
        {
             if (this.InvokeRequired)
             {
                 return (string)this.Invoke(new Func<string>(() => txtMovementManual.Text));
             }
             return txtMovementManual.Text;
        }

        public MainForm()
        {
            InitializeComponent();
            Instance = this;
            _manager = new IntegrationManager();
            
            // Connect Logger to UI
            Logger.Initialize(rtbLog);
            Logger.Log("Application Started (GUI Mode).");

            LoadSettings();
            CreateOperationButtons();

            // Events
            btnSaveSettings.Click += BtnSaveSettings_Click;
            chkAutoTimer.CheckedChanged += ChkAutoTimer_CheckedChanged;
            nudInterval.ValueChanged += NudInterval_ValueChanged;
            autoTimer.Tick += AutoTimer_Tick;
            btnClearLog.Click += BtnClearLog_Click;

            // Wire up new ATF Button
            if (btnGetAtf != null)
            {
               btnGetAtf.Click += async (s, e) => {
                   btnGetAtf.Enabled = false;
                   Cursor = Cursors.WaitCursor;
                   try 
                   {
                        string company = txtAtfCompany.Text.Trim();
                        string wh = txtAtfWarehouse.Text.Trim();
                        // Fallback to manual movement text if specific control is missing
                        string mov = txtMovementManual?.Text.Trim() ?? "WMS_to_Host"; 
                        
                        string status = cmbAtfStatus.SelectedItem?.ToString() ?? "";
                        if (status.Contains("(")) status = status.Substring(0, 1); // Extract "0" from "0 (New)"
                        
                        string order = txtAtfOrder.Text.Trim();
                        
                        // We pass "false" for previewOnly if clicked "Get"
                       await _manager.RunGetATFListAsync("Get Inbound ATF", "getInboundATFList", company, wh, status, mov, order, false);
                   }
                   finally
                   {
                        Cursor = Cursors.Default;
                        if (btnGetAtf != null) btnGetAtf.Enabled = true;
                   }
               };
            }

            // Wire up new Outbound Button
            if (btnGetOutbound != null)
            {
               btnGetOutbound.Click += async (s, e) => {
                   btnGetOutbound.Enabled = false;
                   Cursor = Cursors.WaitCursor;
                   try 
                   {
                        string company = txtAtfCompany.Text.Trim();
                        string wh = txtAtfWarehouse.Text.Trim();
                        string status = cmbAtfStatus.SelectedItem?.ToString() ?? "";
                        if (status.Contains("All") || status.Contains("Hepsi")) status = "";
                        else if (status.Contains("(")) status = status.Substring(0, 1); 
                        
                        // Default to manual movement type or fallback
                        string mov = txtMovementManual?.Text.Trim() ?? "WMS_to_Host"; 

                        int days = (int)Math.Max(1, nudDaysManual.Value);
                        await _manager.RunGetOutboundListAsync(company, wh, status, mov, days, previewOnly: false);
                   }
                   finally
                   {
                        Cursor = Cursors.Default;
                        if (btnGetOutbound != null) btnGetOutbound.Enabled = true;
                   }
               };
            }
        }

        private void LoadSettings()
        {
            txtSqlConn.Text = ConfigManager.Instance.SqlConnectionString;
            txtApiUrl.Text = ConfigManager.Instance.ApiUrl;
            txtApiUser.Text = ConfigManager.Instance.ApiUsername;
            txtApiPass.Text = ConfigManager.Instance.ApiPassword;
            txtWarehouse.Text = ConfigManager.Instance.WarehouseCodes;
            nudHours.Value = ConfigManager.Instance.LastNHours > 0 ? ConfigManager.Instance.LastNHours : 100;
            nudHoursManual.Value = nudHours.Value;
            txtWarehouseManual.Text = ConfigManager.Instance.WarehouseCodes;

            nudDays.Value = ConfigManager.Instance.LastNDays > 0 ? ConfigManager.Instance.LastNDays : 7;
            nudDaysManual.Value = nudDays.Value;

            txtCompanyManual.Text = ConfigManager.Instance.CompanyCode;
            
            // Default 60 if 0
            // TimerInterval is not in ConfigManager (it is purely UI setting), so keep Settings.Default
            int interval = Settings.Default.TimerInterval;
            if (interval <= 0) interval = 60;
            nudInterval.Value = interval;
            autoTimer.Interval = interval * 60 * 1000;
        }

        private void BtnSaveSettings_Click(object? sender, EventArgs e)
        {
            Settings.Default.SqlConnectionString = txtSqlConn.Text;
            Settings.Default.ApiUrl = txtApiUrl.Text;
            Settings.Default.ApiUsername = txtApiUser.Text;
            Settings.Default.ApiPassword = txtApiPass.Text;
            Settings.Default.WarehouseCodes = txtWarehouse.Text;
            Settings.Default.LastNHours = (int)nudHours.Value;
            Settings.Default.LastNDays = (int)nudDays.Value;
            Settings.Default.TimerInterval = (int)nudInterval.Value;
            Settings.Default.Save();
            
            // Update Active Config Manager from UI controls so session reflects changes immediately
            ConfigManager.Instance.SqlConnectionString = txtSqlConn.Text;
            ConfigManager.Instance.ApiUrl = txtApiUrl.Text;
            ConfigManager.Instance.ApiUsername = txtApiUser.Text;
            ConfigManager.Instance.ApiPassword = txtApiPass.Text;
            ConfigManager.Instance.WarehouseCodes = txtWarehouse.Text;
            ConfigManager.Instance.LastNHours = (int)nudHours.Value;
            ConfigManager.Instance.LastNDays = (int)nudDays.Value;

            Logger.Log("Settings Saved.", Logger.LogType.Success);
        }

        private void BtnClearLog_Click(object? sender, EventArgs e)
        {
            rtbLog.Clear();
        }

 private void CreateOperationButtons()
        {
            pnlOperations.Controls.Clear(); // Önce temizleyelim

            // İşlemleri tanımla
            var ops = new[]
            {
                new { Title = "1. Firm Master", Table = "ENT002", Method = "addFirmMaster", Data = new Func<int, object>(h => new DataService().GetFirmMasterTable(h)) },
                new { Title = "2. Firm Address", Table = "ENT002_ADR", Method = "addFirmAddress", Data = new Func<int, object>(h => new DataService().GetFirmAddressTable(h)) },
                new { Title = "3. Product Master", Table = "ENT004", Method = "addSKUMaster", Data = new Func<int, object>(h => new DataService().GetProductTable(h)) },
                new { Title = "4. Product Barcode", Table = "ENT003", Method = "addSKUBarcode", Data = new Func<int, object>(h => new DataService().GetBarcodeTable(h)) },
                new { Title = "5. Product Prop", Table = "ENT004_PROP", Method = "addSKUProp", Data = new Func<int, object>(h => new DataService().GetProductPropTable(h)) },
                new { Title = "6. Product Tree", Table = "ENT004PL", Method = "addSKUProductTree", Data = new Func<int, object>(h => new DataService().GetProductTreeTable(h)) },
                new { Title = "7. Inbound Order", Table = "", Method = "addInboundOrder", Data = (Func<int, object>)null }, // XML Özel
                new { Title = "8. Outbound Order", Table = "", Method = "addOutboundOrder", Data = (Func<int, object>)null }, // XML Özel
            };

            for (int i = 0; i < ops.Length; i++)
            {
                var op = ops[i];
                int index = i;

                AddOpButton(op.Title, index, async (preview) => {
                    if (op.Method == "addInboundOrder") // Inbound
                    {
                        // Inbound
                        int days = Math.Max(1, (int)nudDaysManual.Value);
                        await _manager.RunSingleXmlOperationAsync(op.Title, () => new DataService().GetInboundOrderXml(days, txtWarehouseManual.Text), op.Method, preview);
                    }
                    else if (op.Method == "addOutboundOrder") // Outbound
                    {
                        int days = Math.Max(1, (int)nudDaysManual.Value);
                        await _manager.RunSingleXmlOperationAsync(op.Title, () => new DataService().GetOutboundOrderXml(days, txtWarehouseManual.Text), op.Method, preview);
                    }
                    else // Table based
                    {
                         await _manager.RunSingleTableOperationAsync(op.Title, op.Table, op.Method, 
                            () => (System.Data.DataTable)op.Data((int)nudHoursManual.Value), preview);
                    }
                });
            }

            // Clear Log Butonunu Panele ekle
            btnClearLog.Margin = new Padding(10, 32, 10, 10); // Align with buttons inside GroupBoxes
            pnlOperations.Controls.Add(btnClearLog);
        }

        private void AddOpButton(string title, int index, Func<bool, System.Threading.Tasks.Task> action)
        {
            // Determine button text based on Title or Index
            string sendText = title.Contains("Get Inbound ATF") ? "📥 Get" : "📤 Send";

            GroupBox grpEvent = new GroupBox
            {
                Text = title,
                Size = new Size(220, 75),
                Font = new Font("Segoe UI Semibold", 9F),
                ForeColor = Color.FromArgb(40, 50, 70),
                Margin = new Padding(10)
            };

            Button btnSend = new Button
            {
                Text = sendText,
                Location = new Point(10, 25),
                Size = new Size(95, 35),
                BackColor = Color.FromArgb(46, 204, 113),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnSend.FlatAppearance.BorderSize = 0;
            btnSend.Click += async (s, e) => {
                btnSend.Enabled = false;
                lblStatus.Text = $"⏳ Running {title}...";
                await action(false);
                lblStatus.Text = "✅ Ready";
                btnSend.Enabled = true;
            };

            Button btnPreview = new Button
            {
                Text = "👁️ Preview",
                Location = new Point(115, 25),
                Size = new Size(95, 35),
                BackColor = Color.FromArgb(52, 152, 219),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnPreview.FlatAppearance.BorderSize = 0;
            btnPreview.Click += async (s, e) => {
                btnPreview.Enabled = false;
                lblStatus.Text = $"👁️ Previewing {title}...";
                await action(true);
                lblStatus.Text = "✅ Ready";
                btnPreview.Enabled = true;
            };

            grpEvent.Controls.Add(btnSend);
            grpEvent.Controls.Add(btnPreview);

            pnlOperations.Controls.Add(grpEvent);
        }

        private void ChkAutoTimer_CheckedChanged(object? sender, EventArgs e)
        {
            autoTimer.Enabled = chkAutoTimer.Checked;
            string status = chkAutoTimer.Checked 
                ? $"⏱️ Auto-Timer Enabled (Every {nudInterval.Value} mins)" 
                : "⏹️ Auto-Timer Disabled";
            
            Logger.Log(status, Logger.LogType.Info);
            lblStatus.Text = status;
        }

        private void NudInterval_ValueChanged(object? sender, EventArgs e)
        {
            autoTimer.Interval = (int)nudInterval.Value * 60 * 1000;
            if (chkAutoTimer.Checked)
            {
               Logger.Log($"Interval update to {nudInterval.Value} mins", Logger.LogType.Info);
            }
        }

        private async void AutoTimer_Tick(object? sender, EventArgs e)
        {
            Logger.Log("Auto-Timer Triggered.", Logger.LogType.Info);
            lblStatus.Text = "🔄 Auto-Cycle Running...";

            // Determine Hours (Auto uses Settings)
            int hours = Settings.Default.LastNHours > 0 ? Settings.Default.LastNHours : 100;

            // Determine Days (Auto uses Settings)
            int days = Settings.Default.LastNDays > 0 ? Settings.Default.LastNDays : 7;

            // Determine Warehouse (Auto uses Settings)
            string warehouses = !string.IsNullOrEmpty(Settings.Default.WarehouseCodes) 
                ? Settings.Default.WarehouseCodes 
                : "5"; // Default provided by user

            await _manager.RunFullCycleAsync(hours, days, warehouses);
            lblStatus.Text = $"✅ Last Run: {DateTime.Now:HH:mm}. Next Run in {nudInterval.Value} mins.";
        }
    }
}
