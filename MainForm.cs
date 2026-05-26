using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using NebimToUlustransIntegrator.Properties;

namespace NebimToUlustransIntegrator
{
    public partial class MainForm : Form
    {
        private IntegrationManager _manager;
        public static MainForm? Instance { get; private set; }

        // Progress tracking
        private DateTime _operationStartTime;
        private System.Threading.Timer? _progressTimer;
        
        // FlowThrough control
        private CheckBox chkSendFlowThrough;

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

        public Func<bool>? GetFlowThroughEnabled
        {
            get
            {
                if (chkSendFlowThrough == null) return null;
                return () =>
                {
                    if (this.InvokeRequired)
                    {
                        return (bool)this.Invoke(new Func<bool>(() => chkSendFlowThrough.Checked));
                    }
                    return chkSendFlowThrough.Checked;
                };
            }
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
            btnTogglePassword.Click += BtnTogglePassword_Click;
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

            // Add FlowThrough checkbox to UI (next to Clear Log button)
            chkSendFlowThrough = new CheckBox
            {
                Text = "📦 Send FlowThrough",
                Location = new System.Drawing.Point(700, 22),
                AutoSize = true,
                Checked = ConfigManager.Instance.EnableFlowThrough, // Managed by config now
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(60, 60, 60)
            };
            chkSendFlowThrough.CheckedChanged += (s, e) => {
                ConfigManager.Instance.EnableFlowThrough = chkSendFlowThrough.Checked;
                ConfigManager.SaveConfig();
            };
            grpParamsAuto.Controls.Add(chkSendFlowThrough);

            // Ensure pnlOperations captures focus for scrolling
            pnlOperations.MouseEnter += (s, e) => { pnlOperations.Focus(); };

            // ═══ STATÜ DÜZENLEME PANELİ ═══
            var grpStatusReset = new GroupBox
            {
                Text = "🔄 Statü Düzenleme (Ulustrans WMS)",
                Size = new Size(480, 210),
                Font = new Font("Segoe UI Semibold", 9F),
                ForeColor = Color.FromArgb(40, 50, 70),
                Margin = new Padding(10)
            };

            var lblResetInfo = new Label
            {
                Text = "S06SIRA veya Sipariş Numarası girin:",
                Location = new Point(10, 22),
                AutoSize = true,
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.Gray
            };

            var txtResetOrders = new TextBox
            {
                Location = new Point(10, 40),
                Size = new Size(220, 130),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Consolas", 9F),
                PlaceholderText = "SIRA(738) veya\nSİPARİŞ(1-S-4-196)"
            };

            var cmbResetTable = new ComboBox
            {
                Location = new Point(240, 40),
                Size = new Size(230, 25),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 8F)
            };
            cmbResetTable.Items.AddRange(new object[] { "ENT006 (Op 9)", "ENT016_IRS (Op 10)" });
            cmbResetTable.SelectedIndex = 0;

            var lblTable = new Label
            {
                Text = "Tablo:",
                Location = new Point(240, 22),
                AutoSize = true,
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.Gray
            };

            var btnResetStatus = new Button
            {
                Text = "🔄 SIRA->0",
                Location = new Point(240, 75),
                Size = new Size(110, 45),
                BackColor = Color.FromArgb(230, 126, 34),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 9F)
            };
            btnResetStatus.FlatAppearance.BorderSize = 0;

