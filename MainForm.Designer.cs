namespace NebimToUlustransIntegrator
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TabControl tabControl1;
        private System.Windows.Forms.TabPage tabDashboard;
        private System.Windows.Forms.TabPage tabSettings;
        private System.Windows.Forms.RichTextBox rtbLog;
        private System.Windows.Forms.FlowLayoutPanel pnlOperations;
        private System.Windows.Forms.Button btnSaveSettings;
        private System.Windows.Forms.TextBox txtSqlConn;
        private System.Windows.Forms.TextBox txtApiUrl;
        private System.Windows.Forms.TextBox txtApiUser;
        private System.Windows.Forms.TextBox txtApiPass;
        private System.Windows.Forms.Button btnTogglePassword;
        private System.Windows.Forms.TextBox txtWarehouse;
        private System.Windows.Forms.NumericUpDown nudHours;
        private System.Windows.Forms.Label lblSql;
        private System.Windows.Forms.Label lblApi;
        private System.Windows.Forms.Label lblUser;
        private System.Windows.Forms.Label lblPass;
        private System.Windows.Forms.Label lblWh;
        private System.Windows.Forms.Label lblHours;
        private System.Windows.Forms.CheckBox chkAutoTimer;
        private System.Windows.Forms.Timer autoTimer;
        private System.Windows.Forms.GroupBox grpParamsAuto;
        private System.Windows.Forms.GroupBox grpOperations;
        private System.Windows.Forms.NumericUpDown nudInterval;
        private System.Windows.Forms.Label lblInterval;
        private System.Windows.Forms.StatusStrip statusStrip1;
        private System.Windows.Forms.ToolStripStatusLabel lblStatus;
        private System.Windows.Forms.ToolStripProgressBar progressBar;
        private System.Windows.Forms.ToolStripStatusLabel lblProgress;
        private System.Windows.Forms.Button btnClearLog;
        private System.Windows.Forms.SplitContainer splitContainer;
        private System.Windows.Forms.Panel pnlTop;
        private System.Windows.Forms.Panel pnlLogHeader;
        private System.Windows.Forms.Label lblLogTitle;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.tabControl1 = new System.Windows.Forms.TabControl();
            this.tabDashboard = new System.Windows.Forms.TabPage();
            this.splitContainer = new System.Windows.Forms.SplitContainer();
            this.pnlTop = new System.Windows.Forms.Panel();
            this.grpParamsAuto = new System.Windows.Forms.GroupBox();
            this.lblHours = new System.Windows.Forms.Label();
            this.nudHours = new System.Windows.Forms.NumericUpDown();
            this.lblWh = new System.Windows.Forms.Label();
            this.txtWarehouse = new System.Windows.Forms.TextBox();
            this.lblHoursManual = new System.Windows.Forms.Label();
            this.nudHoursManual = new System.Windows.Forms.NumericUpDown();
            this.lblWhManual = new System.Windows.Forms.Label();
            this.txtWarehouseManual = new System.Windows.Forms.TextBox();
            this.lblDaysManual = new System.Windows.Forms.Label();
            this.nudDaysManual = new System.Windows.Forms.NumericUpDown();
            this.lblDays = new System.Windows.Forms.Label();
            this.nudDays = new System.Windows.Forms.NumericUpDown();
            this.lblCompanyManual = new System.Windows.Forms.Label();
            this.txtCompanyManual = new System.Windows.Forms.TextBox();
            this.lblMovementManual = new System.Windows.Forms.Label();
            this.txtMovementManual = new System.Windows.Forms.TextBox();
            this.chkAutoTimer = new System.Windows.Forms.CheckBox();
            this.lblInterval = new System.Windows.Forms.Label();
            this.nudInterval = new System.Windows.Forms.NumericUpDown();
            this.grpOperations = new System.Windows.Forms.GroupBox();
            this.pnlOperations = new System.Windows.Forms.FlowLayoutPanel();
            this.btnClearLog = new System.Windows.Forms.Button();
            this.pnlLogHeader = new System.Windows.Forms.Panel();
            this.lblLogTitle = new System.Windows.Forms.Label();
            this.rtbLog = new System.Windows.Forms.RichTextBox();
            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.lblStatus = new System.Windows.Forms.ToolStripStatusLabel();
            this.lblProgress = new System.Windows.Forms.ToolStripStatusLabel();
            this.progressBar = new System.Windows.Forms.ToolStripProgressBar();
            this.tabSettings = new System.Windows.Forms.TabPage();
            this.lblSql = new System.Windows.Forms.Label();
            this.txtSqlConn = new System.Windows.Forms.TextBox();
            this.lblApi = new System.Windows.Forms.Label();
            this.txtApiUrl = new System.Windows.Forms.TextBox();
            this.lblUser = new System.Windows.Forms.Label();
            this.txtApiUser = new System.Windows.Forms.TextBox();
            this.lblPass = new System.Windows.Forms.Label();
            this.txtApiPass = new System.Windows.Forms.TextBox();
            this.btnTogglePassword = new System.Windows.Forms.Button();
            this.btnSaveSettings = new System.Windows.Forms.Button();
            this.autoTimer = new System.Windows.Forms.Timer(this.components);
            this.pnlHeader = new System.Windows.Forms.Panel();
            this.lblAppTitle = new System.Windows.Forms.Label();
            this.lblAppSubtitle = new System.Windows.Forms.Label();

            this.tabControl1.SuspendLayout();
            this.tabDashboard.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer)).BeginInit();
            this.splitContainer.Panel1.SuspendLayout();
            this.splitContainer.Panel2.SuspendLayout();
            this.splitContainer.SuspendLayout();
            this.pnlTop.SuspendLayout();
            this.grpParamsAuto.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudHours)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudHoursManual)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudDays)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudDaysManual)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudInterval)).BeginInit();
            this.grpOperations.SuspendLayout();
            this.pnlLogHeader.SuspendLayout();
            this.statusStrip1.SuspendLayout();
            this.tabSettings.SuspendLayout();
            this.pnlHeader.SuspendLayout();
            this.SuspendLayout();
            
            // 
            // tabControl1
            // 
            this.tabControl1.Controls.Add(this.tabDashboard);
            this.tabControl1.Controls.Add(this.tabSettings);
            this.tabControl1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabControl1.Location = new System.Drawing.Point(0, 0);
            this.tabControl1.Name = "tabControl1";
            this.tabControl1.SelectedIndex = 0;
            this.tabControl1.Size = new System.Drawing.Size(1050, 650);
            this.tabControl1.TabIndex = 0;
            this.tabControl1.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular);
            
            // 
            // tabDashboard
            // 
            this.tabDashboard.Controls.Add(this.splitContainer);
            this.tabDashboard.Controls.Add(this.statusStrip1);
            this.tabDashboard.Location = new System.Drawing.Point(4, 29);
            this.tabDashboard.Name = "tabDashboard";
            this.tabDashboard.Padding = new System.Windows.Forms.Padding(5);
            this.tabDashboard.Size = new System.Drawing.Size(1042, 617);
            this.tabDashboard.TabIndex = 0;
            this.tabDashboard.Text = "📊 Dashboard";
            this.tabDashboard.UseVisualStyleBackColor = true;
            
            // 
            // splitContainer
            // 
            this.splitContainer.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitContainer.Location = new System.Drawing.Point(5, 5);
            this.splitContainer.Name = "splitContainer";
            this.splitContainer.Orientation = System.Windows.Forms.Orientation.Horizontal;
            this.splitContainer.SplitterDistance = 650;
            this.splitContainer.SplitterWidth = 6;
            this.splitContainer.Size = new System.Drawing.Size(1032, 585);
            this.splitContainer.TabIndex = 0;
            this.splitContainer.BackColor = System.Drawing.Color.FromArgb(180, 180, 190);
            
            // 
            // splitContainer.Panel1 - Top area (params + operations)
            // 
            this.splitContainer.Panel1.Controls.Add(this.pnlTop);
            this.splitContainer.Panel1.BackColor = System.Drawing.Color.White;
            this.splitContainer.Panel1MinSize = 180;
            
            // 
            // splitContainer.Panel2 - Bottom area (log)
            // 
            this.splitContainer.Panel2.Controls.Add(this.rtbLog);
            this.splitContainer.Panel2.Controls.Add(this.pnlLogHeader);
            this.splitContainer.Panel2.BackColor = System.Drawing.Color.White;
            this.splitContainer.Panel2MinSize = 100;
            
            // 
            // pnlTop
            // 
            this.pnlTop.Dock = System.Windows.Forms.DockStyle.Fill;
            // 
            // grpAtf
            // 
            this.grpAtf = new System.Windows.Forms.GroupBox();
            this.grpAtf.Text = "🔍 WMS Queries (Get Inbound/Outbound)";
            this.grpAtf.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.grpAtf.ForeColor = System.Drawing.Color.FromArgb(50, 50, 80);
            this.grpAtf.Dock = System.Windows.Forms.DockStyle.Top;
            this.grpAtf.Height = 70;
            this.grpAtf.Padding = new System.Windows.Forms.Padding(5);
            
            // Controls inside grpAtf
            // Company
            var lblAtfComp = new System.Windows.Forms.Label { Text = "Company:", Location = new System.Drawing.Point(10, 25), AutoSize = true, ForeColor = System.Drawing.Color.DimGray };
            this.txtAtfCompany = new System.Windows.Forms.TextBox { Location = new System.Drawing.Point(75, 22), Width = 50, Text = "EF" };
            
            // Warehouse
            var lblAtfWh = new System.Windows.Forms.Label { Text = "WhCode:", Location = new System.Drawing.Point(135, 25), AutoSize = true, ForeColor = System.Drawing.Color.DimGray };
            this.txtAtfWarehouse = new System.Windows.Forms.TextBox { Location = new System.Drawing.Point(195, 22), Width = 50, Text = "01" };

            // Status
            var lblAtfStat = new System.Windows.Forms.Label { Text = "Status:", Location = new System.Drawing.Point(255, 25), AutoSize = true, ForeColor = System.Drawing.Color.DimGray };
            this.cmbAtfStatus = new System.Windows.Forms.ComboBox { Location = new System.Drawing.Point(300, 22), Width = 80, DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList };
            this.cmbAtfStatus.Items.AddRange(new object[] { "0 (New)", "1 (Done)", "" });
            this.cmbAtfStatus.SelectedIndex = 0;

            // Order (Optional)
            var lblAtfOrder = new System.Windows.Forms.Label { Text = "Order#:", Location = new System.Drawing.Point(390, 25), AutoSize = true, ForeColor = System.Drawing.Color.DimGray };
            this.txtAtfOrder = new System.Windows.Forms.TextBox { Location = new System.Drawing.Point(440, 22), Width = 100 };

            // Button
            this.btnGetAtf = new System.Windows.Forms.Button();
            this.btnGetAtf.Text = "📥 GET List";
            this.btnGetAtf.Location = new System.Drawing.Point(560, 20);
            this.btnGetAtf.Size = new System.Drawing.Size(100, 27);
            this.btnGetAtf.BackColor = System.Drawing.Color.FromArgb(255, 159, 67); // Different color
            this.btnGetAtf.ForeColor = System.Drawing.Color.White;
            this.btnGetAtf.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnGetAtf.Cursor = System.Windows.Forms.Cursors.Hand;

            // 
            // btnGetOutbound
            // 
            this.btnGetOutbound = new System.Windows.Forms.Button();
            this.btnGetOutbound.Text = "📤 GET Outbound";
            this.btnGetOutbound.Location = new System.Drawing.Point(670, 20);
            this.btnGetOutbound.Size = new System.Drawing.Size(120, 27);
            this.btnGetOutbound.BackColor = System.Drawing.Color.FromArgb(52, 152, 219); // Blue
            this.btnGetOutbound.ForeColor = System.Drawing.Color.White;
            this.btnGetOutbound.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnGetOutbound.Cursor = System.Windows.Forms.Cursors.Hand;

            this.grpAtf.Controls.Add(lblAtfComp);
            this.grpAtf.Controls.Add(this.txtAtfCompany);
            this.grpAtf.Controls.Add(lblAtfWh);
            this.grpAtf.Controls.Add(this.txtAtfWarehouse);
            this.grpAtf.Controls.Add(lblAtfStat);
            this.grpAtf.Controls.Add(this.cmbAtfStatus);
            this.grpAtf.Controls.Add(lblAtfOrder);
            this.grpAtf.Controls.Add(this.txtAtfOrder);
            this.grpAtf.Controls.Add(this.btnGetAtf);
            this.grpAtf.Controls.Add(this.btnGetOutbound);

            // Add grpAtf to pnlTop (Correct Order: Params -> Atf -> Operations)
            // Since Params is already added, we add Atf, then Operations. 
            // Note: In InitializeComponent, the order of adding determines docking if Dock=Top.
            // Existing: pnlTop.Controls.Add(grpOperations); pnlTop.Controls.Add(grpParamsAuto);
            // Since Params is Top, it stays top. Operations is Fill.
            // We need to change Dock of Operations to Top or Fill? Fill takes remaining.
            // If we add Atf as Top, it should be added BEFORE Operations but AFTER Params? 
            // Actually, reverse order of adding for Dock.Top: The last added Dock.Top is at the VERY Top? No, first added is at top edge.
            
            // Re-doing the add logic for PnlTop in the block below:
            this.pnlTop.Controls.Clear();
            this.pnlTop.Controls.Add(this.grpOperations); // Fill (Last)
            this.pnlTop.Controls.Add(this.grpAtf);        // Top (Middle)
            this.pnlTop.Controls.Add(this.grpParamsAuto); // Top (First)
            
            // ... rest of previous init ...
            this.grpParamsAuto.Controls.Add(this.lblHoursManual);
            // (Keep existing controls inside grpParamsAuto)

            // Adjust grpOperations Location/Size not strictly needed if docked, but good to be clean
            
            // Removed premature ResumeLayout and misplaced fields


            this.grpParamsAuto.Controls.Add(this.nudHoursManual);
            this.grpParamsAuto.Controls.Add(this.lblWhManual);
            this.grpParamsAuto.Controls.Add(this.txtWarehouseManual);
            this.grpParamsAuto.Controls.Add(this.lblDaysManual);
            this.grpParamsAuto.Controls.Add(this.nudDaysManual);
            this.grpParamsAuto.Controls.Add(this.lblCompanyManual);
            this.grpParamsAuto.Controls.Add(this.txtCompanyManual);
            this.grpParamsAuto.Controls.Add(this.lblMovementManual);
            this.grpParamsAuto.Controls.Add(this.txtMovementManual);
            this.grpParamsAuto.Controls.Add(this.nudInterval);
            this.grpParamsAuto.Controls.Add(this.lblInterval);
            this.grpParamsAuto.Controls.Add(this.chkAutoTimer);
            this.grpParamsAuto.Controls.Add(this.btnClearLog);
            this.grpParamsAuto.Dock = System.Windows.Forms.DockStyle.Top;
            this.grpParamsAuto.Location = new System.Drawing.Point(5, 5);
            this.grpParamsAuto.Name = "grpParamsAuto";
            this.grpParamsAuto.Size = new System.Drawing.Size(1022, 85);
            this.grpParamsAuto.TabIndex = 0;
            this.grpParamsAuto.TabStop = false;
            this.grpParamsAuto.Text = "🔍 Manual Operations Parameters & ⏱️ Automation";
            this.grpParamsAuto.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.grpParamsAuto.ForeColor = System.Drawing.Color.FromArgb(50, 50, 80);
            
            // 
            // lblHoursManual
            // 
            this.lblHoursManual.AutoSize = true;
            this.lblHoursManual.Location = new System.Drawing.Point(10, 22);
            this.lblHoursManual.Name = "lblHoursManual";
            this.lblHoursManual.Size = new System.Drawing.Size(85, 15);
            this.lblHoursManual.TabIndex = 0;
            this.lblHoursManual.Text = "Last N Hours:";
            this.lblHoursManual.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblHoursManual.ForeColor = System.Drawing.Color.FromArgb(60, 60, 60);
            
            // 
            // nudHoursManual
            // 
            this.nudHoursManual.Location = new System.Drawing.Point(95, 20);
            this.nudHoursManual.Maximum = new decimal(new int[] { 99999, 0, 0, 0 });
            this.nudHoursManual.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudHoursManual.Name = "nudHoursManual";
            this.nudHoursManual.Size = new System.Drawing.Size(60, 23);
            this.nudHoursManual.TabIndex = 1;
            this.nudHoursManual.Value = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudHoursManual.Font = new System.Drawing.Font("Segoe UI", 9F);
            
            // 
            // lblWhManual
            // 
            this.lblWhManual.AutoSize = true;
            this.lblWhManual.Location = new System.Drawing.Point(170, 22);
            this.lblWhManual.Name = "lblWhManual";
            this.lblWhManual.Size = new System.Drawing.Size(75, 15);
            this.lblWhManual.TabIndex = 2;
            this.lblWhManual.Text = "Warehouse:";
            this.lblWhManual.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblWhManual.ForeColor = System.Drawing.Color.FromArgb(60, 60, 60);
            
            // 
            // txtWarehouseManual
            // 
            this.txtWarehouseManual.Location = new System.Drawing.Point(245, 20);
            this.txtWarehouseManual.Name = "txtWarehouseManual";
            this.txtWarehouseManual.Size = new System.Drawing.Size(120, 23);
            this.txtWarehouseManual.TabIndex = 3;
            this.txtWarehouseManual.Font = new System.Drawing.Font("Segoe UI", 9F);

            
            // 
            // lblDaysManual
            // 
            this.lblDaysManual.AutoSize = true;
            this.lblDaysManual.Location = new System.Drawing.Point(10, 52); 
            this.lblDaysManual.Name = "lblDaysManual";
            this.lblDaysManual.Size = new System.Drawing.Size(85, 15);
            this.lblDaysManual.TabIndex = 7;
            this.lblDaysManual.Text = "Last N Days:";
            this.lblDaysManual.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblDaysManual.ForeColor = System.Drawing.Color.FromArgb(60, 60, 60);

            // 
            // nudDaysManual
            // 
            this.nudDaysManual.Location = new System.Drawing.Point(95, 50);
            this.nudDaysManual.Maximum = new decimal(new int[] { 99999, 0, 0, 0 });
            this.nudDaysManual.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudDaysManual.Name = "nudDaysManual";
            this.nudDaysManual.Size = new System.Drawing.Size(60, 23);
            this.nudDaysManual.TabIndex = 8;
            this.nudDaysManual.Value = new decimal(new int[] { 7, 0, 0, 0 });
            this.nudDaysManual.Font = new System.Drawing.Font("Segoe UI", 9F);

            // 
            // lblCompanyManual
            // 
            this.lblCompanyManual.AutoSize = true;
            this.lblCompanyManual.Location = new System.Drawing.Point(170, 52);
            this.lblCompanyManual.Name = "lblCompanyManual";
            this.lblCompanyManual.Size = new System.Drawing.Size(75, 15);
            this.lblCompanyManual.TabIndex = 9;
            this.lblCompanyManual.Text = "Company:";
            this.lblCompanyManual.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblCompanyManual.ForeColor = System.Drawing.Color.FromArgb(60, 60, 60);

            // 
            // txtCompanyManual
            // 
            this.txtCompanyManual.Location = new System.Drawing.Point(245, 50);
            this.txtCompanyManual.Name = "txtCompanyManual";
            this.txtCompanyManual.Size = new System.Drawing.Size(60, 23);
            this.txtCompanyManual.TabIndex = 10;
            this.txtCompanyManual.Font = new System.Drawing.Font("Segoe UI", 9F);

            // 
            // lblMovementManual
            // 
            this.lblMovementManual.AutoSize = true;
            this.lblMovementManual.Location = new System.Drawing.Point(315, 52);
            this.lblMovementManual.Name = "lblMovementManual";
            this.lblMovementManual.Size = new System.Drawing.Size(70, 15);
            this.lblMovementManual.TabIndex = 11;
            this.lblMovementManual.Text = "Movement:";
            this.lblMovementManual.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblMovementManual.ForeColor = System.Drawing.Color.FromArgb(60, 60, 60);

            // 
            // txtMovementManual
            // 
            this.txtMovementManual.Location = new System.Drawing.Point(390, 50);
            this.txtMovementManual.Name = "txtMovementManual";
            this.txtMovementManual.Size = new System.Drawing.Size(120, 23);
            this.txtMovementManual.TabIndex = 12;
            this.txtMovementManual.Text = "WMS_to_Host";
            this.txtMovementManual.Font = new System.Drawing.Font("Segoe UI", 9F);

            // 
            // chkAutoTimer
            // 
            this.chkAutoTimer.AutoSize = true;
            this.chkAutoTimer.Location = new System.Drawing.Point(410, 21);
            this.chkAutoTimer.Name = "chkAutoTimer";
            this.chkAutoTimer.Size = new System.Drawing.Size(85, 19);
            this.chkAutoTimer.TabIndex = 4;
            this.chkAutoTimer.Text = "Auto-Timer";
            this.chkAutoTimer.UseVisualStyleBackColor = true;
            this.chkAutoTimer.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.chkAutoTimer.ForeColor = System.Drawing.Color.FromArgb(60, 60, 60);
            
            // 
            // lblInterval
            // 
            this.lblInterval.AutoSize = true;
            this.lblInterval.Location = new System.Drawing.Point(510, 22);
            this.lblInterval.Name = "lblInterval";
            this.lblInterval.Size = new System.Drawing.Size(70, 15);
            this.lblInterval.TabIndex = 5;
            this.lblInterval.Text = "Interval(m):";
            this.lblInterval.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblInterval.ForeColor = System.Drawing.Color.FromArgb(60, 60, 60);
            
            // 
            // nudInterval
            // 
            this.nudInterval.Location = new System.Drawing.Point(585, 19);
            this.nudInterval.Maximum = new decimal(new int[] { 1440, 0, 0, 0 });
            this.nudInterval.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudInterval.Name = "nudInterval";
            this.nudInterval.Size = new System.Drawing.Size(60, 23);
            this.nudInterval.TabIndex = 6;
            this.nudInterval.Value = new decimal(new int[] { 60, 0, 0, 0 });
            this.nudInterval.Font = new System.Drawing.Font("Segoe UI", 9F);
            
            // 
            // grpOperations
            // 
