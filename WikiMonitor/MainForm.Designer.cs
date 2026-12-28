namespace WikiMonitor;

partial class MainForm
{
    /// <summary>Required designer variable.</summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>Clean up any resources being used.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        menuStrip = new MenuStrip();
        mnuFile = new ToolStripMenuItem();
        mnuFileBundle = new ToolStripMenuItem();
        mnuFileOpenFolder = new ToolStripMenuItem();
        sepFile1 = new ToolStripSeparator();
        mnuFileExit = new ToolStripMenuItem();
        mnuStream = new ToolStripMenuItem();
        mnuStreamStart = new ToolStripMenuItem();
        mnuStreamStop = new ToolStripMenuItem();
        mnuStreamPause = new ToolStripMenuItem();
        sepStream1 = new ToolStripSeparator();
        mnuStreamRecord = new ToolStripMenuItem();
        mnuStreamReset = new ToolStripMenuItem();
        mnuReports = new ToolStripMenuItem();
        mnuReportBundle = new ToolStripMenuItem();
        mnuReportHtml = new ToolStripMenuItem();
        mnuReportMarkdown = new ToolStripMenuItem();
        mnuReportCsv = new ToolStripMenuItem();
        mnuReportJson = new ToolStripMenuItem();
        mnuReportSvg = new ToolStripMenuItem();
        mnuCapture = new ToolStripMenuItem();
        mnuCapturePng = new ToolStripMenuItem();
        mnuCaptureFull = new ToolStripMenuItem();
        mnuCapturePdf = new ToolStripMenuItem();
        mnuView = new ToolStripMenuItem();
        mnuViewScope = new ToolStripMenuItem();
        sepView1 = new ToolStripSeparator();
        mnuViewOverview = new ToolStripMenuItem();
        mnuViewLive = new ToolStripMenuItem();
        mnuViewVisual = new ToolStripMenuItem();
        mnuViewRankings = new ToolStripMenuItem();
        mnuViewAlerts = new ToolStripMenuItem();
        mnuViewLogs = new ToolStripMenuItem();
        sepView2 = new ToolStripSeparator();
        mnuViewFullScreen = new ToolStripMenuItem();
        mnuViewOnTop = new ToolStripMenuItem();
        mnuHelp = new ToolStripMenuItem();
        mnuHelpStream = new ToolStripMenuItem();
        mnuHelpAbout = new ToolStripMenuItem();
        toolStrip = new ToolStrip();
        btnStart = new ToolStripButton();
        btnStop = new ToolStripButton();
        btnPause = new ToolStripButton();
        sepTool1 = new ToolStripSeparator();
        lblBackfill = new ToolStripLabel();
        cmbBackfill = new ToolStripComboBox();
        sepTool2 = new ToolStripSeparator();
        btnRecord = new ToolStripButton();
        btnReset = new ToolStripButton();
        sepTool3 = new ToolStripSeparator();
        ddbReport = new ToolStripDropDownButton();
        ddBundle = new ToolStripMenuItem();
        ddHtml = new ToolStripMenuItem();
        ddMarkdown = new ToolStripMenuItem();
        ddCsv = new ToolStripMenuItem();
        ddJson = new ToolStripMenuItem();
        ddSvg = new ToolStripMenuItem();
        ddbCapture = new ToolStripDropDownButton();
        ddPng = new ToolStripMenuItem();
        ddFull = new ToolStripMenuItem();
        ddPdf = new ToolStripMenuItem();
        btnFolder = new ToolStripButton();
        sepTool4 = new ToolStripSeparator();
        btnScope = new ToolStripButton();
        statusStrip = new StatusStrip();
        lblState = new ToolStripStatusLabel();
        lblMessage = new ToolStripStatusLabel();
        lblRate = new ToolStripStatusLabel();
        lblCount = new ToolStripStatusLabel();
        lblRecording = new ToolStripStatusLabel();
        lblMemory = new ToolStripStatusLabel();
        pnlScope = new Panel();
        flpScope = new FlowLayoutPanel();
        lblScopeHeader = new Label();
        lblProjects = new Label();
        clbProjects = new CheckedListBox();
        lblLanguages = new Label();
        txtLanguages = new TextBox();
        lblTypes = new Label();
        chkEdits = new CheckBox();
        chkNew = new CheckBox();
        chkLog = new CheckBox();
        chkCategorize = new CheckBox();
        lblActors = new Label();
        chkHumans = new CheckBox();
        chkUnregistered = new CheckBox();
        chkBots = new CheckBox();
        chkExcludeMinor = new CheckBox();
        lblNamespace = new Label();
        cmbNamespace = new ComboBox();
        lblMinDelta = new Label();
        numMinDelta = new NumericUpDown();
        lblKeyword = new Label();
        txtKeyword = new TextBox();
        chkRegex = new CheckBox();
        lblWatchHeader = new Label();
        lblWatchPages = new Label();
        txtWatchPages = new TextBox();
        lblWatchUsers = new Label();
        txtWatchUsers = new TextBox();
        lblAlertHeader = new Label();
        lblRemoval = new Label();
        numRemoval = new NumericUpDown();
        lblAddition = new Label();
        numAddition = new NumericUpDown();
        lblEditWar = new Label();
        numEditWar = new NumericUpDown();
        lblTrending = new Label();
        numTrending = new NumericUpDown();
        lblRapid = new Label();
        numRapid = new NumericUpDown();
        lblAppHeader = new Label();
        chkNotifications = new CheckBox();
        chkTray = new CheckBox();
        lblAutoReport = new Label();
        numAutoReport = new NumericUpDown();
        pnlApply = new Panel();
        btnApply = new Button();
        btnDefaults = new Button();
        webView = new Microsoft.Web.WebView2.WinForms.WebView2();
        trayMenu = new ContextMenuStrip(components);
        mnuTrayShow = new ToolStripMenuItem();
        mnuTrayToggle = new ToolStripMenuItem();
        sepTray1 = new ToolStripSeparator();
        mnuTrayExit = new ToolStripMenuItem();
        notifyIcon = new NotifyIcon(components);
        uiTimer = new System.Windows.Forms.Timer(components);
        slowTimer = new System.Windows.Forms.Timer(components);
        saveDialog = new SaveFileDialog();
        menuStrip.SuspendLayout();
        toolStrip.SuspendLayout();
        statusStrip.SuspendLayout();
        pnlScope.SuspendLayout();
        flpScope.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)numMinDelta).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numRemoval).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numAddition).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numEditWar).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numTrending).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numRapid).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numAutoReport).BeginInit();
        pnlApply.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)webView).BeginInit();
        trayMenu.SuspendLayout();
        SuspendLayout();
        // 
        // menuStrip
        // 
        menuStrip.BackColor = Color.FromArgb(12, 16, 22);
        menuStrip.ForeColor = Color.FromArgb(238, 242, 247);
        menuStrip.Items.AddRange(new ToolStripItem[] { mnuFile, mnuStream, mnuReports, mnuCapture, mnuView, mnuHelp });
        menuStrip.Location = new Point(0, 0);
        menuStrip.Name = "menuStrip";
        menuStrip.Size = new Size(1440, 24);
        menuStrip.TabIndex = 6;
        // 
        // mnuFile
        // 
        mnuFile.DropDownItems.AddRange(new ToolStripItem[] { mnuFileBundle, mnuFileOpenFolder, sepFile1, mnuFileExit });
        mnuFile.Name = "mnuFile";
        mnuFile.Size = new Size(37, 20);
        mnuFile.Text = "&File";
        // 
        // mnuFileBundle
        // 
        mnuFileBundle.Name = "mnuFileBundle";
        mnuFileBundle.ShortcutKeyDisplayString = "Ctrl+S";
        mnuFileBundle.Size = new Size(233, 22);
        mnuFileBundle.Text = "Save full &report bundle";
        mnuFileBundle.Click += MnuReportBundle_Click;
        // 
        // mnuFileOpenFolder
        // 
        mnuFileOpenFolder.Name = "mnuFileOpenFolder";
        mnuFileOpenFolder.ShortcutKeyDisplayString = "Ctrl+O";
        mnuFileOpenFolder.Size = new Size(233, 22);
        mnuFileOpenFolder.Text = "&Open output folder";
        mnuFileOpenFolder.Click += BtnFolder_Click;
        // 
        // sepFile1
        // 
        sepFile1.Name = "sepFile1";
        sepFile1.Size = new Size(230, 6);
        // 
        // mnuFileExit
        // 
        mnuFileExit.Name = "mnuFileExit";
        mnuFileExit.Size = new Size(233, 22);
        mnuFileExit.Text = "E&xit";
        mnuFileExit.Click += MnuFileExit_Click;
        // 
        // mnuStream
        // 
        mnuStream.DropDownItems.AddRange(new ToolStripItem[] { mnuStreamStart, mnuStreamStop, mnuStreamPause, sepStream1, mnuStreamRecord, mnuStreamReset });
        mnuStream.Name = "mnuStream";
        mnuStream.Size = new Size(56, 20);
        mnuStream.Text = "&Stream";
        // 
        // mnuStreamStart
        // 
        mnuStreamStart.Name = "mnuStreamStart";
        mnuStreamStart.ShortcutKeyDisplayString = "F5";
        mnuStreamStart.Size = new Size(246, 22);
        mnuStreamStart.Text = "&Start";
        mnuStreamStart.Click += BtnStart_Click;
        // 
        // mnuStreamStop
        // 
        mnuStreamStop.Name = "mnuStreamStop";
        mnuStreamStop.ShortcutKeyDisplayString = "Shift+F5";
        mnuStreamStop.Size = new Size(246, 22);
        mnuStreamStop.Text = "S&top";
        mnuStreamStop.Click += BtnStop_Click;
        // 
        // mnuStreamPause
        // 
        mnuStreamPause.Name = "mnuStreamPause";
        mnuStreamPause.ShortcutKeyDisplayString = "F6";
        mnuStreamPause.Size = new Size(246, 22);
        mnuStreamPause.Text = "&Freeze view";
        mnuStreamPause.Click += MnuStreamPause_Click;
        // 
        // sepStream1
        // 
        sepStream1.Name = "sepStream1";
        sepStream1.Size = new Size(243, 6);
        // 
        // mnuStreamRecord
        // 
        mnuStreamRecord.Name = "mnuStreamRecord";
        mnuStreamRecord.ShortcutKeyDisplayString = "Ctrl+R";
        mnuStreamRecord.Size = new Size(246, 22);
        mnuStreamRecord.Text = "&Record to disk (NDJSON)";
        mnuStreamRecord.Click += MnuStreamRecord_Click;
        // 
        // mnuStreamReset
        // 
        mnuStreamReset.Name = "mnuStreamReset";
        mnuStreamReset.Size = new Size(246, 22);
        mnuStreamReset.Text = "Reset st&atistics";
        mnuStreamReset.Click += BtnReset_Click;
        // 
        // mnuReports
        // 
        mnuReports.DropDownItems.AddRange(new ToolStripItem[] { mnuReportBundle, mnuReportHtml, mnuReportMarkdown, mnuReportCsv, mnuReportJson, mnuReportSvg });
        mnuReports.Name = "mnuReports";
        mnuReports.Size = new Size(59, 20);
        mnuReports.Text = "&Reports";
        // 
        // mnuReportBundle
        // 
        mnuReportBundle.Name = "mnuReportBundle";
        mnuReportBundle.Size = new Size(260, 22);
        mnuReportBundle.Text = "&Full bundle (all formats + SHA-256)";
        mnuReportBundle.Click += MnuReportBundle_Click;
        // 
        // mnuReportHtml
        // 
        mnuReportHtml.Name = "mnuReportHtml";
        mnuReportHtml.Size = new Size(260, 22);
        mnuReportHtml.Text = "&HTML report…";
        mnuReportHtml.Click += MnuReportHtml_Click;
        // 
        // mnuReportMarkdown
        // 
        mnuReportMarkdown.Name = "mnuReportMarkdown";
        mnuReportMarkdown.Size = new Size(260, 22);
        mnuReportMarkdown.Text = "&Markdown report…";
        mnuReportMarkdown.Click += MnuReportMarkdown_Click;
        // 
        // mnuReportCsv
        // 
        mnuReportCsv.Name = "mnuReportCsv";
        mnuReportCsv.Size = new Size(260, 22);
        mnuReportCsv.Text = "&CSV event data…";
        mnuReportCsv.Click += MnuReportCsv_Click;
        // 
        // mnuReportJson
        // 
        mnuReportJson.Name = "mnuReportJson";
        mnuReportJson.Size = new Size(260, 22);
        mnuReportJson.Text = "&JSON summary…";
        mnuReportJson.Click += MnuReportJson_Click;
        // 
        // mnuReportSvg
        // 
        mnuReportSvg.Name = "mnuReportSvg";
        mnuReportSvg.Size = new Size(260, 22);
        mnuReportSvg.Text = "SVG &diagrams";
        mnuReportSvg.Click += MnuReportSvg_Click;
        // 
        // mnuCapture
        // 
        mnuCapture.DropDownItems.AddRange(new ToolStripItem[] { mnuCapturePng, mnuCaptureFull, mnuCapturePdf });
        mnuCapture.Name = "mnuCapture";
        mnuCapture.Size = new Size(61, 20);
        mnuCapture.Text = "&Capture";
        // 
        // mnuCapturePng
        // 
        mnuCapturePng.Name = "mnuCapturePng";
        mnuCapturePng.ShortcutKeyDisplayString = "Ctrl+P";
        mnuCapturePng.Size = new Size(243, 22);
        mnuCapturePng.Text = "&Visible dashboard (PNG)";
        mnuCapturePng.Click += MnuCapturePng_Click;
        // 
        // mnuCaptureFull
        // 
        mnuCaptureFull.Name = "mnuCaptureFull";
        mnuCaptureFull.Size = new Size(243, 22);
        mnuCaptureFull.Text = "&Full page (PNG)";
        mnuCaptureFull.Click += MnuCaptureFull_Click;
        // 
        // mnuCapturePdf
        // 
        mnuCapturePdf.Name = "mnuCapturePdf";
        mnuCapturePdf.Size = new Size(243, 22);
        mnuCapturePdf.Text = "&PDF document";
        mnuCapturePdf.Click += MnuCapturePdf_Click;
        // 
        // mnuView
        // 
        mnuView.DropDownItems.AddRange(new ToolStripItem[] { mnuViewScope, sepView1, mnuViewOverview, mnuViewLive, mnuViewVisual, mnuViewRankings, mnuViewAlerts, mnuViewLogs, sepView2, mnuViewFullScreen, mnuViewOnTop });
        mnuView.Name = "mnuView";
        mnuView.Size = new Size(44, 20);
        mnuView.Text = "&View";
        // 
        // mnuViewScope
        // 
        mnuViewScope.Name = "mnuViewScope";
        mnuViewScope.ShortcutKeyDisplayString = "Ctrl+B";
        mnuViewScope.Size = new Size(233, 22);
        mnuViewScope.Text = "&Scope and alerts panel";
        mnuViewScope.Click += MnuViewScope_Click;
        // 
        // sepView1
        // 
        sepView1.Name = "sepView1";
        sepView1.Size = new Size(230, 6);
        // 
        // mnuViewOverview
        // 
        mnuViewOverview.Name = "mnuViewOverview";
        mnuViewOverview.ShortcutKeyDisplayString = "Ctrl+1";
        mnuViewOverview.Size = new Size(233, 22);
        mnuViewOverview.Tag = "overview";
        mnuViewOverview.Text = "&Overview";
        mnuViewOverview.Click += MnuViewTab_Click;
        // 
        // mnuViewLive
        // 
        mnuViewLive.Name = "mnuViewLive";
        mnuViewLive.ShortcutKeyDisplayString = "Ctrl+2";
        mnuViewLive.Size = new Size(233, 22);
        mnuViewLive.Tag = "live";
        mnuViewLive.Text = "&Live feed";
        mnuViewLive.Click += MnuViewTab_Click;
        // 
        // mnuViewVisual
        // 
        mnuViewVisual.Name = "mnuViewVisual";
        mnuViewVisual.ShortcutKeyDisplayString = "Ctrl+3";
        mnuViewVisual.Size = new Size(233, 22);
        mnuViewVisual.Tag = "visual";
        mnuViewVisual.Text = "&Visual lab";
        mnuViewVisual.Click += MnuViewTab_Click;
        // 
        // mnuViewRankings
        // 
        mnuViewRankings.Name = "mnuViewRankings";
        mnuViewRankings.ShortcutKeyDisplayString = "Ctrl+4";
        mnuViewRankings.Size = new Size(233, 22);
        mnuViewRankings.Tag = "rankings";
        mnuViewRankings.Text = "&Rankings";
        mnuViewRankings.Click += MnuViewTab_Click;
        // 
        // mnuViewAlerts
        // 
        mnuViewAlerts.Name = "mnuViewAlerts";
        mnuViewAlerts.ShortcutKeyDisplayString = "Ctrl+5";
        mnuViewAlerts.Size = new Size(233, 22);
        mnuViewAlerts.Tag = "alerts";
        mnuViewAlerts.Text = "&Alerts";
        mnuViewAlerts.Click += MnuViewTab_Click;
        // 
        // mnuViewLogs
        // 
        mnuViewLogs.Name = "mnuViewLogs";
        mnuViewLogs.ShortcutKeyDisplayString = "Ctrl+6";
        mnuViewLogs.Size = new Size(233, 22);
        mnuViewLogs.Tag = "logs";
        mnuViewLogs.Text = "Log ac&tions";
        mnuViewLogs.Click += MnuViewTab_Click;
        // 
        // sepView2
        // 
        sepView2.Name = "sepView2";
        sepView2.Size = new Size(230, 6);
        // 
        // mnuViewFullScreen
        // 
        mnuViewFullScreen.Name = "mnuViewFullScreen";
        mnuViewFullScreen.ShortcutKeyDisplayString = "F11";
        mnuViewFullScreen.Size = new Size(233, 22);
        mnuViewFullScreen.Text = "&Full screen";
        mnuViewFullScreen.Click += MnuViewFullScreen_Click;
        // 
        // mnuViewOnTop
        // 
        mnuViewOnTop.Name = "mnuViewOnTop";
        mnuViewOnTop.Size = new Size(233, 22);
        mnuViewOnTop.Text = "Always on &top";
        mnuViewOnTop.Click += MnuViewOnTop_Click;
        // 
        // mnuHelp
        // 
        mnuHelp.DropDownItems.AddRange(new ToolStripItem[] { mnuHelpStream, mnuHelpAbout });
        mnuHelp.Name = "mnuHelp";
        mnuHelp.Size = new Size(44, 20);
        mnuHelp.Text = "&Help";
        // 
        // mnuHelpStream
        // 
        mnuHelpStream.Name = "mnuHelpStream";
        mnuHelpStream.Size = new Size(289, 22);
        mnuHelpStream.Text = "Wikimedia &EventStreams documentation";
        mnuHelpStream.Click += MnuHelpStream_Click;
        // 
        // mnuHelpAbout
        // 
        mnuHelpAbout.Name = "mnuHelpAbout";
        mnuHelpAbout.Size = new Size(289, 22);
        mnuHelpAbout.Text = "&About WikiMonitor";
        mnuHelpAbout.Click += MnuHelpAbout_Click;
        // 
        // toolStrip
        // 
        toolStrip.BackColor = Color.FromArgb(20, 26, 34);
        toolStrip.ForeColor = Color.FromArgb(238, 242, 247);
        toolStrip.GripStyle = ToolStripGripStyle.Hidden;
        toolStrip.Items.AddRange(new ToolStripItem[] { btnStart, btnStop, btnPause, sepTool1, lblBackfill, cmbBackfill, sepTool2, btnRecord, btnReset, sepTool3, ddbReport, ddbCapture, btnFolder, sepTool4, btnScope });
        toolStrip.Location = new Point(0, 24);
        toolStrip.Name = "toolStrip";
        toolStrip.Padding = new Padding(8, 3, 8, 3);
        toolStrip.Size = new Size(1440, 29);
        toolStrip.TabIndex = 4;
        // 
        // btnStart
        // 
        btnStart.DisplayStyle = ToolStripItemDisplayStyle.Text;
        btnStart.Name = "btnStart";
        btnStart.Padding = new Padding(6, 0, 6, 0);
        btnStart.Size = new Size(60, 20);
        btnStart.Text = "▶ Start";
        btnStart.ToolTipText = "Connect to the live stream (F5)";
        btnStart.Click += BtnStart_Click;
        // 
        // btnStop
        // 
        btnStop.DisplayStyle = ToolStripItemDisplayStyle.Text;
        btnStop.Enabled = false;
        btnStop.Name = "btnStop";
        btnStop.Padding = new Padding(6, 0, 6, 0);
        btnStop.Size = new Size(60, 20);
        btnStop.Text = "■ Stop";
        btnStop.ToolTipText = "Disconnect (Shift+F5)";
        btnStop.Click += BtnStop_Click;
        // 
        // btnPause
        // 
        btnPause.CheckOnClick = true;
        btnPause.DisplayStyle = ToolStripItemDisplayStyle.Text;
        btnPause.Name = "btnPause";
        btnPause.Padding = new Padding(6, 0, 6, 0);
        btnPause.Size = new Size(96, 20);
        btnPause.Text = "❚❚ Freeze view";
        btnPause.ToolTipText = "Freeze the dashboard while collection continues (F6)";
        btnPause.Click += BtnPause_Click;
        // 
        // sepTool1
        // 
        sepTool1.Name = "sepTool1";
        sepTool1.Size = new Size(6, 23);
        // 
        // lblBackfill
        // 
        lblBackfill.Name = "lblBackfill";
        lblBackfill.Size = new Size(60, 20);
        lblBackfill.Text = "Start from";
        // 
        // cmbBackfill
        // 
        cmbBackfill.BackColor = Color.FromArgb(26, 34, 45);
        cmbBackfill.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbBackfill.FlatStyle = FlatStyle.Flat;
        cmbBackfill.ForeColor = Color.FromArgb(238, 242, 247);
        cmbBackfill.Items.AddRange(new object[] { "Now (live)", "5 minutes ago", "15 minutes ago", "60 minutes ago" });
        cmbBackfill.Name = "cmbBackfill";
        cmbBackfill.Size = new Size(130, 23);
        cmbBackfill.ToolTipText = "Replay recent history when the stream starts";
        // 
        // sepTool2
        // 
        sepTool2.Name = "sepTool2";
        sepTool2.Size = new Size(6, 23);
        // 
        // btnRecord
        // 
        btnRecord.CheckOnClick = true;
        btnRecord.DisplayStyle = ToolStripItemDisplayStyle.Text;
        btnRecord.Name = "btnRecord";
        btnRecord.Padding = new Padding(6, 0, 6, 0);
        btnRecord.Size = new Size(70, 20);
        btnRecord.Text = "● Record";
        btnRecord.ToolTipText = "Record every change in scope to NDJSON files (Ctrl+R)";
        btnRecord.Click += BtnRecord_Click;
        // 
        // btnReset
        // 
        btnReset.DisplayStyle = ToolStripItemDisplayStyle.Text;
        btnReset.Name = "btnReset";
        btnReset.Padding = new Padding(6, 0, 6, 0);
        btnReset.Size = new Size(64, 20);
        btnReset.Text = "↺ Reset";
        btnReset.ToolTipText = "Clear statistics and start a new session";
        btnReset.Click += BtnReset_Click;
        // 
        // sepTool3
        // 
        sepTool3.Name = "sepTool3";
        sepTool3.Size = new Size(6, 23);
        // 
        // ddbReport
        // 
        ddbReport.DisplayStyle = ToolStripItemDisplayStyle.Text;
        ddbReport.DropDownItems.AddRange(new ToolStripItem[] { ddBundle, ddHtml, ddMarkdown, ddCsv, ddJson, ddSvg });
        ddbReport.Name = "ddbReport";
        ddbReport.Padding = new Padding(6, 0, 6, 0);
        ddbReport.Size = new Size(72, 20);
        ddbReport.Text = "Reports";
        ddbReport.ToolTipText = "Save analysis reports";
        // 
        // ddBundle
        // 
        ddBundle.Name = "ddBundle";
        ddBundle.Size = new Size(260, 22);
        ddBundle.Text = "Full bundle (all formats + SHA-256)";
        ddBundle.Click += MnuReportBundle_Click;
        // 
        // ddHtml
        // 
        ddHtml.Name = "ddHtml";
        ddHtml.Size = new Size(260, 22);
        ddHtml.Text = "HTML report…";
        ddHtml.Click += MnuReportHtml_Click;
        // 
        // ddMarkdown
        // 
        ddMarkdown.Name = "ddMarkdown";
        ddMarkdown.Size = new Size(260, 22);
        ddMarkdown.Text = "Markdown report…";
        ddMarkdown.Click += MnuReportMarkdown_Click;
        // 
        // ddCsv
        // 
        ddCsv.Name = "ddCsv";
        ddCsv.Size = new Size(260, 22);
        ddCsv.Text = "CSV event data…";
        ddCsv.Click += MnuReportCsv_Click;
        // 
        // ddJson
        // 
        ddJson.Name = "ddJson";
        ddJson.Size = new Size(260, 22);
        ddJson.Text = "JSON summary…";
        ddJson.Click += MnuReportJson_Click;
        // 
        // ddSvg
        // 
        ddSvg.Name = "ddSvg";
        ddSvg.Size = new Size(260, 22);
        ddSvg.Text = "SVG diagrams";
        ddSvg.Click += MnuReportSvg_Click;
        // 
        // ddbCapture
        // 
        ddbCapture.DisplayStyle = ToolStripItemDisplayStyle.Text;
        ddbCapture.DropDownItems.AddRange(new ToolStripItem[] { ddPng, ddFull, ddPdf });
        ddbCapture.Name = "ddbCapture";
        ddbCapture.Padding = new Padding(6, 0, 6, 0);
        ddbCapture.Size = new Size(74, 20);
        ddbCapture.Text = "Capture";
        ddbCapture.ToolTipText = "Capture the dashboard";
        // 
        // ddPng
        // 
        ddPng.Name = "ddPng";
        ddPng.Size = new Size(202, 22);
        ddPng.Text = "Visible dashboard (PNG)";
        ddPng.Click += MnuCapturePng_Click;
        // 
        // ddFull
        // 
        ddFull.Name = "ddFull";
        ddFull.Size = new Size(202, 22);
        ddFull.Text = "Full page (PNG)";
        ddFull.Click += MnuCaptureFull_Click;
        // 
        // ddPdf
        // 
        ddPdf.Name = "ddPdf";
        ddPdf.Size = new Size(202, 22);
        ddPdf.Text = "PDF document";
        ddPdf.Click += MnuCapturePdf_Click;
        // 
        // btnFolder
        // 
        btnFolder.DisplayStyle = ToolStripItemDisplayStyle.Text;
        btnFolder.Name = "btnFolder";
        btnFolder.Padding = new Padding(6, 0, 6, 0);
        btnFolder.Size = new Size(86, 20);
        btnFolder.Text = "Open folder";
        btnFolder.ToolTipText = "Open the output folder (Ctrl+O)";
        btnFolder.Click += BtnFolder_Click;
        // 
        // sepTool4
        // 
        sepTool4.Name = "sepTool4";
        sepTool4.Size = new Size(6, 23);
        // 
        // btnScope
        // 
        btnScope.CheckOnClick = true;
        btnScope.DisplayStyle = ToolStripItemDisplayStyle.Text;
        btnScope.Name = "btnScope";
        btnScope.Padding = new Padding(6, 0, 6, 0);
        btnScope.Size = new Size(114, 20);
        btnScope.Text = "⚙ Scope && alerts";
        btnScope.ToolTipText = "Show or hide the scope and alerts panel (Ctrl+B)";
        btnScope.Click += BtnScope_Click;
        // 
        // statusStrip
        // 
        statusStrip.BackColor = Color.FromArgb(12, 16, 22);
        statusStrip.ForeColor = Color.FromArgb(238, 242, 247);
        statusStrip.Items.AddRange(new ToolStripItem[] { lblState, lblMessage, lblRate, lblCount, lblRecording, lblMemory });
        statusStrip.Location = new Point(0, 878);
        statusStrip.Name = "statusStrip";
        statusStrip.ShowItemToolTips = true;
        statusStrip.Size = new Size(1440, 22);
        statusStrip.TabIndex = 5;
        // 
        // lblState
        // 
        lblState.ForeColor = Color.FromArgb(154, 167, 184);
        lblState.Name = "lblState";
        lblState.Size = new Size(61, 17);
        lblState.Text = "● Stopped";
        // 
        // lblMessage
        // 
        lblMessage.Name = "lblMessage";
        lblMessage.Size = new Size(1233, 17);
        lblMessage.Spring = true;
        lblMessage.Text = "Ready";
        lblMessage.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // lblRate
        // 
        lblRate.Name = "lblRate";
        lblRate.Size = new Size(35, 17);
        lblRate.Text = "0.0 /s";
        // 
        // lblCount
        // 
        lblCount.Margin = new Padding(12, 3, 0, 2);
        lblCount.Name = "lblCount";
        lblCount.Size = new Size(60, 17);
        lblCount.Text = "0 changes";
        // 
        // lblRecording
        // 
        lblRecording.ForeColor = Color.FromArgb(255, 107, 109);
        lblRecording.Margin = new Padding(12, 3, 0, 2);
        lblRecording.Name = "lblRecording";
        lblRecording.Size = new Size(0, 17);
        // 
        // lblMemory
        // 
        lblMemory.ForeColor = Color.FromArgb(154, 167, 184);
        lblMemory.Margin = new Padding(12, 3, 0, 2);
        lblMemory.Name = "lblMemory";
        lblMemory.Size = new Size(0, 17);
        // 
        // pnlScope
        // 
        pnlScope.BackColor = Color.FromArgb(20, 26, 34);
        pnlScope.Controls.Add(flpScope);
        pnlScope.Controls.Add(pnlApply);
        pnlScope.Dock = DockStyle.Left;
        pnlScope.ForeColor = Color.FromArgb(238, 242, 247);
        pnlScope.Location = new Point(0, 53);
        pnlScope.Name = "pnlScope";
        pnlScope.Size = new Size(286, 825);
        pnlScope.TabIndex = 2;
        pnlScope.Visible = false;
        // 
        // flpScope
        // 
        flpScope.AutoScroll = true;
        flpScope.Controls.Add(lblScopeHeader);
        flpScope.Controls.Add(lblProjects);
        flpScope.Controls.Add(clbProjects);
        flpScope.Controls.Add(lblLanguages);
        flpScope.Controls.Add(txtLanguages);
        flpScope.Controls.Add(lblTypes);
        flpScope.Controls.Add(chkEdits);
        flpScope.Controls.Add(chkNew);
        flpScope.Controls.Add(chkLog);
        flpScope.Controls.Add(chkCategorize);
        flpScope.Controls.Add(lblActors);
        flpScope.Controls.Add(chkHumans);
        flpScope.Controls.Add(chkUnregistered);
        flpScope.Controls.Add(chkBots);
        flpScope.Controls.Add(chkExcludeMinor);
        flpScope.Controls.Add(lblNamespace);
        flpScope.Controls.Add(cmbNamespace);
        flpScope.Controls.Add(lblMinDelta);
        flpScope.Controls.Add(numMinDelta);
        flpScope.Controls.Add(lblKeyword);
        flpScope.Controls.Add(txtKeyword);
        flpScope.Controls.Add(chkRegex);
        flpScope.Controls.Add(lblWatchHeader);
        flpScope.Controls.Add(lblWatchPages);
        flpScope.Controls.Add(txtWatchPages);
        flpScope.Controls.Add(lblWatchUsers);
        flpScope.Controls.Add(txtWatchUsers);
        flpScope.Controls.Add(lblAlertHeader);
        flpScope.Controls.Add(lblRemoval);
        flpScope.Controls.Add(numRemoval);
        flpScope.Controls.Add(lblAddition);
        flpScope.Controls.Add(numAddition);
        flpScope.Controls.Add(lblEditWar);
        flpScope.Controls.Add(numEditWar);
        flpScope.Controls.Add(lblTrending);
        flpScope.Controls.Add(numTrending);
        flpScope.Controls.Add(lblRapid);
        flpScope.Controls.Add(numRapid);
        flpScope.Controls.Add(lblAppHeader);
        flpScope.Controls.Add(chkNotifications);
        flpScope.Controls.Add(chkTray);
        flpScope.Controls.Add(lblAutoReport);
        flpScope.Controls.Add(numAutoReport);
        flpScope.Dock = DockStyle.Fill;
        flpScope.FlowDirection = FlowDirection.TopDown;
        flpScope.Location = new Point(0, 0);
        flpScope.Name = "flpScope";
        flpScope.Padding = new Padding(8, 0, 0, 8);
        flpScope.Size = new Size(286, 777);
        flpScope.TabIndex = 0;
        flpScope.WrapContents = false;
        // 
        // lblScopeHeader
        // 
        lblScopeHeader.AutoSize = true;
        lblScopeHeader.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        lblScopeHeader.ForeColor = Color.FromArgb(51, 140, 237);
        lblScopeHeader.Location = new Point(11, 12);
        lblScopeHeader.Margin = new Padding(3, 12, 3, 4);
        lblScopeHeader.Name = "lblScopeHeader";
        lblScopeHeader.Size = new Size(44, 17);
        lblScopeHeader.TabIndex = 1;
        lblScopeHeader.Text = "Scope";
        // 
        // lblProjects
        // 
        lblProjects.AutoSize = true;
        lblProjects.ForeColor = Color.FromArgb(154, 167, 184);
        lblProjects.Location = new Point(11, 39);
        lblProjects.Margin = new Padding(3, 6, 3, 1);
        lblProjects.Name = "lblProjects";
        lblProjects.Size = new Size(49, 15);
        lblProjects.TabIndex = 2;
        lblProjects.Text = "Projects";
        // 
        // clbProjects
        // 
        clbProjects.BackColor = Color.FromArgb(26, 34, 45);
        clbProjects.BorderStyle = BorderStyle.FixedSingle;
        clbProjects.CheckOnClick = true;
        clbProjects.ForeColor = Color.FromArgb(238, 242, 247);
        clbProjects.IntegralHeight = false;
        clbProjects.Items.AddRange(new object[] { "Wikipedia", "Wikimedia Commons", "Wikidata", "Wiktionary", "Wikisource", "Wikiquote", "Wikivoyage", "Wikibooks", "Wikinews", "Wikiversity", "Other (Meta, MediaWiki…)" });
        clbProjects.Location = new Point(11, 58);
        clbProjects.Name = "clbProjects";
        clbProjects.Size = new Size(240, 132);
        clbProjects.TabIndex = 3;
        // 
        // lblLanguages
        // 
        lblLanguages.AutoSize = true;
        lblLanguages.ForeColor = Color.FromArgb(154, 167, 184);
        lblLanguages.Location = new Point(11, 199);
        lblLanguages.Margin = new Padding(3, 6, 3, 1);
        lblLanguages.Name = "lblLanguages";
        lblLanguages.Size = new Size(207, 15);
        lblLanguages.TabIndex = 4;
        lblLanguages.Text = "Languages (codes, comma separated)";
        // 
        // txtLanguages
        // 
        txtLanguages.BackColor = Color.FromArgb(26, 34, 45);
        txtLanguages.BorderStyle = BorderStyle.FixedSingle;
        txtLanguages.ForeColor = Color.FromArgb(238, 242, 247);
        txtLanguages.Location = new Point(11, 218);
        txtLanguages.MaxLength = 200;
        txtLanguages.Name = "txtLanguages";
        txtLanguages.PlaceholderText = "e.g. en, fr, de — empty = all";
        txtLanguages.Size = new Size(240, 23);
        txtLanguages.TabIndex = 5;
        // 
        // lblTypes
        // 
        lblTypes.AutoSize = true;
        lblTypes.ForeColor = Color.FromArgb(154, 167, 184);
        lblTypes.Location = new Point(11, 250);
        lblTypes.Margin = new Padding(3, 6, 3, 1);
        lblTypes.Name = "lblTypes";
        lblTypes.Size = new Size(79, 15);
        lblTypes.TabIndex = 6;
        lblTypes.Text = "Change types";
        // 
        // chkEdits
        // 
        chkEdits.AutoSize = true;
        chkEdits.Checked = true;
        chkEdits.CheckState = CheckState.Checked;
        chkEdits.Location = new Point(11, 267);
        chkEdits.Margin = new Padding(3, 1, 3, 1);
        chkEdits.Name = "chkEdits";
        chkEdits.Size = new Size(51, 19);
        chkEdits.TabIndex = 7;
        chkEdits.Text = "Edits";
        // 
        // chkNew
        // 
        chkNew.AutoSize = true;
        chkNew.Checked = true;
        chkNew.CheckState = CheckState.Checked;
        chkNew.Location = new Point(11, 288);
        chkNew.Margin = new Padding(3, 1, 3, 1);
        chkNew.Name = "chkNew";
        chkNew.Size = new Size(84, 19);
        chkNew.TabIndex = 8;
        chkNew.Text = "New pages";
        // 
        // chkLog
        // 
        chkLog.AutoSize = true;
        chkLog.Checked = true;
        chkLog.CheckState = CheckState.Checked;
        chkLog.Location = new Point(11, 309);
        chkLog.Margin = new Padding(3, 1, 3, 1);
        chkLog.Name = "chkLog";
        chkLog.Size = new Size(87, 19);
        chkLog.TabIndex = 9;
        chkLog.Text = "Log actions";
        // 
        // chkCategorize
        // 
        chkCategorize.AutoSize = true;
        chkCategorize.Location = new Point(11, 330);
        chkCategorize.Margin = new Padding(3, 1, 3, 1);
        chkCategorize.Name = "chkCategorize";
        chkCategorize.Size = new Size(142, 19);
        chkCategorize.TabIndex = 10;
        chkCategorize.Text = "Categorization (noisy)";
        // 
        // lblActors
        // 
        lblActors.AutoSize = true;
        lblActors.ForeColor = Color.FromArgb(154, 167, 184);
        lblActors.Location = new Point(11, 356);
        lblActors.Margin = new Padding(3, 6, 3, 1);
        lblActors.Name = "lblActors";
        lblActors.Size = new Size(32, 15);
        lblActors.TabIndex = 11;
        lblActors.Text = "Who";
        // 
        // chkHumans
        // 
        chkHumans.AutoSize = true;
        chkHumans.Checked = true;
        chkHumans.CheckState = CheckState.Checked;
        chkHumans.Location = new Point(11, 373);
        chkHumans.Margin = new Padding(3, 1, 3, 1);
        chkHumans.Name = "chkHumans";
        chkHumans.Size = new Size(111, 19);
        chkHumans.TabIndex = 12;
        chkHumans.Text = "Registered users";
        // 
        // chkUnregistered
        // 
        chkUnregistered.AutoSize = true;
        chkUnregistered.Checked = true;
        chkUnregistered.CheckState = CheckState.Checked;
        chkUnregistered.Location = new Point(11, 394);
        chkUnregistered.Margin = new Padding(3, 1, 3, 1);
        chkUnregistered.Name = "chkUnregistered";
        chkUnregistered.Size = new Size(156, 19);
        chkUnregistered.TabIndex = 13;
        chkUnregistered.Text = "Temporary / anonymous";
        // 
        // chkBots
        // 
        chkBots.AutoSize = true;
        chkBots.Checked = true;
        chkBots.CheckState = CheckState.Checked;
        chkBots.Location = new Point(11, 415);
        chkBots.Margin = new Padding(3, 1, 3, 1);
        chkBots.Name = "chkBots";
        chkBots.Size = new Size(49, 19);
        chkBots.TabIndex = 14;
        chkBots.Text = "Bots";
        // 
        // chkExcludeMinor
        // 
        chkExcludeMinor.AutoSize = true;
        chkExcludeMinor.Location = new Point(11, 436);
        chkExcludeMinor.Margin = new Padding(3, 1, 3, 1);
        chkExcludeMinor.Name = "chkExcludeMinor";
        chkExcludeMinor.Size = new Size(130, 19);
        chkExcludeMinor.TabIndex = 15;
        chkExcludeMinor.Text = "Exclude minor edits";
        // 
        // lblNamespace
        // 
        lblNamespace.AutoSize = true;
        lblNamespace.ForeColor = Color.FromArgb(154, 167, 184);
        lblNamespace.Location = new Point(11, 462);
        lblNamespace.Margin = new Padding(3, 6, 3, 1);
        lblNamespace.Name = "lblNamespace";
        lblNamespace.Size = new Size(69, 15);
        lblNamespace.TabIndex = 16;
        lblNamespace.Text = "Namespace";
        // 
        // cmbNamespace
        // 
        cmbNamespace.BackColor = Color.FromArgb(26, 34, 45);
        cmbNamespace.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbNamespace.FlatStyle = FlatStyle.Flat;
        cmbNamespace.ForeColor = Color.FromArgb(238, 242, 247);
        cmbNamespace.Items.AddRange(new object[] { "All namespaces", "Articles only", "Talk pages", "User pages", "Project pages", "Files", "Templates", "Categories" });
        cmbNamespace.Location = new Point(11, 481);
        cmbNamespace.Name = "cmbNamespace";
        cmbNamespace.Size = new Size(240, 23);
        cmbNamespace.TabIndex = 17;
        // 
        // lblMinDelta
        // 
        lblMinDelta.AutoSize = true;
        lblMinDelta.ForeColor = Color.FromArgb(154, 167, 184);
        lblMinDelta.Location = new Point(11, 513);
        lblMinDelta.Margin = new Padding(3, 6, 3, 1);
        lblMinDelta.Name = "lblMinDelta";
        lblMinDelta.Size = new Size(163, 15);
        lblMinDelta.TabIndex = 18;
        lblMinDelta.Text = "Minimum size change (bytes)";
        // 
        // numMinDelta
        // 
        numMinDelta.BackColor = Color.FromArgb(26, 34, 45);
        numMinDelta.BorderStyle = BorderStyle.FixedSingle;
        numMinDelta.ForeColor = Color.FromArgb(238, 242, 247);
        numMinDelta.Increment = new decimal(new int[] { 100, 0, 0, 0 });
        numMinDelta.Location = new Point(11, 532);
        numMinDelta.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        numMinDelta.Name = "numMinDelta";
        numMinDelta.Size = new Size(120, 23);
        numMinDelta.TabIndex = 19;
        numMinDelta.ThousandsSeparator = true;
        // 
        // lblKeyword
        // 
        lblKeyword.AutoSize = true;
        lblKeyword.ForeColor = Color.FromArgb(154, 167, 184);
        lblKeyword.Location = new Point(11, 564);
        lblKeyword.Margin = new Padding(3, 6, 3, 1);
        lblKeyword.Name = "lblKeyword";
        lblKeyword.Size = new Size(179, 15);
        lblKeyword.TabIndex = 20;
        lblKeyword.Text = "Keyword (title, user or summary)";
        // 
        // txtKeyword
        // 
        txtKeyword.BackColor = Color.FromArgb(26, 34, 45);
        txtKeyword.BorderStyle = BorderStyle.FixedSingle;
        txtKeyword.ForeColor = Color.FromArgb(238, 242, 247);
        txtKeyword.Location = new Point(11, 583);
        txtKeyword.MaxLength = 200;
        txtKeyword.Name = "txtKeyword";
        txtKeyword.Size = new Size(240, 23);
        txtKeyword.TabIndex = 21;
        // 
        // chkRegex
        // 
        chkRegex.AutoSize = true;
        chkRegex.Location = new Point(11, 610);
        chkRegex.Margin = new Padding(3, 1, 3, 1);
        chkRegex.Name = "chkRegex";
        chkRegex.Size = new Size(125, 19);
        chkRegex.TabIndex = 22;
        chkRegex.Text = "Regular expression";
        // 
        // lblWatchHeader
        // 
        lblWatchHeader.AutoSize = true;
        lblWatchHeader.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        lblWatchHeader.ForeColor = Color.FromArgb(51, 140, 237);
        lblWatchHeader.Location = new Point(11, 642);
        lblWatchHeader.Margin = new Padding(3, 12, 3, 4);
        lblWatchHeader.Name = "lblWatchHeader";
        lblWatchHeader.Size = new Size(65, 17);
        lblWatchHeader.TabIndex = 23;
        lblWatchHeader.Text = "Watchlist";
        // 
        // lblWatchPages
        // 
        lblWatchPages.AutoSize = true;
        lblWatchPages.ForeColor = Color.FromArgb(154, 167, 184);
        lblWatchPages.Location = new Point(11, 669);
        lblWatchPages.Margin = new Padding(3, 6, 3, 1);
        lblWatchPages.Name = "lblWatchPages";
        lblWatchPages.Size = new Size(134, 15);
        lblWatchPages.TabIndex = 24;
        lblWatchPages.Text = "Page titles (one per line)";
        // 
        // txtWatchPages
        // 
        txtWatchPages.AcceptsReturn = true;
        txtWatchPages.BackColor = Color.FromArgb(26, 34, 45);
        txtWatchPages.BorderStyle = BorderStyle.FixedSingle;
        txtWatchPages.ForeColor = Color.FromArgb(238, 242, 247);
        txtWatchPages.Location = new Point(11, 688);
        txtWatchPages.MaxLength = 20000;
        txtWatchPages.Multiline = true;
        txtWatchPages.Name = "txtWatchPages";
        txtWatchPages.PlaceholderText = "Paris\r\nenwiki|Python (programming language)";
        txtWatchPages.ScrollBars = ScrollBars.Vertical;
        txtWatchPages.Size = new Size(240, 72);
        txtWatchPages.TabIndex = 25;
        // 
        // lblWatchUsers
        // 
        lblWatchUsers.AutoSize = true;
        lblWatchUsers.ForeColor = Color.FromArgb(154, 167, 184);
        lblWatchUsers.Location = new Point(11, 769);
        lblWatchUsers.Margin = new Padding(3, 6, 3, 1);
        lblWatchUsers.Name = "lblWatchUsers";
        lblWatchUsers.Size = new Size(138, 15);
        lblWatchUsers.TabIndex = 26;
        lblWatchUsers.Text = "Usernames (one per line)";
        // 
        // txtWatchUsers
        // 
        txtWatchUsers.AcceptsReturn = true;
        txtWatchUsers.BackColor = Color.FromArgb(26, 34, 45);
        txtWatchUsers.BorderStyle = BorderStyle.FixedSingle;
        txtWatchUsers.ForeColor = Color.FromArgb(238, 242, 247);
        txtWatchUsers.Location = new Point(11, 788);
        txtWatchUsers.MaxLength = 20000;
        txtWatchUsers.Multiline = true;
        txtWatchUsers.Name = "txtWatchUsers";
        txtWatchUsers.ScrollBars = ScrollBars.Vertical;
        txtWatchUsers.Size = new Size(240, 72);
        txtWatchUsers.TabIndex = 27;
        // 
        // lblAlertHeader
        // 
        lblAlertHeader.AutoSize = true;
        lblAlertHeader.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        lblAlertHeader.ForeColor = Color.FromArgb(51, 140, 237);
        lblAlertHeader.Location = new Point(11, 875);
        lblAlertHeader.Margin = new Padding(3, 12, 3, 4);
        lblAlertHeader.Name = "lblAlertHeader";
        lblAlertHeader.Size = new Size(107, 17);
        lblAlertHeader.TabIndex = 28;
        lblAlertHeader.Text = "Alert thresholds";
        // 
        // lblRemoval
        // 
        lblRemoval.AutoSize = true;
        lblRemoval.ForeColor = Color.FromArgb(154, 167, 184);
        lblRemoval.Location = new Point(11, 902);
        lblRemoval.Margin = new Padding(3, 6, 3, 1);
        lblRemoval.Name = "lblRemoval";
        lblRemoval.Size = new Size(121, 15);
        lblRemoval.TabIndex = 29;
        lblRemoval.Text = "Large removal (bytes)";
        // 
        // numRemoval
        // 
        numRemoval.BackColor = Color.FromArgb(26, 34, 45);
        numRemoval.BorderStyle = BorderStyle.FixedSingle;
        numRemoval.ForeColor = Color.FromArgb(238, 242, 247);
        numRemoval.Increment = new decimal(new int[] { 500, 0, 0, 0 });
        numRemoval.Location = new Point(11, 921);
        numRemoval.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        numRemoval.Minimum = new decimal(new int[] { 100, 0, 0, 0 });
        numRemoval.Name = "numRemoval";
        numRemoval.Size = new Size(120, 23);
        numRemoval.TabIndex = 30;
        numRemoval.ThousandsSeparator = true;
        numRemoval.Value = new decimal(new int[] { 3000, 0, 0, 0 });
        // 
        // lblAddition
        // 
        lblAddition.AutoSize = true;
        lblAddition.ForeColor = Color.FromArgb(154, 167, 184);
        lblAddition.Location = new Point(11, 953);
        lblAddition.Margin = new Padding(3, 6, 3, 1);
        lblAddition.Name = "lblAddition";
        lblAddition.Size = new Size(122, 15);
        lblAddition.TabIndex = 31;
        lblAddition.Text = "Large addition (bytes)";
        // 
        // numAddition
        // 
        numAddition.BackColor = Color.FromArgb(26, 34, 45);
        numAddition.BorderStyle = BorderStyle.FixedSingle;
        numAddition.ForeColor = Color.FromArgb(238, 242, 247);
        numAddition.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
        numAddition.Location = new Point(11, 972);
        numAddition.Maximum = new decimal(new int[] { 2000000, 0, 0, 0 });
        numAddition.Minimum = new decimal(new int[] { 100, 0, 0, 0 });
        numAddition.Name = "numAddition";
        numAddition.Size = new Size(120, 23);
        numAddition.TabIndex = 32;
        numAddition.ThousandsSeparator = true;
        numAddition.Value = new decimal(new int[] { 20000, 0, 0, 0 });
        // 
        // lblEditWar
        // 
        lblEditWar.AutoSize = true;
        lblEditWar.ForeColor = Color.FromArgb(154, 167, 184);
        lblEditWar.Location = new Point(11, 1004);
        lblEditWar.Margin = new Padding(3, 6, 3, 1);
        lblEditWar.Name = "lblEditWar";
        lblEditWar.Size = new Size(164, 15);
        lblEditWar.TabIndex = 33;
        lblEditWar.Text = "Edit war: reverts in 10 minutes";
        // 
        // numEditWar
        // 
        numEditWar.BackColor = Color.FromArgb(26, 34, 45);
        numEditWar.BorderStyle = BorderStyle.FixedSingle;
        numEditWar.ForeColor = Color.FromArgb(238, 242, 247);
        numEditWar.Location = new Point(11, 1023);
        numEditWar.Maximum = new decimal(new int[] { 50, 0, 0, 0 });
        numEditWar.Minimum = new decimal(new int[] { 2, 0, 0, 0 });
        numEditWar.Name = "numEditWar";
        numEditWar.Size = new Size(120, 23);
        numEditWar.TabIndex = 34;
        numEditWar.ThousandsSeparator = true;
        numEditWar.Value = new decimal(new int[] { 3, 0, 0, 0 });
        // 
        // lblTrending
        // 
        lblTrending.AutoSize = true;
        lblTrending.ForeColor = Color.FromArgb(154, 167, 184);
        lblTrending.Location = new Point(11, 1055);
        lblTrending.Margin = new Padding(3, 6, 3, 1);
        lblTrending.Name = "lblTrending";
        lblTrending.Size = new Size(169, 15);
        lblTrending.TabIndex = 35;
        lblTrending.Text = "Trending: editors in 10 minutes";
        // 
        // numTrending
        // 
        numTrending.BackColor = Color.FromArgb(26, 34, 45);
        numTrending.BorderStyle = BorderStyle.FixedSingle;
        numTrending.ForeColor = Color.FromArgb(238, 242, 247);
        numTrending.Location = new Point(11, 1074);
        numTrending.Minimum = new decimal(new int[] { 2, 0, 0, 0 });
        numTrending.Name = "numTrending";
        numTrending.Size = new Size(120, 23);
        numTrending.TabIndex = 36;
        numTrending.ThousandsSeparator = true;
        numTrending.Value = new decimal(new int[] { 5, 0, 0, 0 });
        // 
        // lblRapid
        // 
        lblRapid.AutoSize = true;
        lblRapid.ForeColor = Color.FromArgb(154, 167, 184);
        lblRapid.Location = new Point(11, 1106);
        lblRapid.Margin = new Padding(3, 6, 3, 1);
        lblRapid.Name = "lblRapid";
        lblRapid.Size = new Size(188, 15);
        lblRapid.TabIndex = 37;
        lblRapid.Text = "Rapid editing: changes per minute";
        // 
        // numRapid
        // 
        numRapid.BackColor = Color.FromArgb(26, 34, 45);
        numRapid.BorderStyle = BorderStyle.FixedSingle;
        numRapid.ForeColor = Color.FromArgb(238, 242, 247);
        numRapid.Increment = new decimal(new int[] { 5, 0, 0, 0 });
        numRapid.Location = new Point(11, 1125);
        numRapid.Maximum = new decimal(new int[] { 600, 0, 0, 0 });
        numRapid.Minimum = new decimal(new int[] { 5, 0, 0, 0 });
        numRapid.Name = "numRapid";
        numRapid.Size = new Size(120, 23);
        numRapid.TabIndex = 38;
        numRapid.ThousandsSeparator = true;
        numRapid.Value = new decimal(new int[] { 20, 0, 0, 0 });
        // 
        // lblAppHeader
        // 
        lblAppHeader.AutoSize = true;
        lblAppHeader.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        lblAppHeader.ForeColor = Color.FromArgb(51, 140, 237);
        lblAppHeader.Location = new Point(11, 1163);
        lblAppHeader.Margin = new Padding(3, 12, 3, 4);
        lblAppHeader.Name = "lblAppHeader";
        lblAppHeader.Size = new Size(79, 17);
        lblAppHeader.TabIndex = 39;
        lblAppHeader.Text = "Application";
        // 
        // chkNotifications
        // 
        chkNotifications.AutoSize = true;
        chkNotifications.Checked = true;
        chkNotifications.CheckState = CheckState.Checked;
        chkNotifications.Location = new Point(11, 1185);
        chkNotifications.Margin = new Padding(3, 1, 3, 1);
        chkNotifications.Name = "chkNotifications";
        chkNotifications.Size = new Size(138, 19);
        chkNotifications.TabIndex = 40;
        chkNotifications.Text = "Desktop notifications";
        // 
        // chkTray
        // 
        chkTray.AutoSize = true;
        chkTray.Location = new Point(11, 1206);
        chkTray.Margin = new Padding(3, 1, 3, 1);
        chkTray.Name = "chkTray";
        chkTray.Size = new Size(178, 19);
        chkTray.TabIndex = 41;
        chkTray.Text = "Minimize to notification area";
        // 
        // lblAutoReport
        // 
        lblAutoReport.AutoSize = true;
        lblAutoReport.ForeColor = Color.FromArgb(154, 167, 184);
        lblAutoReport.Location = new Point(11, 1232);
        lblAutoReport.Margin = new Padding(3, 6, 3, 1);
        lblAutoReport.Name = "lblAutoReport";
        lblAutoReport.Size = new Size(203, 15);
        lblAutoReport.TabIndex = 42;
        lblAutoReport.Text = "Auto report every N minutes (0 = off)";
        // 
        // numAutoReport
        // 
        numAutoReport.BackColor = Color.FromArgb(26, 34, 45);
        numAutoReport.BorderStyle = BorderStyle.FixedSingle;
        numAutoReport.ForeColor = Color.FromArgb(238, 242, 247);
        numAutoReport.Increment = new decimal(new int[] { 5, 0, 0, 0 });
        numAutoReport.Location = new Point(11, 1251);
        numAutoReport.Maximum = new decimal(new int[] { 1440, 0, 0, 0 });
        numAutoReport.Name = "numAutoReport";
        numAutoReport.Size = new Size(120, 23);
        numAutoReport.TabIndex = 43;
        numAutoReport.ThousandsSeparator = true;
        // 
        // pnlApply
        // 
        pnlApply.Controls.Add(btnApply);
        pnlApply.Controls.Add(btnDefaults);
        pnlApply.Dock = DockStyle.Bottom;
        pnlApply.Location = new Point(0, 777);
        pnlApply.Name = "pnlApply";
        pnlApply.Size = new Size(286, 48);
        pnlApply.TabIndex = 1;
        // 
        // btnApply
        // 
        btnApply.BackColor = Color.FromArgb(23, 87, 172);
        btnApply.FlatAppearance.BorderColor = Color.FromArgb(56, 70, 90);
        btnApply.FlatStyle = FlatStyle.Flat;
        btnApply.ForeColor = Color.FromArgb(238, 242, 247);
        btnApply.Location = new Point(11, 9);
        btnApply.Name = "btnApply";
        btnApply.Size = new Size(150, 30);
        btnApply.TabIndex = 0;
        btnApply.Text = "Apply";
        btnApply.UseVisualStyleBackColor = false;
        btnApply.Click += BtnApply_Click;
        // 
        // btnDefaults
        // 
        btnDefaults.BackColor = Color.FromArgb(26, 34, 45);
        btnDefaults.FlatAppearance.BorderColor = Color.FromArgb(56, 70, 90);
        btnDefaults.FlatStyle = FlatStyle.Flat;
        btnDefaults.ForeColor = Color.FromArgb(238, 242, 247);
        btnDefaults.Location = new Point(169, 9);
        btnDefaults.Name = "btnDefaults";
        btnDefaults.Size = new Size(90, 30);
        btnDefaults.TabIndex = 1;
        btnDefaults.Text = "Defaults";
        btnDefaults.UseVisualStyleBackColor = false;
        btnDefaults.Click += BtnDefaults_Click;
        // 
        // webView
        // 
        webView.AllowExternalDrop = false;
        webView.CreationProperties = null;
        webView.DefaultBackgroundColor = Color.FromArgb(12, 16, 22);
        webView.Dock = DockStyle.Fill;
        webView.Location = new Point(286, 53);
        webView.Name = "webView";
        webView.Size = new Size(1154, 825);
        webView.TabIndex = 3;
        webView.ZoomFactor = 1D;
        webView.KeyDown += WebView_KeyDown;
        // 
        // trayMenu
        // 
        trayMenu.Items.AddRange(new ToolStripItem[] { mnuTrayShow, mnuTrayToggle, sepTray1, mnuTrayExit });
        trayMenu.Name = "trayMenu";
        trayMenu.Size = new Size(173, 76);
        // 
        // mnuTrayShow
        // 
        mnuTrayShow.Name = "mnuTrayShow";
        mnuTrayShow.Size = new Size(172, 22);
        mnuTrayShow.Text = "Show WikiMonitor";
        mnuTrayShow.Click += MnuTrayShow_Click;
        // 
        // mnuTrayToggle
        // 
        mnuTrayToggle.Name = "mnuTrayToggle";
        mnuTrayToggle.Size = new Size(172, 22);
        mnuTrayToggle.Text = "Start / stop stream";
        mnuTrayToggle.Click += MnuTrayToggle_Click;
        // 
        // sepTray1
        // 
        sepTray1.Name = "sepTray1";
        sepTray1.Size = new Size(169, 6);
        // 
        // mnuTrayExit
        // 
        mnuTrayExit.Name = "mnuTrayExit";
        mnuTrayExit.Size = new Size(172, 22);
        mnuTrayExit.Text = "Exit";
        mnuTrayExit.Click += MnuFileExit_Click;
        // 
        // notifyIcon
        // 
        notifyIcon.ContextMenuStrip = trayMenu;
        notifyIcon.Text = "WikiMonitor";
        notifyIcon.DoubleClick += MnuTrayShow_Click;
        // 
        // uiTimer
        // 
        uiTimer.Interval = 500;
        uiTimer.Tick += UiTimer_Tick;
        // 
        // slowTimer
        // 
        slowTimer.Interval = 2000;
        slowTimer.Tick += SlowTimer_Tick;
        // 
        // saveDialog
        // 
        saveDialog.RestoreDirectory = true;
        // 
        // MainForm
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.FromArgb(12, 16, 22);
        ClientSize = new Size(1440, 900);
        Controls.Add(webView);
        Controls.Add(pnlScope);
        Controls.Add(toolStrip);
        Controls.Add(statusStrip);
        Controls.Add(menuStrip);
        Font = new Font("Segoe UI", 9F);
        ForeColor = Color.FromArgb(238, 242, 247);
        MainMenuStrip = menuStrip;
        MinimumSize = new Size(960, 640);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "WikiMonitor — Real-time Wikipedia changes";
        FormClosing += MainForm_FormClosing;
        Load += MainForm_Load;
        Resize += MainForm_Resize;
        menuStrip.ResumeLayout(false);
        menuStrip.PerformLayout();
        toolStrip.ResumeLayout(false);
        toolStrip.PerformLayout();
        statusStrip.ResumeLayout(false);
        statusStrip.PerformLayout();
        pnlScope.ResumeLayout(false);
        flpScope.ResumeLayout(false);
        flpScope.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)numMinDelta).EndInit();
        ((System.ComponentModel.ISupportInitialize)numRemoval).EndInit();
        ((System.ComponentModel.ISupportInitialize)numAddition).EndInit();
        ((System.ComponentModel.ISupportInitialize)numEditWar).EndInit();
        ((System.ComponentModel.ISupportInitialize)numTrending).EndInit();
        ((System.ComponentModel.ISupportInitialize)numRapid).EndInit();
        ((System.ComponentModel.ISupportInitialize)numAutoReport).EndInit();
        pnlApply.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)webView).EndInit();
        trayMenu.ResumeLayout(false);
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private MenuStrip menuStrip;
    private ToolStripMenuItem mnuFileBundle;
    private ToolStripMenuItem mnuFileOpenFolder;
    private ToolStripSeparator sepFile1;
    private ToolStripMenuItem mnuFileExit;
    private ToolStripMenuItem mnuFile;
    private ToolStripMenuItem mnuStreamStart;
    private ToolStripMenuItem mnuStreamStop;
    private ToolStripMenuItem mnuStreamPause;
    private ToolStripSeparator sepStream1;
    private ToolStripMenuItem mnuStreamRecord;
    private ToolStripMenuItem mnuStreamReset;
    private ToolStripMenuItem mnuStream;
    private ToolStripMenuItem mnuReportBundle;
    private ToolStripMenuItem mnuReportHtml;
    private ToolStripMenuItem mnuReportMarkdown;
    private ToolStripMenuItem mnuReportCsv;
    private ToolStripMenuItem mnuReportJson;
    private ToolStripMenuItem mnuReportSvg;
    private ToolStripMenuItem mnuReports;
    private ToolStripMenuItem mnuCapturePng;
    private ToolStripMenuItem mnuCaptureFull;
    private ToolStripMenuItem mnuCapturePdf;
    private ToolStripMenuItem mnuCapture;
    private ToolStripMenuItem mnuViewScope;
    private ToolStripSeparator sepView1;
    private ToolStripMenuItem mnuViewOverview;
    private ToolStripMenuItem mnuViewLive;
    private ToolStripMenuItem mnuViewVisual;
    private ToolStripMenuItem mnuViewRankings;
    private ToolStripMenuItem mnuViewAlerts;
    private ToolStripMenuItem mnuViewLogs;
    private ToolStripSeparator sepView2;
    private ToolStripMenuItem mnuViewFullScreen;
    private ToolStripMenuItem mnuViewOnTop;
    private ToolStripMenuItem mnuView;
    private ToolStripMenuItem mnuHelpStream;
    private ToolStripMenuItem mnuHelpAbout;
    private ToolStripMenuItem mnuHelp;
    private ToolStrip toolStrip;
    private ToolStripButton btnStart;
    private ToolStripButton btnStop;
    private ToolStripButton btnPause;
    private ToolStripSeparator sepTool1;
    private ToolStripLabel lblBackfill;
    private ToolStripComboBox cmbBackfill;
    private ToolStripSeparator sepTool2;
    private ToolStripButton btnRecord;
    private ToolStripButton btnReset;
    private ToolStripSeparator sepTool3;
    private ToolStripMenuItem ddBundle;
    private ToolStripMenuItem ddHtml;
    private ToolStripMenuItem ddMarkdown;
    private ToolStripMenuItem ddCsv;
    private ToolStripMenuItem ddJson;
    private ToolStripMenuItem ddSvg;
    private ToolStripDropDownButton ddbReport;
    private ToolStripMenuItem ddPng;
    private ToolStripMenuItem ddFull;
    private ToolStripMenuItem ddPdf;
    private ToolStripDropDownButton ddbCapture;
    private ToolStripButton btnFolder;
    private ToolStripSeparator sepTool4;
    private ToolStripButton btnScope;
    private StatusStrip statusStrip;
    private ToolStripStatusLabel lblState;
    private ToolStripStatusLabel lblMessage;
    private ToolStripStatusLabel lblRate;
    private ToolStripStatusLabel lblCount;
    private ToolStripStatusLabel lblRecording;
    private ToolStripStatusLabel lblMemory;
    private Panel pnlScope;
    private FlowLayoutPanel flpScope;
    private Label lblScopeHeader;
    private Label lblProjects;
    private CheckedListBox clbProjects;
    private Label lblLanguages;
    private TextBox txtLanguages;
    private Label lblTypes;
    private CheckBox chkEdits;
    private CheckBox chkNew;
    private CheckBox chkLog;
    private CheckBox chkCategorize;
    private Label lblActors;
    private CheckBox chkHumans;
    private CheckBox chkUnregistered;
    private CheckBox chkBots;
    private CheckBox chkExcludeMinor;
    private Label lblNamespace;
    private ComboBox cmbNamespace;
    private Label lblMinDelta;
    private NumericUpDown numMinDelta;
    private Label lblKeyword;
    private TextBox txtKeyword;
    private CheckBox chkRegex;
    private Label lblWatchHeader;
    private Label lblWatchPages;
    private TextBox txtWatchPages;
    private Label lblWatchUsers;
    private TextBox txtWatchUsers;
    private Label lblAlertHeader;
    private Label lblRemoval;
    private NumericUpDown numRemoval;
    private Label lblAddition;
    private NumericUpDown numAddition;
    private Label lblEditWar;
    private NumericUpDown numEditWar;
    private Label lblTrending;
    private NumericUpDown numTrending;
    private Label lblRapid;
    private NumericUpDown numRapid;
    private Label lblAppHeader;
    private CheckBox chkNotifications;
    private CheckBox chkTray;
    private Label lblAutoReport;
    private NumericUpDown numAutoReport;
    private Panel pnlApply;
    private Button btnApply;
    private Button btnDefaults;
    private Microsoft.Web.WebView2.WinForms.WebView2 webView;
    private ContextMenuStrip trayMenu;
    private ToolStripMenuItem mnuTrayShow;
    private ToolStripMenuItem mnuTrayToggle;
    private ToolStripSeparator sepTray1;
    private ToolStripMenuItem mnuTrayExit;
    private NotifyIcon notifyIcon;
    private System.Windows.Forms.Timer uiTimer;
    private System.Windows.Forms.Timer slowTimer;
    private SaveFileDialog saveDialog;
}