            var btnResetByOrder = new Button
            {
                Text = "🔍 SipNo->0",
                Location = new Point(240, 125),
                Size = new Size(110, 45),
                BackColor = Color.FromArgb(52, 152, 219),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 9F)
            };
            btnResetByOrder.FlatAppearance.BorderSize = 0;

            var btnSetToOneStatus = new Button
            {
                Text = "✅ SIRA->1",
                Location = new Point(360, 75),
                Size = new Size(110, 45),
                BackColor = Color.FromArgb(46, 204, 113),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 9F)
            };
            btnSetToOneStatus.FlatAppearance.BorderSize = 0;

            var btnSetToOneByOrder = new Button
            {
                Text = "✅ SipNo->1",
                Location = new Point(360, 125),
                Size = new Size(110, 45),
                BackColor = Color.FromArgb(39, 174, 96),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 9F)
            };
            btnSetToOneByOrder.FlatAppearance.BorderSize = 0;

            Func<string, Button, string, bool, System.Threading.Tasks.Task> processStatusUpdateAsync = async (targetStatus, btn, originalText, isSiraInput) =>
            {
                string orderText = txtResetOrders.Text.Trim();
                if (string.IsNullOrEmpty(orderText))
                {
                    MessageBox.Show("Lütfen en az bir Sipariş veya SIRA numarası girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var inputs = orderText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                                      .Select(o => o.Trim())
                                      .Where(o => !string.IsNullOrEmpty(o))
                                      .ToList();

                if (inputs.Count == 0) return;

                string rawTable = cmbResetTable.SelectedItem?.ToString() ?? "ENT006";
                string tableName = rawTable.Contains("ENT016_IRS") ? "ENT016_IRS" : "ENT006";
                string idFieldForUpdate = (tableName == "ENT016_IRS") ? "S16SIRA" : "S06SIRA";
                string statusField = (tableName == "ENT016_IRS") ? "S16STAT" : "S06STAT";

                var confirm = MessageBox.Show(
                    $"Aşağıdaki {inputs.Count} kaydın statüsü WMS'de ({targetStatus}) yapılacaktır:\n\n" +
                    string.Join("\n", inputs) +
                    $"\n\nTablo: {tableName}",
                    "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (confirm != DialogResult.Yes) return;

                btn.Enabled = false;
                btn.Text = "⏳ İşleniyor...";
                try
                {
                    var soapClient = new SoapClient();
                    Logger.Log($"[STATÜ GÜNCELLEME] {tableName} - Kayıtlar için Canlı API'den güncel satır SIRA numaraları aranıyor...", Logger.LogType.Info);

                    string company = ConfigManager.Instance.CompanyCode; if (string.IsNullOrEmpty(company)) company = "EF";
                    string wh = txtWarehouse.Text.Trim(); if (string.IsNullOrEmpty(wh)) wh = "01";
                    
                    foreach (var input in inputs)
                    {
                        string searchOrder = input;

                        // Akıllı Dönüştürme: Eğer '-' içermiyorsa veya SIRA butonu kullanıldıysa, Sipariş Numarasını bul!
                        if (!searchOrder.Contains("-"))
                        {
                            string mappedOrder = null;
                            try
                            {
                                using (var conn = new System.Data.SqlClient.SqlConnection(ConfigManager.Instance.SqlConnectionString))
                                {
                                    await conn.OpenAsync();
                                    string sql = tableName == "ENT016_IRS" 
                                        ? "SELECT TOP 1 S16SIPN FROM ENT016_IRS WHERE S16SIRA = @sira"
                                        : "SELECT TOP 1 S06TESL FROM ENT006 WHERE S06SIRA = @sira";
                                    using (var cmd = new System.Data.SqlClient.SqlCommand(sql, conn))
                                    {
                                        cmd.Parameters.AddWithValue("@sira", input);
                                        mappedOrder = (await cmd.ExecuteScalarAsync())?.ToString()?.Trim();
                                    }
                                }
                            }
                            catch { }

                            if (string.IsNullOrEmpty(mappedOrder))
                                mappedOrder = TryFindOrderNumberFromLogs(input);

                            if (!string.IsNullOrEmpty(mappedOrder))
                            {
                                searchOrder = mappedOrder;
                                Logger.Log($"[STATÜ GÜNCELLEME] Sıra/ID {input} için sipariş bulundu: {searchOrder}", Logger.LogType.Info);
                            }
                        }

                        var searchTargets = new System.Collections.Generic.List<(string rootTag, string method, string C, string W, string orderTag)>();
                        if (tableName == "ENT006")
                        {
                            searchTargets.Add(("OutboundDeliveryQuery", "getOutBoundDeliveryList", company, wh, "OrderNo"));
                            searchTargets.Add(("OutboundDeliveryQuery", "getOutBoundDeliveryList", company, wh, "OrderNumber"));
                            if (company != "EF" || wh != "01") 
                            {
                                searchTargets.Add(("OutboundDeliveryQuery", "getOutBoundDeliveryList", "EF", "01", "OrderNo"));
                                searchTargets.Add(("OutboundDeliveryQuery", "getOutBoundDeliveryList", "EF", "01", "OrderNumber"));
                            }
                        }
                        else
                        {
                            // Op 10 Inbound her zaman getInboundATFList kullanır (Sorgula mantığında olduğu gibi)
                            searchTargets.Add(("InboundDeliveryQuery", "getInboundATFList", company, wh, "OrderNo"));
                            searchTargets.Add(("InboundDeliveryQuery", "getInboundATFList", company, wh, "OrderNumber"));
                            searchTargets.Add(("InboundATFQuery", "getInboundATFList", company, wh, "OrderNo"));
                            searchTargets.Add(("InboundATFQuery", "getInboundATFList", company, wh, "OrderNumber"));
                            
                            if (company != "EF" || wh != "01")
                            {
                                searchTargets.Add(("InboundDeliveryQuery", "getInboundATFList", "EF", "01", "OrderNo"));
                                searchTargets.Add(("InboundDeliveryQuery", "getInboundATFList", "EF", "01", "OrderNumber"));
                                searchTargets.Add(("InboundATFQuery", "getInboundATFList", "EF", "01", "OrderNo"));
                                searchTargets.Add(("InboundATFQuery", "getInboundATFList", "EF", "01", "OrderNumber"));
                            }
                        }

                        var foundSiras = new System.Collections.Generic.List<string>();
                        
                        int qDays = ConfigManager.Instance.LastNDays > 0 ? ConfigManager.Instance.LastNDays : 15;
                        string dStr = DateTime.Now.AddDays(-qDays).ToString("yyyy-MM-ddTHH:mm:ss");

                        foreach (var target in searchTargets)
                        {
                            string queryStatus = targetStatus == "1" ? "0" : "1";
                            string dateFilter = queryStatus == "1" ? $"<StartDate>{dStr}</StartDate>" : "";
                            string query = $@"<{target.rootTag} xmlns=""""><CompanyCode>{target.C}</CompanyCode><WarehouseCode>{target.W}</WarehouseCode><Status>{queryStatus}</Status>{dateFilter}<{target.orderTag}>{searchOrder}</{target.orderTag}></{target.rootTag}>";
                            
                            string resp = await soapClient.SendSoapRequestAsync(target.method, query);
                            if (string.IsNullOrEmpty(resp)) continue;

                            var doc = System.Xml.Linq.XDocument.Parse(resp);

                            if(tableName == "ENT006") 
                            {
                                var items = doc.Descendants().Where(x => x.Name.LocalName == "ENT006");
                                foreach (var ent in items)
                                {
                                    string tesl = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S06TESL")?.Value;
                                    string sira = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S06SIRA")?.Value;
                                    
                                    var lines = ent.Parent.Descendants().Where(x => x.Name.LocalName == "ENT007");
                                    bool foundInLines = lines.Any(l => {
                                        var val = l.Elements().FirstOrDefault(n => n.Name.LocalName == "S07TESL")?.Value?.Trim();
                                        if (val != null && val.Equals(searchOrder, StringComparison.OrdinalIgnoreCase)) return true;
                                        if (val != null && val.StartsWith(searchOrder, StringComparison.OrdinalIgnoreCase)) return true;
                                        return false;                                        
                                    });

                                    bool match = (tesl != null && tesl.Equals(searchOrder, StringComparison.OrdinalIgnoreCase)) || 
                                                 (tesl != null && tesl.StartsWith(searchOrder, StringComparison.OrdinalIgnoreCase)) ||
                                                 (sira == searchOrder) || (sira == input) || foundInLines;

                                    if (match)
                                    {
                                        if (!string.IsNullOrEmpty(sira) && !foundSiras.Contains(sira)) foundSiras.Add(sira);
                                    }
                                }
                            }
                            else 
                            {
                                var items = doc.Descendants().Where(x => x.Name.LocalName == "ENT016_IRS");
                                foreach (var ent in items)
                                {
                                    string tesl = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16TESL")?.Value;
                                    string irsn = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16IRSN")?.Value;
                                    string sipn = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16SIPN")?.Value;
                                    string sira = ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16SIRA")?.Value;
                                    
                                    bool match = (tesl != null && tesl.Equals(searchOrder, StringComparison.OrdinalIgnoreCase)) || 
                                                 (tesl != null && tesl.StartsWith(searchOrder, StringComparison.OrdinalIgnoreCase)) ||
                                                 (irsn != null && irsn.Equals(searchOrder, StringComparison.OrdinalIgnoreCase)) || 
                                                 (sipn != null && sipn.Equals(searchOrder, StringComparison.OrdinalIgnoreCase)) || 
                                                 (sira == searchOrder) || (sira == input);

                                    if (match)
                                    {
                                        if (!string.IsNullOrEmpty(sira) && !foundSiras.Contains(sira)) foundSiras.Add(sira);
                                    }
                                }
                            }

                            if (foundSiras.Count > 0)
                            {
                                Logger.Log($"[STATÜ GÜNCELLEME] {searchOrder} siparişi Şirket={target.C}, Depo={target.W} ({target.rootTag}) altında {foundSiras.Count} satır ile bulundu.", Logger.LogType.Info);
                                break; // Found the order, no need to check other fallback methods
                            }
                        }

                        if (foundSiras.Count > 0)
                        {
                            try
                            {
                                await soapClient.UpdateStatusAsync(tableName, idFieldForUpdate, foundSiras, statusField, targetStatus);
                                Logger.Log($"[STATÜ GÜNCELLEME] ✅ {input} (Bağlı Sipariş: {searchOrder}) için WMS'de {foundSiras.Count} adet satır ({idFieldForUpdate}) statüsü {targetStatus} yapıldı.", Logger.LogType.Success);
                            }
                            catch(Exception ex)
                            {
                                Logger.Log($"[STATÜ GÜNCELLEME] ❌ {input} (Sipariş: {searchOrder}) güncellenemedi: {ex.Message}", Logger.LogType.Error);
                            }
                        }
                        else
                        {
                            // Fallback: If not found in XML, just send the original input as SIRA (in case it's a valid WMS SIRA)
                            try
                            {
                                await soapClient.UpdateStatusAsync(tableName, idFieldForUpdate, new System.Collections.Generic.List<string> { input }, statusField, targetStatus);
                                Logger.Log($"[STATÜ GÜNCELLEME] ⚠️ XML API'de {searchOrder} bulunamadı! {input} numarası doğrudan {idFieldForUpdate} olarak WMS'e gönderildi.", Logger.LogType.Warning);
                            }
                            catch (Exception ex)
                            {
                                Logger.Log($"[STATÜ GÜNCELLEME] ❌ {input} doğrudan gönderiminde hata: {ex.Message}", Logger.LogType.Error);
                            }
                        }
                    }
                    Logger.Log($"[STATÜ GÜNCELLEME] Tüm işlemler tamamlandı.", Logger.LogType.Info);
                }
                catch (Exception ex)
                {
                    Logger.Log($"[STATÜ GÜNCELLEME] Beklenmeyen Hata: {ex.Message}", Logger.LogType.Error);
                }
                finally
                {
                    btn.Enabled = true;
                    btn.Text = originalText;
                }
            };

            btnResetStatus.Click += async (s, e) => await processStatusUpdateAsync("0", btnResetStatus, "🔄 SIRA->0", true);
            btnSetToOneStatus.Click += async (s, e) => await processStatusUpdateAsync("1", btnSetToOneStatus, "✅ SIRA->1", true);
            
            btnResetByOrder.Click += async (s, e) => await processStatusUpdateAsync("0", btnResetByOrder, "🔍 SipNo->0", false);
            btnSetToOneByOrder.Click += async (s, e) => await processStatusUpdateAsync("1", btnSetToOneByOrder, "✅ SipNo->1", false);

            var btnQueryRecord = new Button
            {
                Text = "🔍 Sorgula (XML API)",
                Location = new Point(240, 175),
                Size = new Size(230, 27),
                BackColor = Color.FromArgb(142, 68, 173),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 8F)
            };
            btnQueryRecord.FlatAppearance.BorderSize = 0;
            
            btnQueryRecord.Click += async (s, e) =>
            {
                string orderText = txtResetOrders.Text.Trim();
                if (string.IsNullOrEmpty(orderText))
                {
                    MessageBox.Show("Lütfen sorgulanacak en az bir numara girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var orders = orderText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(o => o.Trim()).ToList();
                string rawTable = cmbResetTable.SelectedItem?.ToString() ?? "ENT006";
                string tableName = rawTable.Contains("ENT016_IRS") ? "ENT016_IRS" : "ENT006";
                btnQueryRecord.Enabled = false;
                btnQueryRecord.Text = "⏳ Sorgulanıyor...";

                try
                {
                    // ══ Op 9 / Op 10 ile AYNI parametreleri kullan ══
                    string company;
                    string wh;

                    if (tableName == "ENT006")
                    {
                        // Op 9 mantığı (SyncReturnsFromUlustrans - OutboundDeliveryQuery)
                        company = ConfigManager.Instance.CompanyCode;
                        if (string.IsNullOrEmpty(company) || company == "01") company = "EF";
                        wh = ConfigManager.Instance.WarehouseCodes;
                        if (string.IsNullOrEmpty(wh) || wh == "5") wh = "01";
                    }
                    else
                    {
                        // Op 10 mantığı (SyncInboundToNebim - InboundDeliveryQuery)
                        company = ConfigManager.Instance.CompanyCode;
                        if (string.IsNullOrEmpty(company)) company = "1";
                        wh = ConfigManager.Instance.WarehouseCodes;
                        if (string.IsNullOrEmpty(wh)) wh = "5";
                    }

                    Logger.Log($"[API SORGUSU] Tablo={tableName}, CompanyCode={company}, WarehouseCode={wh} (Op {(tableName == "ENT006" ? "9" : "10")} parametreleri)", Logger.LogType.Info);
                    
                    var soapClient = new SoapClient();

                    foreach (var orderItem in orders)
                    {
                        string order = orderItem;
                        string originalSearch = orderItem;
                        int otherPendingCount = 0;
                        int otherProcessedCount = 0;
                        bool found = false;
                        bool exactSiraFound = false;

                        bool searchStatus(string? soapPayload, string statusName) 
                        {
                            if (string.IsNullOrEmpty(soapPayload)) return false;

                            if (soapPayload.Contains("more than 10000 records") || soapPayload.Contains("10000 records"))
                            {
                                Logger.Log($"[API SORGUSU] UYARI ({statusName}): Sunucu sorguyu 10.000 kayıt limitini aştığı için reddetti. Lütfen doğrudan Sipariş/İrsaliye numarası ile arayın!", Logger.LogType.Warning);
                                return false;
                            }

                            var t_doc = System.Xml.Linq.XDocument.Parse(soapPayload);
                            bool t_found = false;
                            string localName = tableName == "ENT006" ? "ENT006" : "ENT016_IRS";
                            
                            // Op 9 OutboundDelivery içindeki ENT006'yı, Op 10 ise doğrudan ENT016_IRS'yi arar
                            IEnumerable<System.Xml.Linq.XElement> elements;
                            if (tableName == "ENT006")
                            {
                                // Op 9 yapısı: OutboundDelivery > ENT006
                                elements = t_doc.Descendants().Where(x => x.Name.LocalName == "ENT006");
                            }
                            else
                            {
                                // Op 10 yapısı: InboundDelivery > ENT016_IRS
                                elements = t_doc.Descendants().Where(x => x.Name.LocalName == "ENT016_IRS");
                            }
                            
                            Logger.Log($"[API DEBUG] Statü {statusName} için sorgulama sonucu inceleniyor... Getirilen Kayıt Sayısı: {elements.Count()} | Aranan: {order}", Logger.LogType.Warning);

                            foreach (var ent in elements)
                            {
                                string? tesl = ent.Elements().FirstOrDefault(n => n.Name.LocalName == (tableName == "ENT006" ? "S06TESL" : "S16TESL"))?.Value?.Trim();
                                string? irsn = tableName == "ENT016_IRS" ? ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16IRSN")?.Value?.Trim() : null;
                                string? sipn = tableName == "ENT016_IRS" ? ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16SIPN")?.Value?.Trim() : null;
                                string? sira = ent.Elements().FirstOrDefault(n => n.Name.LocalName == (tableName == "ENT006" ? "S06SIRA" : "S16SIRA"))?.Value?.Trim();
                                string? stat = ent.Elements().FirstOrDefault(n => n.Name.LocalName == (tableName == "ENT006" ? "S06STAT" : "S16STAT"))?.Value?.Trim();
                                
                                // Ek Detay Bilgileri
                                string? cark = ent.Elements().FirstOrDefault(n => n.Name.LocalName == (tableName == "ENT006" ? "S06CARK" : "S16CARK"))?.Value?.Trim();
                                string? mtrt = ent.Elements().FirstOrDefault(n => n.Name.LocalName == (tableName == "ENT006" ? "S06MTRT" : "S16MTRT"))?.Value?.Trim();
                                string? itar = ent.Elements().FirstOrDefault(n => n.Name.LocalName == (tableName == "ENT006" ? "S06ITAR" : "S16ITAR"))?.Value?.Trim();
                                string? izmn = ent.Elements().FirstOrDefault(n => n.Name.LocalName == (tableName == "ENT006" ? "S06IZMN" : "S16IZMN"))?.Value?.Trim();
                                string? tplm = ent.Elements().FirstOrDefault(n => n.Name.LocalName == (tableName == "ENT006" ? "S06TPLM" : "S16TPLM"))?.Value?.Trim();

                                // Tarih ve Saat Formatlama
                                string dateStr = "-";
                                if (!string.IsNullOrEmpty(itar) && itar.Length == 8)
                                {
                                    dateStr = $"{itar.Substring(6, 2)}.{itar.Substring(4, 2)}.{itar.Substring(0, 4)}";
                                }
                                else if (!string.IsNullOrEmpty(itar))
                                {
                                    dateStr = itar;
                                }

                                string timeStr = "-";
                                if (!string.IsNullOrEmpty(izmn))
                                {
                                    if (izmn.Length == 6) timeStr = $"{izmn.Substring(0, 2)}:{izmn.Substring(2, 2)}:{izmn.Substring(4, 2)}";
                                    else if (izmn.Length == 5) timeStr = $"0{izmn.Substring(0, 1)}:{izmn.Substring(1, 2)}:{izmn.Substring(3, 2)}";
                                    else timeStr = izmn;
                                }
                                
                                bool foundInLines = false;
                                if (tableName == "ENT006") {
                                    // Op 9 yapısında ENT007 satırları OutboundDelivery altında
                                    var parentDelivery = ent.Parent;
                                    if (parentDelivery != null)
                                    {
                                        var lines = parentDelivery.Descendants().Where(x => x.Name.LocalName == "ENT007");
                                        foundInLines = lines.Any(l => {
                                            var val = l.Elements().FirstOrDefault(n => n.Name.LocalName == "S07TESL")?.Value?.Trim();
                                            if (val != null && val.Equals(order, StringComparison.OrdinalIgnoreCase)) return true;
                                            if (val != null && val.StartsWith(order, StringComparison.OrdinalIgnoreCase)) return true;
                                            return false;                                        
                                        });
                                    }
                                }

                                if ((tesl != null && tesl.Equals(order, StringComparison.OrdinalIgnoreCase)) || 
                                    (tesl != null && tesl.StartsWith(order, StringComparison.OrdinalIgnoreCase)) ||
                                    (sira == order) || 
                                    (irsn != null && irsn.Equals(order, StringComparison.OrdinalIgnoreCase)) || 
                                    (sipn != null && sipn.Equals(order, StringComparison.OrdinalIgnoreCase)) || 
                                    foundInLines)
                                {
                                    if (originalSearch != order && (originalSearch == sira || originalSearch == irsn || originalSearch == tesl))
                                    {
                                        string statusDisplay = stat == "1" ? "✅ WMS'de İşlendi (Statü 1)" : "⏳ WMS'de Bekliyor (Statü 0)";
                                        Logger.Log($"⭐ [ARANAN KAYIT BULUNDU] Tablo: {tableName} | Sıra ID: {sira} | Durum: {statusDisplay} | Sipariş/İrsaliye: {tesl ?? irsn} | Cari Kodu: {cark ?? "-"} | Toplam Adet: {tplm ?? "-"} | WMS Tarih/Saat: {dateStr} {timeStr} | Hareket Tipi: {mtrt ?? "-"} (Kuyruk: {statusName})", Logger.LogType.Success);
                                        exactSiraFound = true;
                                    }
                                    else if (originalSearch != order)
                                    {
                                        if (stat == "1") otherProcessedCount++;
                                        else otherPendingCount++;
                                    }
                                    else
                                    {
                                        string statusDisplay = stat == "1" ? "✅ WMS'de İşlendi (Statü 1)" : "⏳ WMS'de Bekliyor (Statü 0)";
                                        Logger.Log($"⭐ [ARANAN KAYIT BULUNDU] Tablo: {tableName} | Sipariş/İrsaliye: {tesl ?? irsn} | SIRA: {sira} | Durum: {statusDisplay} | Cari Kodu: {cark ?? "-"} | Toplam Adet: {tplm ?? "-"} | WMS Tarih/Saat: {dateStr} {timeStr} | Hareket Tipi: {mtrt ?? "-"}", Logger.LogType.Success);
                                    }
                                    t_found = true;
                                }
                            }
                            return t_found;
                        }

                        // ── Sıra No ve Sipariş No Ayrımı ──
                        bool isOrderNumber = order.Contains("-");

                        if (!isOrderNumber)
                        {
                            Logger.Log($"[API SORGUSU] Sıra/İrsaliye ID ({order}) girildi. Veritabanından Sipariş Numarasını sorgulamak için bağlantı açılıyor...", Logger.LogType.Info);
                            string? dbOrder = null;
                            try
                            {
                                string connStr = ConfigManager.Instance.SqlConnectionString;
                                using (var conn = new System.Data.SqlClient.SqlConnection(connStr))
                                {
                                    await conn.OpenAsync();
                                    if (tableName == "ENT016_IRS")
                                    {
                                        string sql = "SELECT TOP 1 S16SIPN FROM ENT016_IRS WHERE S16SIRA = @sira";
                                        using (var cmd = new System.Data.SqlClient.SqlCommand(sql, conn))
                                        {
                                            cmd.Parameters.AddWithValue("@sira", order);
                                            dbOrder = (await cmd.ExecuteScalarAsync())?.ToString()?.Trim();
                                        }
                                    }
                                    else if (tableName == "ENT006")
                                    {
                                        string sql = "SELECT TOP 1 S06TESL FROM ENT006 WHERE S06SIRA = @sira";
                                        using (var cmd = new System.Data.SqlClient.SqlCommand(sql, conn))
                                        {
                                            cmd.Parameters.AddWithValue("@sira", order);
                                            dbOrder = (await cmd.ExecuteScalarAsync())?.ToString()?.Trim();
                                        }
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Logger.Log($"[VERİTABANI SORGUSU] ⚠️ Veritabanından Sipariş No alınamadı (Log taramasına geçiliyor): {ex.Message}", Logger.LogType.Warning);
                            }

                            if (!string.IsNullOrEmpty(dbOrder))
                            {
                                Logger.Log($"[API SORGUSU] ✅ Veritabanı Eşleşmesi Bulundu! Sıra ID {order} için Sipariş No: {dbOrder}.", Logger.LogType.Success);
                                order = dbOrder;
                                isOrderNumber = true;
                            }
                            else
                            {
                                Logger.Log($"[API SORGUSU] ⚠️ Veritabanında eşleşme bulunamadı, yerel loglar taranıyor...", Logger.LogType.Info);
                                string? foundOrder = TryFindOrderNumberFromLogs(order);
                                if (!string.IsNullOrEmpty(foundOrder))
                                {
                                    Logger.Log($"[API SORGUSU] ✅ Log Eşleşmesi Bulundu! Sıra ID {order} için loglarda ilişkili Sipariş No tespit edildi: {foundOrder}.", Logger.LogType.Success);
                                    order = foundOrder;
                                    isOrderNumber = true; // Loglarda eşleşme bulunduysa doğrudan sipariş numarası araması yapacağız!
                                }
                            }

                            if (!isOrderNumber)
                            {
                                Logger.Log($"[API SORGUSU] Tam Sipariş Numarasını bulmak için akıllı kuyruk tarama heuristiği başlatılıyor...", Logger.LogType.Info);
                                string? foundOrderFromQueue = await TryFindOrderNumberFromPendingQueueAsync(order, company, wh, tableName);
                                if (!string.IsNullOrEmpty(foundOrderFromQueue))
                                {
                                    Logger.Log($"[API SORGUSU] ✅ Eşleşme Bulundu (Akıllı Heuristilik)! Sıra/İrsaliye {order} için tam Sipariş No tespit edildi: {foundOrderFromQueue}. Doğrudan Sipariş No aramasına geçiliyor...", Logger.LogType.Success);
                                    order = foundOrderFromQueue;
                                    isOrderNumber = true;
                                }
                                else
                                {
                                    Logger.Log($"[API SORGUSU] ⚠️ Akıllı taramada tam Sipariş No bulunamadı. Doğrudan toplu kuyruk taramasına geçiliyor...", Logger.LogType.Warning);
                                }
                            }
                        }
                        string soapMethod = tableName == "ENT006" ? "getOutBoundDeliveryList" : "getInboundATFList";
                        string rootQueryName = tableName == "ENT006" ? "OutboundDeliveryQuery" : "InboundDeliveryQuery";
                        
                        int queryDays = ConfigManager.Instance.LastNDays > 0 ? ConfigManager.Instance.LastNDays : 15;
                        string dt1 = DateTime.Now.AddDays(-queryDays).ToString("yyyy-MM-ddTHH:mm:ss");


                        if (isOrderNumber)
                        {
                            Logger.Log($"[API SORGUSU] Sipariş/İrsaliye olarak doğrudan aranıyor: {order}", Logger.LogType.Info);

                            // We try direct queries with Company & Warehouse filters to prevent 10,000 record limit errors!
                            var directConfigs = new System.Collections.Generic.List<(string comp, string warehouse)>();
                            directConfigs.Add((company, wh)); // Selected company/warehouse
                            if (company != "EF" || wh != "01")
                            {
                                directConfigs.Add(("EF", "01")); // Alternative company/warehouse
                            }

                            foreach (var config in directConfigs)
                            {
                                Logger.Log($"[API SORGUSU] {order} için doğrudan araması yapılıyor (Şirket={config.comp}, Depo={config.warehouse})...", Logger.LogType.Info);

                                // ── 1. Doğrudan OrderNo ile Arama (Bekleyen & İşlenmiş) ──
                                string directQuery1_0 = $@"<{rootQueryName} xmlns=""""><CompanyCode>{config.comp}</CompanyCode><WarehouseCode>{config.warehouse}</WarehouseCode><Status>0</Status><OrderNo>{order}</OrderNo></{rootQueryName}>";
                                string directResp1_0 = await soapClient.SendSoapRequestAsync(soapMethod, directQuery1_0);
                                bool found1_0 = searchStatus(directResp1_0, $"Doğrudan OrderNo Bekleyen ({config.comp}-{config.warehouse})");

                                string directQuery1_1 = $@"<{rootQueryName} xmlns=""""><CompanyCode>{config.comp}</CompanyCode><WarehouseCode>{config.warehouse}</WarehouseCode><Status>1</Status><StartDate>{dt1}</StartDate><OrderNo>{order}</OrderNo></{rootQueryName}>";
                                string directResp1_1 = await soapClient.SendSoapRequestAsync(soapMethod, directQuery1_1);
                                bool found1_1 = searchStatus(directResp1_1, $"Doğrudan OrderNo İşlenmiş ({config.comp}-{config.warehouse})");

                                found = found1_0 || found1_1;
                                if (exactSiraFound || found) break;

                                // ── 2. Doğrudan OrderNumber ile Arama (Bekleyen & İşlenmiş) ──
                                string directQuery2_0 = $@"<{rootQueryName} xmlns=""""><CompanyCode>{config.comp}</CompanyCode><WarehouseCode>{config.warehouse}</WarehouseCode><Status>0</Status><OrderNumber>{order}</OrderNumber></{rootQueryName}>";
                                string directResp2_0 = await soapClient.SendSoapRequestAsync(soapMethod, directQuery2_0);
                                bool found2_0 = searchStatus(directResp2_0, $"Doğrudan OrderNumber Bekleyen ({config.comp}-{config.warehouse})");

                                string directQuery2_1 = $@"<{rootQueryName} xmlns=""""><CompanyCode>{config.comp}</CompanyCode><WarehouseCode>{config.warehouse}</WarehouseCode><Status>1</Status><StartDate>{dt1}</StartDate><OrderNumber>{order}</OrderNumber></{rootQueryName}>";
                                string directResp2_1 = await soapClient.SendSoapRequestAsync(soapMethod, directQuery2_1);
                                bool found2_1 = searchStatus(directResp2_1, $"Doğrudan OrderNumber İşlenmiş ({config.comp}-{config.warehouse})");

                                found = found2_0 || found2_1;
                                if (exactSiraFound || found) break;

                                // ── 3. Op 10 için InboundATFQuery ile Doğrudan Arama (Bekleyen & İşlenmiş) ──
                                if (tableName == "ENT016_IRS")
                                {
                                    string directQuery3_0 = $@"<InboundATFQuery xmlns=""""><CompanyCode>{config.comp}</CompanyCode><WarehouseCode>{config.warehouse}</WarehouseCode><Status>0</Status><OrderNo>{order}</OrderNo></InboundATFQuery>";
                                    string directResp3_0 = await soapClient.SendSoapRequestAsync(soapMethod, directQuery3_0);
                                    bool found3_0 = searchStatus(directResp3_0, $"Doğrudan ATF OrderNo Bekleyen ({config.comp}-{config.warehouse})");

                                    string directQuery3_1 = $@"<InboundATFQuery xmlns=""""><CompanyCode>{config.comp}</CompanyCode><WarehouseCode>{config.warehouse}</WarehouseCode><Status>1</Status><StartDate>{dt1}</StartDate><OrderNo>{order}</OrderNo></InboundATFQuery>";
                                    string directResp3_1 = await soapClient.SendSoapRequestAsync(soapMethod, directQuery3_1);
                                    bool found3_1 = searchStatus(directResp3_1, $"Doğrudan ATF OrderNo İşlenmiş ({config.comp}-{config.warehouse})");

                                    found = found3_0 || found3_1;
                                    if (exactSiraFound || found) break;

                                    string directQuery4_0 = $@"<InboundATFQuery xmlns=""""><CompanyCode>{config.comp}</CompanyCode><WarehouseCode>{config.warehouse}</WarehouseCode><Status>0</Status><OrderNumber>{order}</OrderNumber></InboundATFQuery>";
                                    string directResp4_0 = await soapClient.SendSoapRequestAsync(soapMethod, directQuery4_0);
                                    bool found4_0 = searchStatus(directResp4_0, $"Doğrudan ATF Sipariş Bekleyen ({config.comp}-{config.warehouse})");

                                    string directQuery4_1 = $@"<InboundATFQuery xmlns=""""><CompanyCode>{config.comp}</CompanyCode><WarehouseCode>{config.warehouse}</WarehouseCode><Status>1</Status><StartDate>{dt1}</StartDate><OrderNumber>{order}</OrderNumber></InboundATFQuery>";
                                    string directResp4_1 = await soapClient.SendSoapRequestAsync(soapMethod, directQuery4_1);
                                    bool found4_1 = searchStatus(directResp4_1, $"Doğrudan ATF Sipariş İşlenmiş ({config.comp}-{config.warehouse})");

                                    found = found4_0 || found4_1;
                                    if (exactSiraFound || found) break;
                                }
                            }
                        }
                        else
                        {
                            Logger.Log($"[API SORGUSU] Numarada '-' karakteri bulunmadı, Sıra ID'si olarak değerlendirildi: {order}. Doğrudan toplu kuyruk taramasına geçiliyor...", Logger.LogType.Info);
                        }

                        // ── 3. Eğer Bulunamazsa Geriye Dönük Toplu Kuyruk Taraması ──
                        if (!found)
                        {
                            var bulkScans = new System.Collections.Generic.List<(string rootTag, string comp, string warehouse)>();
                            
                            // 1. Öncelik: Mevcut yapılandırma parametreleri ile standart sorgu
                            bulkScans.Add((rootQueryName, company, wh));
                            
                            // 2. Öncelik: OP 10 ise ve rootQueryName InboundDeliveryQuery ise, InboundATFQuery alternatifi ile mevcut depo
                            if (tableName == "ENT016_IRS")
                            {
                                bulkScans.Add(("InboundATFQuery", company, wh));
                            }
                            
                            // 3. Öncelik: Alternatif EF / 01 deposu ile standart sorgu (Eğer mevcut depo EF / 01 değilse)
                            if (company != "EF" || wh != "01")
                            {
                                bulkScans.Add((rootQueryName, "EF", "01"));
                                if (tableName == "ENT016_IRS")
                                {
                                    bulkScans.Add(("InboundATFQuery", "EF", "01"));
                                }
                            }

                            foreach (var scan in bulkScans)
                            {
                                Logger.Log($"[API SORGUSU] Toplu kuyruk taranıyor: Etiket={scan.rootTag}, Şirket={scan.comp}, Depo={scan.warehouse}...", Logger.LogType.Warning);
                                
                                // 1. S0: Status=0, Mov=WMS_to_Host
                                string query0 = $@"<{scan.rootTag} xmlns=""""><CompanyCode>{scan.comp}</CompanyCode><WarehouseCode>{scan.warehouse}</WarehouseCode><Status>0</Status><MovementType>WMS_to_Host</MovementType></{scan.rootTag}>";
                                Logger.Log($"[API YUKU] S0: {query0}", Logger.LogType.Warning);
                                string resp0 = await soapClient.SendSoapRequestAsync(soapMethod, query0);
                                Logger.Log($"[API RAW] S0 Yanıt Boyutu: {resp0?.Length ?? 0} karakter", Logger.LogType.Warning);
                                bool foundS0 = searchStatus(resp0, $"0-Bekleyen ({scan.rootTag}-{scan.comp}-{scan.warehouse})");

                                // 2. S1: Status=1, StartDate, Mov=WMS_to_Host
                                string query1 = $@"<{scan.rootTag} xmlns=""""><CompanyCode>{scan.comp}</CompanyCode><WarehouseCode>{scan.warehouse}</WarehouseCode><Status>1</Status><StartDate>{dt1}</StartDate><MovementType>WMS_to_Host</MovementType></{scan.rootTag}>";
                                Logger.Log($"[API YUKU] S1: {query1}", Logger.LogType.Warning);
                                string resp1 = await soapClient.SendSoapRequestAsync(soapMethod, query1);
                                Logger.Log($"[API RAW] S1 Yanıt Boyutu: {resp1?.Length ?? 0} karakter", Logger.LogType.Warning);
                                bool foundS1 = searchStatus(resp1, $"1-İşlenmiş ({scan.rootTag}-{scan.comp}-{scan.warehouse})");

                                found = foundS0 || foundS1;
                                if (exactSiraFound || found) break;

                                // 3. S_ALL: Status Belirtmeden (Tüm Durumlar), Mov=WMS_to_Host (Sıra ID'si processed ama tarih/statü filtresine takılmışsa kurtarır)
                                string queryAll = $@"<{scan.rootTag} xmlns=""""><CompanyCode>{scan.comp}</CompanyCode><WarehouseCode>{scan.warehouse}</WarehouseCode><StartDate>{dt1}</StartDate><MovementType>WMS_to_Host</MovementType></{scan.rootTag}>";
                                Logger.Log($"[API YUKU] S_ALL: {queryAll}", Logger.LogType.Warning);
                                string respAll = await soapClient.SendSoapRequestAsync(soapMethod, queryAll);
                                Logger.Log($"[API RAW] S_ALL Yanıt Boyutu: {respAll?.Length ?? 0} karakter", Logger.LogType.Warning);
                                found = searchStatus(respAll, $"Tüm Durumlar ({scan.rootTag}-{scan.comp}-{scan.warehouse})");
                                if (exactSiraFound || found) break;

                                // 4. S1_NOMOV: Status=1, StartDate, Hareket Türü Filtresiz (Hareket türü farklı olan processed kayıtlar için)
                                string query1NoMov = $@"<{scan.rootTag} xmlns=""""><CompanyCode>{scan.comp}</CompanyCode><WarehouseCode>{scan.warehouse}</WarehouseCode><Status>1</Status><StartDate>{dt1}</StartDate></{scan.rootTag}>";
                                Logger.Log($"[API YUKU] S1_NOMOV: {query1NoMov}", Logger.LogType.Warning);
                                string resp1NoMov = await soapClient.SendSoapRequestAsync(soapMethod, query1NoMov);
                                Logger.Log($"[API RAW] S1_NOMOV Yanıt Boyutu: {resp1NoMov?.Length ?? 0} karakter", Logger.LogType.Warning);
                                found = searchStatus(resp1NoMov, $"1-İşlenmiş Hareket Türsüz ({scan.rootTag}-{scan.comp}-{scan.warehouse})");
                                if (exactSiraFound || found) break;

                                // 5. S0_NOMOV: Status=0, Hareket Türü Filtresiz
                                string query0NoMov = $@"<{scan.rootTag} xmlns=""""><CompanyCode>{scan.comp}</CompanyCode><WarehouseCode>{scan.warehouse}</WarehouseCode><Status>0</Status></{scan.rootTag}>";
                                Logger.Log($"[API YUKU] S0_NOMOV: {query0NoMov}", Logger.LogType.Warning);
                                string resp0NoMov = await soapClient.SendSoapRequestAsync(soapMethod, query0NoMov);
                                Logger.Log($"[API RAW] S0_NOMOV Yanıt Boyutu: {resp0NoMov?.Length ?? 0} karakter", Logger.LogType.Warning);
                                found = searchStatus(resp0NoMov, $"0-Bekleyen Hareket Türsüz ({scan.rootTag}-{scan.comp}-{scan.warehouse})");
                                if (exactSiraFound || found) break;
                            }
                        }

                        if (originalSearch != order && (otherPendingCount > 0 || otherProcessedCount > 0))
                        {
                            string genStatus = otherProcessedCount > 0 && otherPendingCount == 0 ? "✅ İŞLENDİ (Statü 1)" : (otherProcessedCount > 0 ? "🔄 KISMEN İŞLENDİ" : "⏳ BEKLİYOR (Statü 0)");
                            Logger.Log($"⭐ [SONUÇ] Sıra No: {originalSearch} ➔ Sipariş/İrsaliye: {order} | DURUM: {genStatus} (Toplam: {otherPendingCount} bekleyen, {otherProcessedCount} işlenmiş satır)", Logger.LogType.Success);
                            found = true;
                        }

                        if (!found)
                        {
                            Logger.Log($"[API SORGUSU] Numaraya ait {tableName} kaydı WMS bekleyen/işlenen kuyruğunda BULUNAMADI! ({orderItem})", Logger.LogType.Warning);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.Log($"[API SORGUSU] Hata: {ex.Message}", Logger.LogType.Error);
                }
                finally
                {
                    btnQueryRecord.Enabled = true;
                    btnQueryRecord.Text = "🔍 Sorgula (XML API)";
                }
            };

            var lblResetWarning = new Label
            {
                Text = "⚠️ Sipariş tekrar işlenebilir olur",
                Location = new Point(10, 180),
                AutoSize = true,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Italic),
                ForeColor = Color.FromArgb(192, 57, 43)
            };

            grpStatusReset.Controls.Add(lblResetInfo);
            grpStatusReset.Controls.Add(txtResetOrders);
            grpStatusReset.Controls.Add(lblTable);
            grpStatusReset.Controls.Add(cmbResetTable);
            grpStatusReset.Controls.Add(btnResetStatus);
            grpStatusReset.Controls.Add(btnSetToOneStatus);
            grpStatusReset.Controls.Add(btnResetByOrder);
            grpStatusReset.Controls.Add(btnSetToOneByOrder);
            grpStatusReset.Controls.Add(lblResetWarning);
            grpStatusReset.Controls.Add(btnQueryRecord);

            // Operasyonlar paneline ekle
            pnlOperations.Controls.Add(grpStatusReset);
        }

        private void LoadSettings()
        {
            txtSqlConn.Text = ConfigManager.Instance.SqlConnectionString;
            txtApiUrl.Text = ConfigManager.Instance.ApiUrl;
            txtApiUser.Text = ConfigManager.Instance.ApiUsername;
            txtApiPass.Text = ConfigManager.Instance.ApiPassword;
            
            // Load saved values from config, use defaults only if not set
            
            // Hours: Use saved value or default to 100
            int hours = ConfigManager.Instance.LastNHours > 0 ? ConfigManager.Instance.LastNHours : 100;
            nudHours.Value = hours;
            nudHoursManual.Value = hours;
            
            // Warehouse: Use saved value or default to "5"
            string warehouse = !string.IsNullOrWhiteSpace(ConfigManager.Instance.WarehouseCodes) 
                ? ConfigManager.Instance.WarehouseCodes 
                : "5";
            txtWarehouse.Text = warehouse;
            txtWarehouseManual.Text = warehouse;

            // Days: Use saved value or default to 15
            int days = ConfigManager.Instance.LastNDays > 0 ? ConfigManager.Instance.LastNDays : 15;
            nudDays.Value = days;
            nudDaysManual.Value = days;

            // Company: Always "EF"
            txtCompanyManual.Text = "EF";
            
            // Default 60 if 0
            // TimerInterval is not in ConfigManager (it is purely UI setting), so keep Settings.Default
            int interval = Settings.Default.TimerInterval;
            if (interval <= 0) interval = 60;
            nudInterval.Value = interval;
            autoTimer.Interval = interval * 60 * 1000;

            // Service Interval: Load from config
            int serviceInterval = ConfigManager.Instance.ServiceIntervalMinutes > 0 
                ? ConfigManager.Instance.ServiceIntervalMinutes : 10;
            nudServiceInterval.Value = serviceInterval;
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
            ConfigManager.Instance.ServiceIntervalMinutes = (int)nudServiceInterval.Value;

            // Save to secrets.json for persistence across restarts
            ConfigManager.SaveConfig();

            Logger.Log("Settings Saved.", Logger.LogType.Success);
        }

        private void BtnTogglePassword_Click(object? sender, EventArgs e)
        {
            // Toggle password visibility
            if (txtApiPass.PasswordChar == '●')
            {
                // Show password
                txtApiPass.PasswordChar = '\0';
                btnTogglePassword.Text = "🔒";
            }
            else
            {
                // Hide password
                txtApiPass.PasswordChar = '●';
                btnTogglePassword.Text = "👁️";
            }
        }

        private void BtnClearLog_Click(object? sender, EventArgs e)
        {
            rtbLog.Clear();
        }

        private void StartOperation(string operationName, int? totalSteps = null)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string, int?>(StartOperation), operationName, totalSteps);
                return;
            }

            _operationStartTime = DateTime.Now;
            lblStatus.Text = $"⏳ {operationName}...";
            
            if (totalSteps.HasValue && totalSteps > 0)
            {
                // Deterministic progress
                progressBar.Style = ProgressBarStyle.Blocks;
                progressBar.Maximum = totalSteps.Value;
                progressBar.Value = 0;
            }
            else
            {
                // Indeterminate progress  
                progressBar.Style = ProgressBarStyle.Marquee;
                progressBar.MarqueeAnimationSpeed = 30;
            }
            
            progressBar.Visible = true;
            lblProgress.Visible = true;
            lblProgress.Text = "⏱️ 00:00 elapsed";
            
            // Start timer to update elapsed time every second
            _progressTimer = new System.Threading.Timer(UpdateProgressTime, null, 0, 1000);
        }

        private void UpdateProgress(int currentStep, int totalSteps)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<int, int>(UpdateProgress), currentStep, totalSteps);
                return;
            }
            
            if (progressBar.Style == ProgressBarStyle.Blocks && totalSteps > 0)
            {
                progressBar.Maximum = totalSteps;
                progressBar.Value = Math.Min(currentStep, totalSteps);
                
                // Calculate ETA if we have progress
                if (currentStep > 0)
                {
                    TimeSpan elapsed = DateTime.Now - _operationStartTime;
                    double avgTimePerStep = elapsed.TotalSeconds / currentStep;
                    int remainingSteps = totalSteps - currentStep;
                    double estimatedSecondsLeft = avgTimePerStep * remainingSteps;
                    
                    TimeSpan remaining = TimeSpan.FromSeconds(Math.Max(0, estimatedSecondsLeft));
                    lblProgress.Text = $"⏱️ {elapsed:mm\\:ss} elapsed | ~{remaining:mm\\:ss} remaining";
                }
            }
        }

        private void UpdateProgressTime(object? state)
        {
            if (InvokeRequired)
            {
                try
                {
                    Invoke(new Action<object?>(UpdateProgressTime), state);
                }
                catch
                {
                    // Timer might fire after form is disposed, ignore
                }
                return;
            }
            
            TimeSpan elapsed = DateTime.Now - _operationStartTime;
            
            // Only update if we don't have a remaining time estimate
            if (lblProgress.Text != null && !lblProgress.Text.Contains("remaining"))
            {
                lblProgress.Text = $"⏱️ {elapsed:mm\\:ss} elapsed";
            }
        }

        private void EndOperation(string message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(EndOperation), message);
                return;
            }

            _progressTimer?.Dispose();
            _progressTimer = null;
            
            progressBar.Visible = false;
            lblProgress.Visible = false;
            lblStatus.Text = message;
        }

 private void CreateOperationButtons()
        {
            pnlOperations.Controls.Clear(); // Önce temizleyelim

            // İşlemleri tanımla
            var ops = new[]
            {
                new { Title = "1. Firm Master", Table = "ENT002", Method = "addFirmMaster", Data = (Func<int, object>?) (h => new DataService().GetFirmMasterTable(h)) },
                new { Title = "2. Firm Address", Table = "ENT002_ADR", Method = "addFirmAddress", Data = (Func<int, object>?)(h => new DataService().GetFirmAddressTable(h)) },
                new { Title = "3. Product Master", Table = "ENT004", Method = "addSKUMaster", Data = (Func<int, object>?)(h => new DataService().GetProductTable(h)) },
                new { Title = "4. Product Barcode", Table = "ENT003", Method = "addSKUBarcode", Data = (Func<int, object>?)(h => new DataService().GetBarcodeTable(h)) },
                new { Title = "5. Product Prop", Table = "ENT004_PROP", Method = "addSKUProp", Data = (Func<int, object>?)(h => new DataService().GetProductPropTable(h)) },
                new { Title = "6. Product Tree", Table = "ENT022", Method = "addSKUProductTree", Data = (Func<int, object>?)(h => new DataService().GetProductTreeTable(h)) },
                new { Title = "7. Inbound Order", Table = "", Method = "addInboundOrder", Data = (Func<int, object>?)null }, // XML Özel
                new { Title = "8. Outbound Order", Table = "", Method = "addOutboundOrder", Data = (Func<int, object>?)null }, // XML Özel
                new { Title = "8b. E-Commerce Outbound", Table = "", Method = "addOutboundRetailOrder", Data = (Func<int, object>?)null }, // XML Özel
                new { Title = "9. Outbound Nebim Integration", Table = "", Method = "nebimIntegration", Data = (Func<int, object>?)null },
                new { Title = "10. Inbound Nebim Integration", Table = "", Method = "nebimInboundIntegration", Data = (Func<int, object>?)null }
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
                        if (!preview)
                        {
                            // For actual send, use individual SOAP method with progress
                            await _manager.RunInboundOrdersIndividuallyAsync(days, txtWarehouseManual.Text, isAuto: false, 
                                onProgress: (current, total) => {
                                    if (current == 1) StartOperation(op.Title, total);
                                    UpdateProgress(current, total);
                                });
                        }
                        else
                        {
                            await _manager.RunSingleXmlOperationAsync(op.Title, () => new DataService().GetInboundOrderXml(days, txtWarehouseManual.Text), op.Method, preview);
                        }
                    }
                    else if (op.Method == "addOutboundOrder") // Outbound - Each order sent as SEPARATE SOAP request
                    {
                        int days = Math.Max(1, (int)nudDaysManual.Value);
                        if (preview)
                        {
                            // For preview, still use old method to show combined XML
                            await _manager.RunSingleXmlOperationAsync(op.Title + " (Preview)", () => new DataService().GetOutboundOrderXml(days, txtWarehouseManual.Text), op.Method, preview);
                        }
                        else
                        {
                            // For actual send, use new individual SOAP method with progress
                            await _manager.RunOutboundOrdersIndividuallyAsync(days, txtWarehouseManual.Text, isAuto: false,
                                onProgress: (current, total) => {
                                    if (current == 1) StartOperation(op.Title, total);
                                    UpdateProgress(current, total);
                                });
                        }
                    }
                    else if (op.Method == "addOutboundRetailOrder") // E-Commerce Outbound - Each order sent as SEPARATE SOAP request
                    {
                        int days = Math.Max(1, (int)nudDaysManual.Value);
                        if (preview)
                        {
                            // For preview, still use old method to show combined XML
                            await _manager.RunSingleXmlOperationAsync(op.Title + " (Preview)", () => new DataService().GetOutboundRetailOrderXml(days, txtWarehouseManual.Text), "addOutboundOrder", preview);
                        }
                        else
                        {
                            // For actual send, use individual SOAP method with progress
                            await _manager.RunOutboundRetailOrdersIndividuallyAsync(days, txtWarehouseManual.Text, isAuto: false,
                                onProgress: (current, total) => {
                                    if (current == 1) StartOperation(op.Title, total);
                                    UpdateProgress(current, total);
                                });
                        }
                    }
                    else if (op.Method == "nebimIntegration")
                    {
                         if (preview)
                         {
                             string status = cmbAtfStatus.SelectedItem?.ToString() ?? "";
                             if (status.Contains("All") || status.Contains("Hepsi")) status = "";
                             else if (status.Contains("(")) status = status.Substring(0, 1);
                             string mov = txtMovementManual?.Text.Trim() ?? "WMS_to_Host";
                             int days = (int)Math.Max(1, nudDaysManual.Value);

                             var service = new InboundIntegrationService();
                             await service.PreviewOutbound(txtAtfCompany.Text, txtAtfWarehouse.Text, status, mov, days);
                         }
                         else
                         {
                             // Logic for Status and Movement from UI
                             string status = cmbAtfStatus.SelectedItem?.ToString() ?? "";
                             if (status.Contains("All") || status.Contains("Hepsi")) status = "";
                             else if (status.Contains("(")) status = status.Substring(0, 1);
                             
                             string mov = txtMovementManual?.Text.Trim() ?? "WMS_to_Host";
                             int days = (int)Math.Max(1, nudDaysManual.Value);

                             var service = new InboundIntegrationService();
                             await service.SyncReturnsFromUlustrans(txtAtfCompany.Text, txtAtfWarehouse.Text, status, mov, days);
                         }
                    }
                    else if (op.Method == "nebimInboundIntegration")
                    {
                          if (preview)
                          {
                              string status = cmbAtfStatus.SelectedItem?.ToString() ?? "";
                              if (status.Contains("All") || status.Contains("Hepsi")) status = "";
                              else if (status.Contains("(")) status = status.Substring(0, 1);
                              string mov = txtMovementManual?.Text.Trim() ?? "WMS_to_Host";
                              int days = (int)Math.Max(1, nudDaysManual.Value);

                              var service = new InboundIntegrationService();
                              await service.PreviewInbound(txtAtfCompany.Text, txtAtfWarehouse.Text, status, mov, days);
                          }
                          else
                          {
                              string status = cmbAtfStatus.SelectedItem?.ToString() ?? "";
                              if (status.Contains("All") || status.Contains("Hepsi")) status = "";
                              else if (status.Contains("(")) status = status.Substring(0, 1);
                              
                              string mov = txtMovementManual?.Text.Trim() ?? "WMS_to_Host";
                              int days = (int)Math.Max(1, nudDaysManual.Value);

                              var service = new InboundIntegrationService();
                              await service.SyncInboundToNebim(txtAtfCompany.Text, txtAtfWarehouse.Text, status, mov, days);
                          }
                    }
                    else // Table based
                    {
                         if (preview)
                         {
                             // Preview mode - no progress callback needed
                             await _manager.RunSingleTableOperationAsync(op.Title, op.Table, op.Method, 
                                () => (System.Data.DataTable)op.Data((int)nudHoursManual.Value), preview);
                         }
                         else
                         {
                             // Send mode - use progress callback
                             await _manager.RunSingleTableOperationAsync(op.Title, op.Table, op.Method, 
                                () => (System.Data.DataTable)op.Data((int)nudHoursManual.Value), preview,
                                onProgress: (current, total) => {
                                    if (current == 1) StartOperation(op.Title, total);
                                    UpdateProgress(current, total);
                                });
                         }
                    }
                });
            }

            // Clear Log button is now in Designer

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
                StartOperation(title); // Start progress tracking
                try
                {
                    await action(false);
                    EndOperation("✅ Ready");
                }
                catch (Exception ex)
                {
                    EndOperation($"❌ Error: {ex.Message}");
                }
                finally
                {
                    btnSend.Enabled = true;
                }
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
                StartOperation($"Previewing {title}");
                try
                {
                    await action(true);
                    EndOperation("✅ Ready");
                }
                catch (Exception ex)
                {
                    EndOperation($"❌ Error: {ex.Message}");
                }
                finally
                {
                    btnPreview.Enabled = true;
                }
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

        private string? TryFindOrderNumberFromLogs(string siraId)
        {
            try
            {
                string logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                if (!Directory.Exists(logDir)) return null;

                string? fallbackMatch = null;
                string? confirmedMatch = null;

                // Scan log files for the last 30 days, starting from today back
                for (int i = 0; i < 30; i++)
                {
                    DateTime date = DateTime.Today.AddDays(-i);
                    // Standard app log files and service log files
                    string[] patterns = { $"integration_{date:yyyyMMdd}.log", $"integration_service_{date:yyyyMMdd}.log" };

                    foreach (var pattern in patterns)
                    {
                        string filePath = Path.Combine(logDir, pattern);
                        if (!File.Exists(filePath)) continue;

                        using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        using (var reader = new StreamReader(fs, System.Text.Encoding.UTF8))
                        {
                            string? line;
                            string searchStr = $"SIRA={siraId}";
                            while ((line = reader.ReadLine()) != null)
                            {
                                if (line.Contains(searchStr, StringComparison.OrdinalIgnoreCase))
                                {
                                    // Parse OP 9 format: Order=... (SIRA=...)
                                    int orderIdx = line.IndexOf("Order=");
                                    if (orderIdx != -1)
                                    {
                                        int start = orderIdx + 6;
                                        int end = line.IndexOf(" (SIRA=", start);
                                        if (end != -1)
                                        {
                                            string ext = line.Substring(start, end - start).Trim();
                                            if (!string.IsNullOrEmpty(ext)) confirmedMatch = ext;
                                        }
                                    }

                                    // Parse OP 10 format: Processing Inbound Group: IRSN=..., Firm=... (SIRA=...)
                                    int irsnIdx = line.IndexOf("IRSN=");
                                    if (irsnIdx != -1)
                                    {
                                        int start = irsnIdx + 5;
                                        int end = line.IndexOf(",", start);
                                        if (end != -1)
                                        {
                                            string ext = line.Substring(start, end - start).Trim();
                                            fallbackMatch = ext; // Mark as fallback initially
                                            
                                            // Lookahead up to 20 lines to find exact Order= value if any
                                            string? nextLine;
                                            int lookaheadCount = 0;
                                            while (lookaheadCount < 20 && (nextLine = reader.ReadLine()) != null)
                                            {
                                                lookaheadCount++;
                                                int orderIdx2 = nextLine.IndexOf("Order=");
                                                if (orderIdx2 != -1)
                                                {
                                                    int start2 = orderIdx2 + 6;
                                                    int end2 = nextLine.IndexOf(",", start2);
                                                    if (end2 == -1) end2 = nextLine.IndexOf(" ", start2);
                                                    if (end2 != -1)
                                                    {
                                                        string orderVal = nextLine.Substring(start2, end2 - start2).Trim();
                                                        if (!string.IsNullOrEmpty(orderVal) && (orderVal.Contains(ext) || orderVal.Contains("-") || ext.Contains(orderVal)))
                                                        {
                                                            confirmedMatch = orderVal;
                                                            break;
                                                        }
                                                    }
                                                    else
                                                    {
                                                        string orderVal = nextLine.Substring(start2).Trim();
                                                        if (!string.IsNullOrEmpty(orderVal) && (orderVal.Contains(ext) || orderVal.Contains("-") || ext.Contains(orderVal)))
                                                        {
                                                            confirmedMatch = orderVal;
                                                            break;
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        
                        // If we found a confirmed match in this file (which is the most recent date we checked), we can return it.
                        // Because we read top-to-bottom, the confirmedMatch will hold the LAST confirmed match in this file.
                        if (!string.IsNullOrEmpty(confirmedMatch)) return confirmedMatch;
                    }
                    
                    // If we didn't find a confirmed match in this day, but we have a fallback, we keep searching older days 
                    // for a confirmed match. We will only return the fallback if no confirmed match is found after 30 days.
                }
                
                return confirmedMatch ?? fallbackMatch;
            }
            catch (Exception ex)
            {
                Logger.Log($"[Sıra Log Arama] Log tarama sırasında hata: {ex.Message}", Logger.LogType.Warning);
            }
            return null;
        }

        private async Task<string?> TryFindOrderNumberFromPendingQueueAsync(string siraId, string company, string wh, string tableName)
        {
            try
            {
                var soapClient = new SoapClient();
                int targetSiraInt = 0;
                bool isNumericSira = int.TryParse(siraId, out targetSiraInt);

                string soapMethod = tableName == "ENT006" ? "getOutBoundDeliveryList" : "getInboundATFList";
                string rootQueryName = tableName == "ENT006" ? "OutboundDeliveryQuery" : "InboundDeliveryQuery";
                string childName = tableName == "ENT006" ? "ENT006" : "ENT016_IRS";

                // 1. Fetch pending records (Status = 0)
                string inQuery = $@"<{rootQueryName} xmlns="""">
                    <CompanyCode>{company}</CompanyCode>
                    <WarehouseCode>{wh}</WarehouseCode>
                    <Status>0</Status>
                    <MovementType>WMS_to_Host</MovementType>
                </{rootQueryName}>";

                Logger.Log($"[Akıllı Tarama] Sıra/İrsaliye={siraId} için Status=0 kuyruğu taranıyor ({rootQueryName})...", Logger.LogType.Info);
                string resp = await soapClient.SendSoapRequestAsync(soapMethod, inQuery);
                if (string.IsNullOrEmpty(resp)) return null;

                var doc = System.Xml.Linq.XDocument.Parse(resp);
                var elements = doc.Descendants().Where(x => x.Name.LocalName == childName);

                if (!elements.Any())
                {
                    // Alternatif: Op 10 için InboundATFQuery de deneyelim
                    if (tableName == "ENT016_IRS")
                    {
                        inQuery = $@"<InboundATFQuery xmlns="""">
                            <CompanyCode>{company}</CompanyCode>
                            <WarehouseCode>{wh}</WarehouseCode>
                            <Status>0</Status>
                        </InboundATFQuery>";
                        resp = await soapClient.SendSoapRequestAsync(soapMethod, inQuery);
                        if (!string.IsNullOrEmpty(resp))
                        {
                            doc = System.Xml.Linq.XDocument.Parse(resp);
                            elements = doc.Descendants().Where(x => x.Name.LocalName == childName);
                        }
                    }
                }

                if (!elements.Any()) return null;

                // A. Check if target is a numeric waybill/order code that is present in the pending list
                var waybillMatch = elements.Select(ent => {
                    string? tesl = ent.Elements().FirstOrDefault(n => n.Name.LocalName == (tableName == "ENT006" ? "S06TESL" : "S16TESL"))?.Value?.Trim();
                    string? irsn = tableName == "ENT016_IRS" ? ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16IRSN")?.Value?.Trim() : null;
                    string? sipn = tableName == "ENT016_IRS" ? ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16SIPN")?.Value?.Trim() : null;
                    
                    return new { Tesl = tesl, Irsn = irsn, Sipn = sipn };
                }).FirstOrDefault(x => 
                    (x.Irsn != null && x.Irsn.Equals(siraId, StringComparison.OrdinalIgnoreCase)) ||
                    (x.Tesl != null && x.Tesl.EndsWith("-" + siraId, StringComparison.OrdinalIgnoreCase)) ||
                    (x.Sipn != null && x.Sipn.EndsWith("-" + siraId, StringComparison.OrdinalIgnoreCase))
                );

                if (waybillMatch != null)
                {
                    string? matchedOrder = tableName == "ENT006" ? waybillMatch.Tesl : (waybillMatch.Tesl ?? waybillMatch.Sipn ?? waybillMatch.Irsn);
                    if (matchedOrder != null && !matchedOrder.Equals(siraId))
                    {
                        Logger.Log($"[Akıllı Tarama] Nümerik değer ({siraId}) bekleyen kuyrukta tam Sipariş No ile eşleştirildi: {matchedOrder}", Logger.LogType.Success);
                        return matchedOrder;
                    }
                }

                if (!isNumericSira) return null;

                // B. Parse elements to find close sequence numbers
                var pendingItems = elements.Select(ent => {
                    string? tesl = ent.Elements().FirstOrDefault(n => n.Name.LocalName == (tableName == "ENT006" ? "S06TESL" : "S16TESL"))?.Value?.Trim();
                    string? irsn = tableName == "ENT016_IRS" ? ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16IRSN")?.Value?.Trim() : null;
                    string? sipn = tableName == "ENT016_IRS" ? ent.Elements().FirstOrDefault(n => n.Name.LocalName == "S16SIPN")?.Value?.Trim() : null;
                    string? sira = ent.Elements().FirstOrDefault(n => n.Name.LocalName == (tableName == "ENT006" ? "S06SIRA" : "S16SIRA"))?.Value?.Trim();
                    
                    string? orderNo = tableName == "ENT006" ? tesl : (tesl ?? sipn ?? irsn);
                    int siraVal = 0;
                    int.TryParse(sira, out siraVal);

                    return new { OrderNo = orderNo, Sira = siraVal, RawSira = sira };
                }).Where(x => !string.IsNullOrEmpty(x.OrderNo) && x.Sira > 0).ToList();

                // Check direct match
                var directMatch = pendingItems.FirstOrDefault(x => x.RawSira == siraId);
                if (directMatch != null) return directMatch.OrderNo;

                // Group by OrderNo, get MinDiff
                var candidateOrders = pendingItems
                    .GroupBy(x => x.OrderNo)
                    .Select(g => new {
                        OrderNo = g.Key,
                        MinDiff = g.Min(x => Math.Abs(x.Sira - targetSiraInt))
                    })
                    .OrderBy(x => x.MinDiff)
                    .Take(25) // Scan top 25 closest waybills
                    .ToList();

                Logger.Log($"[Akıllı Tarama] Sıra={siraId} için {candidateOrders.Count} aday sipariş yakalandı, sırayla kontrol ediliyor...", Logger.LogType.Info);

                foreach (var candidate in candidateOrders)
                {
                    // Direct query for this candidate
                    string directQuery = $@"<{rootQueryName} xmlns=""""><OrderNumber>{candidate.OrderNo}</OrderNumber></{rootQueryName}>";
                    string directResp = await soapClient.SendSoapRequestAsync(soapMethod, directQuery);
                    
                    if (string.IsNullOrEmpty(directResp)) continue;

                    var directDoc = System.Xml.Linq.XDocument.Parse(directResp);
                    var directElements = directDoc.Descendants().Where(x => x.Name.LocalName == childName);

                    foreach (var ent in directElements)
                    {
                        string? sira = ent.Elements().FirstOrDefault(n => n.Name.LocalName == (tableName == "ENT006" ? "S06SIRA" : "S16SIRA"))?.Value?.Trim();
                        if (sira == siraId)
                        {
                            return candidate.OrderNo;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"[Akıllı Tarama] Hata oluştu: {ex.Message}", Logger.LogType.Warning);
            }
            return null;
        }
    }
}