this.grpOperations.Controls.Add(this.pnlOperations);
            this.grpOperations.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpOperations.Location = new System.Drawing.Point(5, 55);
            this.grpOperations.Name = "grpOperations";
            this.grpOperations.Size = new System.Drawing.Size(1022, 160);
            this.grpOperations.TabIndex = 1;
            this.grpOperations.Text = "📦 Operations";
           // 
            // pnlOperations
            // 
            this.pnlOperations.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlOperations.Location = new System.Drawing.Point(3, 19);
            this.pnlOperations.Name = "pnlOperations";
            this.pnlOperations.Size = new System.Drawing.Size(1016, 138);
            this.pnlOperations.AutoScroll = true;
            // 
            // 
            // btnClearLog
            // 
            this.btnClearLog.Location = new System.Drawing.Point(900, 20);
            this.btnClearLog.Name = "btnClearLog";
            this.btnClearLog.Size = new System.Drawing.Size(100, 35);
            this.btnClearLog.TabIndex = 1;
            this.btnClearLog.Text = "🗑️ Clear Log";
            this.btnClearLog.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnClearLog.BackColor = System.Drawing.Color.FromArgb(231, 76, 60);
            this.btnClearLog.ForeColor = System.Drawing.Color.White;
            // 
            // pnlLogHeader
            // 
            this.pnlLogHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlLogHeader.Height = 25;
            this.pnlLogHeader.Controls.Add(this.lblLogTitle);
            this.pnlLogHeader.BackColor = System.Drawing.Color.FromArgb(240, 240, 245);
            
            // 
            // lblLogTitle
            // 
            this.lblLogTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblLogTitle.Text = "📋 Activity Log  (↕ Drag splitter to resize)";
            this.lblLogTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.lblLogTitle.ForeColor = System.Drawing.Color.FromArgb(50, 50, 80);
            this.lblLogTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblLogTitle.Padding = new System.Windows.Forms.Padding(5, 0, 0, 0);
            
            // 
            // rtbLog
            // 
            this.rtbLog.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbLog.Location = new System.Drawing.Point(0, 25);
            this.rtbLog.Name = "rtbLog";
            this.rtbLog.ReadOnly = true;
            this.rtbLog.Size = new System.Drawing.Size(1032, 334);
            this.rtbLog.TabIndex = 0;
            this.rtbLog.Text = "";
            this.rtbLog.Font = new System.Drawing.Font("Consolas", 9.5F, System.Drawing.FontStyle.Regular);
            this.rtbLog.BackColor = System.Drawing.Color.FromArgb(252, 252, 255);
            this.rtbLog.ForeColor = System.Drawing.Color.FromArgb(30, 30, 30);
            this.rtbLog.BorderStyle = System.Windows.Forms.BorderStyle.None;
            
            // 
            // statusStrip1
            // 
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { 
                this.lblStatus,
                this.lblProgress,
                this.progressBar
            });
            this.statusStrip1.Location = new System.Drawing.Point(5, 590);
            this.statusStrip1.Name = "statusStrip1";
            this.statusStrip1.Size = new System.Drawing.Size(1032, 22);
            this.statusStrip1.TabIndex = 1;
            this.statusStrip1.Text = "statusStrip1";
            this.statusStrip1.BackColor = System.Drawing.Color.FromArgb(50, 50, 70);
            
            // 
            // lblStatus
            // 
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(50, 17);
            this.lblStatus.Text = "✅ Ready";
            this.lblStatus.ForeColor = System.Drawing.Color.FromArgb(180, 255, 180);
            this.lblStatus.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblStatus.Spring = true;
            this.lblStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            
            // 
            // lblProgress
            // 
            this.lblProgress.Name = "lblProgress";
            this.lblProgress.Size = new System.Drawing.Size(150, 17);
            this.lblProgress.Text = "";
            this.lblProgress.ForeColor = System.Drawing.Color.FromArgb(200, 220, 255);
            this.lblProgress.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblProgress.Visible = false;
            
            // 
            // progressBar
            // 
            this.progressBar.Name = "progressBar";
            this.progressBar.Size = new System.Drawing.Size(120, 16);
            this.progressBar.Style = System.Windows.Forms.ProgressBarStyle.Blocks;
            this.progressBar.Visible = false;
            
            // 
            // tabSettings
            // 
            this.tabSettings.Controls.Add(this.lblSql);
            this.tabSettings.Controls.Add(this.txtSqlConn);
            this.tabSettings.Controls.Add(this.lblApi);
            this.tabSettings.Controls.Add(this.txtApiUrl);
            this.tabSettings.Controls.Add(this.lblUser);
            this.tabSettings.Controls.Add(this.txtApiUser);
            this.tabSettings.Controls.Add(this.lblPass);
            this.tabSettings.Controls.Add(this.txtApiPass);
            this.tabSettings.Controls.Add(this.btnTogglePassword);
            this.tabSettings.Controls.Add(this.lblWh);
            this.tabSettings.Controls.Add(this.txtWarehouse);
            this.tabSettings.Controls.Add(this.lblHours);
            this.tabSettings.Controls.Add(this.nudHours);
            this.tabSettings.Controls.Add(this.lblDays);
            this.tabSettings.Controls.Add(this.nudDays);
            this.tabSettings.Controls.Add(this.btnSaveSettings);
            this.tabSettings.Location = new System.Drawing.Point(4, 29);
            this.tabSettings.Name = "tabSettings";
            this.tabSettings.Padding = new System.Windows.Forms.Padding(20);
            this.tabSettings.Size = new System.Drawing.Size(1042, 617);
            this.tabSettings.TabIndex = 1;
            this.tabSettings.Text = "⚙️ Settings";
            this.tabSettings.UseVisualStyleBackColor = true;
            
            // 
            // lblSql
            // 
            this.lblSql.AutoSize = true;
            this.lblSql.Location = new System.Drawing.Point(25, 30);
            this.lblSql.Name = "lblSql";
            this.lblSql.Size = new System.Drawing.Size(150, 19);
            this.lblSql.TabIndex = 0;
            this.lblSql.Text = "SQL Connection String:";
            this.lblSql.Font = new System.Drawing.Font("Segoe UI Semibold", 10F);
            this.lblSql.ForeColor = System.Drawing.Color.FromArgb(50, 50, 80);
            
            // 
            // txtSqlConn
            // 
            this.txtSqlConn.Location = new System.Drawing.Point(200, 27);
            this.txtSqlConn.Name = "txtSqlConn";
            this.txtSqlConn.Size = new System.Drawing.Size(600, 27);
            this.txtSqlConn.TabIndex = 1;
            this.txtSqlConn.Font = new System.Drawing.Font("Segoe UI", 10F);
            
            // 
            // lblApi
            // 
            this.lblApi.AutoSize = true;
            this.lblApi.Location = new System.Drawing.Point(25, 75);
            this.lblApi.Name = "lblApi";
            this.lblApi.Size = new System.Drawing.Size(65, 19);
            this.lblApi.TabIndex = 2;
            this.lblApi.Text = "API URL:";
            this.lblApi.Font = new System.Drawing.Font("Segoe UI Semibold", 10F);
            this.lblApi.ForeColor = System.Drawing.Color.FromArgb(50, 50, 80);
            
            // 
            // txtApiUrl
            // 
            this.txtApiUrl.Location = new System.Drawing.Point(200, 72);
            this.txtApiUrl.Name = "txtApiUrl";
            this.txtApiUrl.Size = new System.Drawing.Size(600, 27);
            this.txtApiUrl.TabIndex = 3;
            this.txtApiUrl.Font = new System.Drawing.Font("Segoe UI", 10F);
            
            // 
            // lblUser
            // 
            this.lblUser.AutoSize = true;
            this.lblUser.Location = new System.Drawing.Point(25, 120);
            this.lblUser.Name = "lblUser";
            this.lblUser.Size = new System.Drawing.Size(100, 19);
            this.lblUser.TabIndex = 4;
            this.lblUser.Text = "API Username:";
            this.lblUser.Font = new System.Drawing.Font("Segoe UI Semibold", 10F);
            this.lblUser.ForeColor = System.Drawing.Color.FromArgb(50, 50, 80);
            
            // 
            // txtApiUser
            // 
            this.txtApiUser.Location = new System.Drawing.Point(200, 117);
            this.txtApiUser.Name = "txtApiUser";
            this.txtApiUser.Size = new System.Drawing.Size(300, 27);
            this.txtApiUser.TabIndex = 5;
            this.txtApiUser.Font = new System.Drawing.Font("Segoe UI", 10F);
            
            // 
            // lblPass
            // 
            this.lblPass.AutoSize = true;
            this.lblPass.Location = new System.Drawing.Point(25, 165);
            this.lblPass.Name = "lblPass";
            this.lblPass.Size = new System.Drawing.Size(95, 19);
            this.lblPass.TabIndex = 6;
            this.lblPass.Text = "API Password:";
            this.lblPass.Font = new System.Drawing.Font("Segoe UI Semibold", 10F);
            this.lblPass.ForeColor = System.Drawing.Color.FromArgb(50, 50, 80);
            
            // 
            // txtApiPass
            // 
            this.txtApiPass.Location = new System.Drawing.Point(200, 162);
            this.txtApiPass.Name = "txtApiPass";
            this.txtApiPass.PasswordChar = '●';
            this.txtApiPass.Size = new System.Drawing.Size(300, 27);
            this.txtApiPass.TabIndex = 7;
            this.txtApiPass.Font = new System.Drawing.Font("Segoe UI", 10F);
            
            // 
            // btnTogglePassword
            // 
            this.btnTogglePassword.Location = new System.Drawing.Point(510, 162);
            this.btnTogglePassword.Name = "btnTogglePassword";
            this.btnTogglePassword.Size = new System.Drawing.Size(35, 27);
            this.btnTogglePassword.TabIndex = 8;
            this.btnTogglePassword.Text = "👁️";
            this.btnTogglePassword.UseVisualStyleBackColor = false;
            this.btnTogglePassword.BackColor = System.Drawing.Color.FromArgb(230, 230, 235);
            this.btnTogglePassword.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnTogglePassword.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(200, 200, 200);
            this.btnTogglePassword.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnTogglePassword.Font = new System.Drawing.Font("Segoe UI", 9F);
            
            // 
            // lblWh
            // 
            this.lblWh.AutoSize = true;
            this.lblWh.Location = new System.Drawing.Point(25, 210);
            this.lblWh.Name = "lblWh";
            this.lblWh.Size = new System.Drawing.Size(125, 19);
            this.lblWh.TabIndex = 9;
            this.lblWh.Text = "Warehouse Codes:";
            this.lblWh.Font = new System.Drawing.Font("Segoe UI Semibold", 10F);
            this.lblWh.ForeColor = System.Drawing.Color.FromArgb(50, 50, 80);
            
            // 
            // txtWarehouse
            // 
            this.txtWarehouse.Location = new System.Drawing.Point(200, 207);
            this.txtWarehouse.Name = "txtWarehouse";
            this.txtWarehouse.Size = new System.Drawing.Size(600, 27);
            this.txtWarehouse.TabIndex = 10;
            this.txtWarehouse.Font = new System.Drawing.Font("Segoe UI", 10F);
            
            // 
            // lblHours
            // 
            this.lblHours.AutoSize = true;
            this.lblHours.Location = new System.Drawing.Point(25, 255);
            this.lblHours.Name = "lblHours";
            this.lblHours.Size = new System.Drawing.Size(155, 19);
            this.lblHours.TabIndex = 10;
            this.lblHours.Text = "Last N Hours (Updates):";
            this.lblHours.Font = new System.Drawing.Font("Segoe UI Semibold", 10F);
            this.lblHours.ForeColor = System.Drawing.Color.FromArgb(50, 50, 80);

            // 
            // nudHours
            // 
            this.nudHours.Location = new System.Drawing.Point(200, 253);
            this.nudHours.Maximum = new decimal(new int[] { 99999, 0, 0, 0 });
            this.nudHours.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudHours.Name = "nudHours";
            this.nudHours.Size = new System.Drawing.Size(80, 27);
            this.nudHours.TabIndex = 12;
            this.nudHours.Value = new decimal(new int[] { 100, 0, 0, 0 });
            this.nudHours.Font = new System.Drawing.Font("Segoe UI", 10F);

            // 
            // lblDays
            // 
            this.lblDays.AutoSize = true;
            this.lblDays.Location = new System.Drawing.Point(25, 300);
            this.lblDays.Name = "lblDays";
            this.lblDays.Size = new System.Drawing.Size(145, 19);
            this.lblDays.TabIndex = 12;
            this.lblDays.Text = "Last N Days (Orders):";
            this.lblDays.Font = new System.Drawing.Font("Segoe UI Semibold", 10F);
            this.lblDays.ForeColor = System.Drawing.Color.FromArgb(50, 50, 80);

            // 
            // nudDays
            // 
            this.nudDays.Location = new System.Drawing.Point(200, 298);
            this.nudDays.Maximum = new decimal(new int[] { 99999, 0, 0, 0 });
            this.nudDays.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudDays.Name = "nudDays";
            this.nudDays.Size = new System.Drawing.Size(80, 27);
            this.nudDays.TabIndex = 14;
            this.nudDays.Value = new decimal(new int[] { 7, 0, 0, 0 });
            this.nudDays.Font = new System.Drawing.Font("Segoe UI", 10F);

            // 
            // lblServiceInterval
            // 
            this.lblServiceInterval = new System.Windows.Forms.Label();
            this.lblServiceInterval.AutoSize = true;
            this.lblServiceInterval.Location = new System.Drawing.Point(25, 345);
            this.lblServiceInterval.Name = "lblServiceInterval";
            this.lblServiceInterval.Size = new System.Drawing.Size(170, 19);
            this.lblServiceInterval.Text = "Service Interval (min):";
            this.lblServiceInterval.Font = new System.Drawing.Font("Segoe UI Semibold", 10F);
            this.lblServiceInterval.ForeColor = System.Drawing.Color.FromArgb(50, 50, 80);

            // 
            // nudServiceInterval
            // 
            this.nudServiceInterval = new System.Windows.Forms.NumericUpDown();
            this.nudServiceInterval.Location = new System.Drawing.Point(200, 343);
            this.nudServiceInterval.Maximum = new decimal(new int[] { 1440, 0, 0, 0 });
            this.nudServiceInterval.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudServiceInterval.Name = "nudServiceInterval";
            this.nudServiceInterval.Size = new System.Drawing.Size(80, 27);
            this.nudServiceInterval.Value = new decimal(new int[] { 10, 0, 0, 0 });
            this.nudServiceInterval.Font = new System.Drawing.Font("Segoe UI", 10F);

            // 
            // lblServiceNote
            // 
            this.lblServiceNote = new System.Windows.Forms.Label();
            this.lblServiceNote.AutoSize = true;
            this.lblServiceNote.Location = new System.Drawing.Point(290, 347);
            this.lblServiceNote.Name = "lblServiceNote";
            this.lblServiceNote.Text = "⚠️ Service restart required after change";
            this.lblServiceNote.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Italic);
            this.lblServiceNote.ForeColor = System.Drawing.Color.FromArgb(180, 100, 40);

            this.tabSettings.Controls.Add(this.lblServiceInterval);
            this.tabSettings.Controls.Add(this.nudServiceInterval);
            this.tabSettings.Controls.Add(this.lblServiceNote);

            // 
            // btnSaveSettings
            // 
            this.btnSaveSettings.Location = new System.Drawing.Point(200, 395);
            this.btnSaveSettings.Name = "btnSaveSettings";
            this.btnSaveSettings.Size = new System.Drawing.Size(150, 45);
            this.btnSaveSettings.TabIndex = 15;
            this.btnSaveSettings.Text = "💾 Save Settings";
            this.btnSaveSettings.UseVisualStyleBackColor = false;
            this.btnSaveSettings.BackColor = System.Drawing.Color.FromArgb(70, 130, 180);
            this.btnSaveSettings.ForeColor = System.Drawing.Color.White;
            this.btnSaveSettings.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSaveSettings.Font = new System.Drawing.Font("Segoe UI Semibold", 11F);
            this.btnSaveSettings.Cursor = System.Windows.Forms.Cursors.Hand;
            
            //
            // pnlHeader
            //
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Height = 56;
            this.pnlHeader.BackColor = System.Drawing.Color.FromArgb(28, 42, 68);
            this.pnlHeader.Controls.Add(this.lblAppSubtitle);
            this.pnlHeader.Controls.Add(this.lblAppTitle);

            //
            // lblAppTitle
            //
            this.lblAppTitle.Text = "Nebim ↔ Ulustrans WMS Integratör";
            this.lblAppTitle.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Bold);
            this.lblAppTitle.ForeColor = System.Drawing.Color.White;
            this.lblAppTitle.AutoSize = true;
            this.lblAppTitle.Location = new System.Drawing.Point(15, 8);

            //
            // lblAppSubtitle
            //
            this.lblAppSubtitle.Text = "Gerçek zamanlı depo senkronizasyonu ve sipariş yönetimi";
            this.lblAppSubtitle.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Italic);
            this.lblAppSubtitle.ForeColor = System.Drawing.Color.FromArgb(155, 195, 245);
            this.lblAppSubtitle.AutoSize = true;
            this.lblAppSubtitle.Location = new System.Drawing.Point(17, 33);

            //
            // autoTimer
            //
            this.autoTimer.Interval = 3600000;
            
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1050, 650);
            this.Controls.Add(this.tabControl1);
            this.Controls.Add(this.pnlHeader);
            this.Name = "MainForm";
            this.Text = "Nebim ↔ Ulustrans WMS Integratör";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.MinimumSize = new System.Drawing.Size(1000, 650);
            this.BackColor = System.Drawing.Color.FromArgb(240, 242, 248);
            
            this.tabControl1.ResumeLayout(false);
            this.tabDashboard.ResumeLayout(false);
            this.tabDashboard.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer)).EndInit();
            this.splitContainer.Panel1.ResumeLayout(false);
            this.splitContainer.Panel2.ResumeLayout(false);
            this.splitContainer.ResumeLayout(false);
            this.pnlTop.ResumeLayout(false);
            this.grpParamsAuto.ResumeLayout(false);
            this.grpParamsAuto.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudHours)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudHoursManual)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudInterval)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudDays)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudDaysManual)).EndInit();
            this.grpOperations.ResumeLayout(false);
            this.pnlLogHeader.ResumeLayout(false);
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            this.tabSettings.ResumeLayout(false);
            this.tabSettings.PerformLayout();
            this.pnlHeader.ResumeLayout(false);
            this.ResumeLayout(false);
        }
        private System.Windows.Forms.Label lblMovementManual;
        private System.Windows.Forms.TextBox txtMovementManual;
        private System.Windows.Forms.Label lblHoursManual;
        private System.Windows.Forms.NumericUpDown nudHoursManual;
        private System.Windows.Forms.Label lblWhManual;
        private System.Windows.Forms.TextBox txtWarehouseManual;
        private System.Windows.Forms.Label lblDaysManual;
        private System.Windows.Forms.NumericUpDown nudDaysManual;
        private System.Windows.Forms.Label lblDays;
        private System.Windows.Forms.NumericUpDown nudDays;
        private System.Windows.Forms.Label lblCompanyManual;
        private System.Windows.Forms.TextBox txtCompanyManual;
        public System.Windows.Forms.GroupBox grpAtf;
        public System.Windows.Forms.TextBox txtAtfCompany;
        public System.Windows.Forms.TextBox txtAtfWarehouse;
        public System.Windows.Forms.ComboBox cmbAtfStatus;
        public System.Windows.Forms.TextBox txtAtfOrder;
        public System.Windows.Forms.Button btnGetAtf;
        public System.Windows.Forms.Button btnGetOutbound;
        private System.Windows.Forms.Label lblServiceInterval;
        private System.Windows.Forms.NumericUpDown nudServiceInterval;
        private System.Windows.Forms.Label lblServiceNote;
        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Label lblAppTitle;
        private System.Windows.Forms.Label lblAppSubtitle;
    }
}
