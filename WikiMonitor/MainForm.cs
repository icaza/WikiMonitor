using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Web.WebView2.Core;
using WikiMonitor.Core;
using WikiMonitor.Reports;
using WikiMonitor.Ui;

namespace WikiMonitor;

public partial class MainForm : Form
{
    private const string ContentSecurityPolicy =
        "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self' data:; connect-src 'none'; " +
        "object-src 'none'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";

    private const string HelpUrl = "https://www.mediawiki.org/wiki/EventStreams";

    private static readonly int[] BackfillChoices = [0, 5, 15, 60];

    private static readonly Dictionary<string, string> Assets = new(StringComparer.Ordinal)
    {
        ["/index.html"] = "text/html; charset=utf-8",
        ["/app.css"] = "text/css; charset=utf-8",
        ["/charts.js"] = "text/javascript; charset=utf-8",
        ["/visuals.js"] = "text/javascript; charset=utf-8",
        ["/app.js"] = "text/javascript; charset=utf-8"
    };

    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly string SettingsPath = Path.Combine(ErrorLog.Directory, "settings.json");

    private readonly string _outputFolder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), AppInfo.Name);

    private readonly MonitorSession _session;
    private readonly StreamClient _stream = new();
    private readonly DiffService _diff = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly List<Alert> _pendingUiAlerts = [];

    private MonitorSettings _settings;
    private CancellationTokenSource? _streamCts;
    private Task _streamTask = Task.CompletedTask;
    private Recorder? _recorder;
    private bool _webReady;
    private bool _autoStarted;
    private bool _paused;
    private bool _exporting;
    private bool _closing;
    private bool _fullScreen;
    private FormWindowState _stateBeforeFullScreen;
    private bool _scopeBeforeFullScreen;
    private string _view = "overview";
    private int _range = 5;
    private int _uiTicks;
    private long _lastNotification;
    private Keys _lastShortcut;
    private long _lastShortcutAt;
    private DateTime _lastAutoReport = DateTime.UtcNow;

    public MainForm()
    {
        InitializeComponent();
        ToolStripManager.Renderer = new DarkToolStripRenderer();

        _settings = MonitorSettings.Load(SettingsPath);
        _session = new MonitorSession(_settings);
        _stream.StateChanged += Stream_StateChanged;

        if (Environment.ProcessPath is string exe && Icon.ExtractAssociatedIcon(exe) is Icon icon) Icon = icon;
        notifyIcon.Icon = Icon;

        ShowSettings(_settings);
        notifyIcon.Visible = _settings.Notifications || _settings.MinimizeToTray;
    }

    // ================================================================ startup / shutdown

    private async void MainForm_Load(object? sender, EventArgs e)
    {
        try
        {
            await InitializeWebViewAsync();
            uiTimer.Start();
            slowTimer.Start();
        }
        catch (WebView2RuntimeNotFoundException)
        {
            MessageBox.Show(this,
                "The Microsoft Edge WebView2 Runtime is required.\n\nInstall it from:\nhttps://developer.microsoft.com/microsoft-edge/webview2/",
                AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
        }
        catch (Exception ex)
        {
            ErrorLog.Write("WebView2 initialization failed", ex);
            MessageBox.Show(this, "The dashboard could not be initialized:\n" + ex.Message,
                AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
        }
    }

    private async void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_closing) return;
        _closing = true;
        uiTimer.Stop();
        slowTimer.Stop();
        _lifetime.Cancel();
        _settings.Save(SettingsPath);
        notifyIcon.Visible = false;

        if (e.CloseReason == CloseReason.WindowsShutDown)
        {
            _streamCts?.Cancel();
            _session.Recorder = null;
            _recorder?.DisposeAsync().AsTask().Wait(TimeSpan.FromSeconds(3));
            return;
        }

        // Let the stream stop and the recording be flushed and hashed before the window disappears.
        e.Cancel = true;
        Hide();
        try
        {
            await StopStreamAsync();
            _session.Recorder = null;
            if (_recorder != null) await _recorder.DisposeAsync();
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Shutdown", ex);
        }
        finally
        {
            _stream.Dispose();
            _diff.Dispose();
            BeginInvoke(Close);
        }
    }

    private void MainForm_Resize(object? sender, EventArgs e)
    {
        if (_closing) return;
        if (WindowState == FormWindowState.Minimized)
        {
            uiTimer.Interval = 2000;
            if (_settings.MinimizeToTray)
            {
                notifyIcon.Visible = true;
                Hide();
            }
            SuspendDashboard();
        }
        else
        {
            uiTimer.Interval = 500;
            if (!webView.Visible) webView.Visible = true; // also resumes a suspended page
        }
    }

    private async void SuspendDashboard()
    {
        if (webView.CoreWebView2 == null) return;
        try
        {
            webView.Visible = false;
            await webView.CoreWebView2.TrySuspendAsync();
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            ErrorLog.Write("Suspend", ex);
        }
    }

    // ================================================================ WebView2 (hardened)

    private async Task InitializeWebViewAsync()
    {
        var options = new CoreWebView2EnvironmentOptions { Language = "en-US" };
        CoreWebView2Environment environment = await CoreWebView2Environment.CreateAsync(
            null, Path.Combine(ErrorLog.Directory, "WebView2"), options);
        await webView.EnsureCoreWebView2Async(environment);

        CoreWebView2 core = webView.CoreWebView2!;
        CoreWebView2Settings s = core.Settings;
        s.AreDefaultContextMenusEnabled = false;
#if DEBUG
        s.AreDevToolsEnabled = true;
#else
        s.AreDevToolsEnabled = false;
#endif
        s.AreBrowserAcceleratorKeysEnabled = false;
        s.AreDefaultScriptDialogsEnabled = false;
        s.AreHostObjectsAllowed = false;
        s.IsBuiltInErrorPageEnabled = false;
        s.IsGeneralAutofillEnabled = false;
        s.IsPasswordAutosaveEnabled = false;
        s.IsStatusBarEnabled = false;
        s.IsSwipeNavigationEnabled = false;
        s.IsWebMessageEnabled = true;
        s.UserAgent = AppInfo.UserAgent;

        // Every request is intercepted: only embedded files are served, the page has no network access.
        core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
        core.WebResourceRequested += Core_WebResourceRequested;
        core.NavigationStarting += (_, args) => args.Cancel = !IsDashboardUrl(args.Uri);
        core.FrameNavigationStarting += (_, args) => args.Cancel = true;
        core.NewWindowRequested += (_, args) => args.Handled = true;
        core.PermissionRequested += (_, args) => args.State = CoreWebView2PermissionState.Deny;
        core.DownloadStarting += (_, args) => args.Cancel = true;
        core.WebMessageReceived += Core_WebMessageReceived;
        core.ProcessFailed += Core_ProcessFailed;

        core.Navigate(AppInfo.UiOrigin + "/index.html");
    }

    private static bool IsDashboardUrl(string url) =>
        url.StartsWith(AppInfo.UiOrigin + "/", StringComparison.Ordinal);

    private void Core_WebResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        CoreWebView2Environment environment = webView.CoreWebView2!.Environment;

        if (IsDashboardUrl(e.Request.Uri)
            && Uri.TryCreate(e.Request.Uri, UriKind.Absolute, out Uri? uri)
            && Assets.TryGetValue(uri.AbsolutePath, out string? mime)
            && typeof(MainForm).Assembly.GetManifestResourceStream("wwwroot" + uri.AbsolutePath) is Stream content)
        {
            e.Response = environment.CreateWebResourceResponse(content, 200, "OK",
                $"Content-Type: {mime}\r\nContent-Security-Policy: {ContentSecurityPolicy}\r\n" +
                "X-Content-Type-Options: nosniff\r\nReferrer-Policy: no-referrer\r\nCache-Control: no-store");
            return;
        }

        e.Response = environment.CreateWebResourceResponse(null, 403, "Blocked", "Content-Type: text/plain");
    }

    private void Core_ProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        ErrorLog.Write($"WebView2 process failed: {e.ProcessFailedKind}");
        _webReady = false;
        if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited)
        {
            webView.CoreWebView2?.Reload();
        }
        else if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited)
        {
            SetMessage("The dashboard engine stopped. Collection continues; restart WikiMonitor to restore the view.");
        }
        else
        {
            _webReady = true;
        }
    }

    private void Core_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!IsDashboardUrl(e.Source)) return;
        try
        {
            using JsonDocument doc = JsonDocument.Parse(e.WebMessageAsJson);
            JsonElement m = doc.RootElement;
            string cmd = m.GetProperty("cmd").GetString() ?? "";
            long seq = m.TryGetProperty("seq", out JsonElement s) && s.ValueKind == JsonValueKind.Number ? s.GetInt64() : 0;
            string target = m.TryGetProperty("target", out JsonElement t) ? t.GetString() ?? "" : "";

            switch (cmd)
            {
                case "ready":
                    OnDashboardReady();
                    break;
                case "view":
                    _view = m.GetProperty("name").GetString() ?? "overview";
                    _range = m.GetProperty("range").GetInt32();
                    PostSnapshot();
                    break;
                case "details":
                    SendDetails(seq);
                    break;
                case "diff":
                    SendDiff(seq);
                    break;
                case "open":
                    OpenChange(seq, target);
                    break;
                case "watch":
                    Watch(seq, target);
                    break;
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            ErrorLog.Write("Invalid dashboard message", ex);
        }
    }

    private void OnDashboardReady()
    {
        _webReady = true;
        Post(new { type = "paused", value = _paused });
        PostSnapshot();
        if (_autoStarted) return;
        _autoStarted = true;
        StartStream();
    }

    private void Post(object message)
    {
        if (!_webReady || _closing || !webView.Visible || webView.CoreWebView2 == null) return;
        webView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(message, Wire));
    }

    private void PostSnapshot() => Post(_session.Snapshot(_view, _range));

    private void Toast(string text)
    {
        SetMessage(text);
        Post(new { type = "toast", text });
    }

    private void SetMessage(string text)
    {
        lblMessage.Text = text.Replace("&", "&&", StringComparison.Ordinal);
        lblMessage.ToolTipText = text;
    }

    // ================================================================ stream

    private void StartStream()
    {
        if (_streamCts != null || _closing) return;

        int backfill = BackfillChoices[Math.Max(0, cmbBackfill.SelectedIndex)];
        _settings.BackfillMinutes = backfill;
        DateTimeOffset? since = null;
        if (backfill > 0)
        {
            // Replaying over existing figures would count the same changes twice.
            if (_session.Received == 0) since = DateTimeOffset.UtcNow.AddMinutes(-backfill);
            else Toast("History replay needs an empty session: use Reset first. Starting live.");
        }

        var cts = new CancellationTokenSource();
        _streamCts = cts;
        _stream.ResetPosition();
        _lastAutoReport = DateTime.UtcNow;
        _streamTask = Task.Run(async () =>
        {
            try
            {
                await _stream.RunAsync(since, _session.Ingest, cts.Token);
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Stream failed", ex);
                if (IsHandleCreated && !_closing)
                {
                    BeginInvoke(async () =>
                    {
                        await StopStreamAsync();
                        SetMessage("The stream stopped unexpectedly: " + ex.Message);
                    });
                }
            }
        });
        UpdateButtons();
    }

    private async Task StopStreamAsync()
    {
        CancellationTokenSource? cts = _streamCts;
        if (cts == null || cts.IsCancellationRequested) return;
        btnStop.Enabled = mnuStreamStop.Enabled = false;
        cts.Cancel();
        await _streamTask;
        cts.Dispose();
        _streamCts = null;
        if (!_closing) UpdateButtons();
    }

    private void UpdateButtons()
    {
        bool running = _streamCts != null;
        btnStart.Enabled = mnuStreamStart.Enabled = !running;
        btnStop.Enabled = mnuStreamStop.Enabled = running;
        cmbBackfill.Enabled = !running;
    }

    private void Stream_StateChanged(StreamState state, string message)
    {
        _session.LogConnection(state, message);
        if (_closing || !IsHandleCreated) return;
        BeginInvoke(() =>
        {
            (lblState.Text, lblState.ForeColor) = state switch
            {
                StreamState.Live => ("● Live", Color.FromArgb(10, 172, 35)),
                StreamState.Connecting => ("● Connecting", Color.FromArgb(251, 179, 21)),
                StreamState.Reconnecting => ("● Reconnecting", Color.FromArgb(251, 179, 21)),
                _ => ("● Stopped", Color.FromArgb(154, 167, 184))
            };
            SetMessage(message);
        });
    }

    // ================================================================ timers

    private void UiTimer_Tick(object? sender, EventArgs e)
    {
        bool visible = Visible && WindowState != FormWindowState.Minimized;
        FeedBatch batch = _session.DrainFeed();
        List<Alert> alerts = _session.DrainAlerts();
        Notify(alerts);

        _pendingUiAlerts.AddRange(alerts);
        if (_pendingUiAlerts.Count > 500) _pendingUiAlerts.RemoveRange(0, _pendingUiAlerts.Count - 500);

        if (visible && !_paused && _webReady)
        {
            if (_pendingUiAlerts.Count > 0)
            {
                Post(new { type = "alerts", items = _pendingUiAlerts });
                _pendingUiAlerts.Clear();
            }
            if (batch.Items.Count > 0)
            {
                Post(new
                {
                    type = "feed",
                    skipped = batch.Skipped,
                    items = batch.Items.Select(c => MonitorSession.FeedRow(c, _session.IsWatched(c))).ToList()
                });
            }
        }

        if (++_uiTicks % 2 != 0) return;
        if (visible && !_paused) PostSnapshot();

        (double rate, long inScope) = _session.GetStatus();
        lblRate.Text = rate.ToString("0.0", CultureInfo.InvariantCulture) + " /s";
        lblCount.Text = inScope.ToString("N0", CultureInfo.InvariantCulture) + " changes";
        lblRecording.Text = _recorder is Recorder r
            ? $"● REC {r.Written:N0}" + (r.Dropped > 0 ? $" ({r.Dropped:N0} dropped)" : "")
            : "";
    }

    private async void SlowTimer_Tick(object? sender, EventArgs e)
    {
        lblMemory.Text = $"Host {Environment.WorkingSet / (1024 * 1024)} MB";
        lblMemory.ToolTipText = "Memory of the WikiMonitor process (WebView2 processes not included)";

        if (_recorder?.Error is string error)
        {
            await SetRecordingAsync(false);
            SetMessage("Recording stopped: " + error);
        }

        if (_settings.AutoReportMinutes > 0 && _streamCts != null && !_exporting
            && DateTime.UtcNow - _lastAutoReport >= TimeSpan.FromMinutes(_settings.AutoReportMinutes))
        {
            _lastAutoReport = DateTime.UtcNow;
            await SaveBundleAsync();
        }
    }

    private void Notify(List<Alert> alerts)
    {
        if (!_settings.Notifications || alerts.Count == 0) return;
        if (ActiveForm != null && WindowState != FormWindowState.Minimized) return; // the user is looking at it
        if (Environment.TickCount64 - _lastNotification < 15_000) return;

        long recent = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 120; // no pop-ups for replayed history
        Alert? alert = alerts.LastOrDefault(a => a.Severity == Severity.High && a.Time >= recent);
        if (alert == null) return;

        _lastNotification = Environment.TickCount64;
        string body = $"{alert.Title}\n{alert.Message}";
        notifyIcon.Visible = true;
        notifyIcon.ShowBalloonTip(5000, "WikiMonitor — " + alert.Kind,
            body.Length > 200 ? body[..200] + "…" : body, ToolTipIcon.Warning);
    }

    // ================================================================ dashboard actions

    private void SendDetails(long seq)
    {
        ChangeEvent? change = _session.Find(seq);
        Post(new { type = "details", item = change == null ? null : MonitorSession.FeedRow(change, _session.IsWatched(change)) });
    }

    private async void SendDiff(long seq)
    {
        try
        {
            ChangeEvent? change = _session.Find(seq);
            DiffResult result = change == null
                ? new DiffResult([], "This change is no longer in memory.")
                : await _diff.GetAsync(change, _lifetime.Token);
            Post(new { type = "diff", seq, lines = result.Lines, error = result.Error });
        }
        catch (OperationCanceledException)
        {
            // The application is closing.
        }
    }

    private void OpenChange(long seq, string target)
    {
        if (_session.Find(seq) is not ChangeEvent change) return;
        string? url = target switch
        {
            "page" => change.PageUrl,
            "diff" => change.DiffUrl,
            "user" => change.UserUrl,
            _ => null
        };
        if (url != null) OpenExternal(url);
    }

    private void OpenExternal(string url)
    {
        if (!WikimediaHosts.IsAllowedUrl(url)) return;
        TryShell(url);
    }

    private void TryShell(string target)
    {
        try
        {
            using Process? process = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            SetMessage("Could not open: " + ex.Message);
        }
    }

    private void Watch(long seq, string target)
    {
        if (_session.Find(seq) is not ChangeEvent change) return;
        List<string> list = target == "user" ? _settings.WatchUsers : _settings.WatchPages;
        string value = target == "user" ? change.User : change.PageKey;
        if (value.Length == 0 || list.Contains(value, StringComparer.OrdinalIgnoreCase)) return;

        list.Add(value);
        _settings.Normalize();
        _session.Apply(_settings);
        _settings.Save(SettingsPath);
        txtWatchPages.Text = string.Join(Environment.NewLine, _settings.WatchPages);
        txtWatchUsers.Text = string.Join(Environment.NewLine, _settings.WatchUsers);
        Toast($"Added to watchlist: {value}");
    }

    // ================================================================ scope panel

    private void ShowSettings(MonitorSettings s)
    {
        for (int i = 0; i < clbProjects.Items.Count; i++)
            clbProjects.SetItemChecked(i, s.Projects.Contains((ProjectKind)i));
        txtLanguages.Text = s.Languages;
        chkEdits.Checked = s.IncludeEdits;
        chkNew.Checked = s.IncludeNewPages;
        chkLog.Checked = s.IncludeLogActions;
        chkCategorize.Checked = s.IncludeCategorize;
        chkHumans.Checked = s.IncludeHumans;
        chkUnregistered.Checked = s.IncludeUnregistered;
        chkBots.Checked = s.IncludeBots;
        chkExcludeMinor.Checked = s.ExcludeMinor;
        cmbNamespace.SelectedIndex = Math.Clamp((int)s.Namespace, 0, cmbNamespace.Items.Count - 1);
        numMinDelta.Value = s.MinDelta;
        txtKeyword.Text = s.Keyword;
        chkRegex.Checked = s.KeywordIsRegex;
        txtWatchPages.Text = string.Join(Environment.NewLine, s.WatchPages);
        txtWatchUsers.Text = string.Join(Environment.NewLine, s.WatchUsers);
        numRemoval.Value = s.LargeRemovalBytes;
        numAddition.Value = s.LargeAdditionBytes;
        numEditWar.Value = s.EditWarReverts;
        numTrending.Value = s.TrendingEditors;
        numRapid.Value = s.RapidEditsPerMinute;
        chkNotifications.Checked = s.Notifications;
        chkTray.Checked = s.MinimizeToTray;
        numAutoReport.Value = s.AutoReportMinutes;
        cmbBackfill.SelectedIndex = Math.Max(0, Array.IndexOf(BackfillChoices, s.BackfillMinutes));
    }

    private MonitorSettings ReadSettings()
    {
        var projects = new List<ProjectKind>();
        foreach (int index in clbProjects.CheckedIndices) projects.Add((ProjectKind)index);
        static List<string> Lines(TextBox box) => [.. box.Text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)];

        return new MonitorSettings
        {
            Projects = projects,
            Languages = txtLanguages.Text.Trim(),
            IncludeEdits = chkEdits.Checked,
            IncludeNewPages = chkNew.Checked,
            IncludeLogActions = chkLog.Checked,
            IncludeCategorize = chkCategorize.Checked,
            IncludeHumans = chkHumans.Checked,
            IncludeUnregistered = chkUnregistered.Checked,
            IncludeBots = chkBots.Checked,
            ExcludeMinor = chkExcludeMinor.Checked,
            Namespace = (NamespaceScope)Math.Max(0, cmbNamespace.SelectedIndex),
            MinDelta = (int)numMinDelta.Value,
            Keyword = txtKeyword.Text,
            KeywordIsRegex = chkRegex.Checked,
            WatchPages = Lines(txtWatchPages),
            WatchUsers = Lines(txtWatchUsers),
            LargeRemovalBytes = (int)numRemoval.Value,
            LargeAdditionBytes = (int)numAddition.Value,
            EditWarReverts = (int)numEditWar.Value,
            TrendingEditors = (int)numTrending.Value,
            RapidEditsPerMinute = (int)numRapid.Value,
            Notifications = chkNotifications.Checked,
            MinimizeToTray = chkTray.Checked,
            AutoReportMinutes = (int)numAutoReport.Value,
            BackfillMinutes = BackfillChoices[Math.Max(0, cmbBackfill.SelectedIndex)]
        }.Normalize();
    }

    private void BtnApply_Click(object? sender, EventArgs e)
    {
        MonitorSettings settings = ReadSettings();
        if (settings.Projects.Count == 0)
        {
            MessageBox.Show(this, "Select at least one project.", AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _settings = settings;
        string? keywordError = _session.Apply(settings);
        settings.Save(SettingsPath);
        notifyIcon.Visible = settings.Notifications || settings.MinimizeToTray;
        _lastAutoReport = DateTime.UtcNow;

        if (keywordError != null)
        {
            MessageBox.Show(this, "Invalid regular expression (matched as plain text instead):\n" + keywordError,
                AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        Toast("Settings applied. Use Reset to restart the figures with this scope only.");
        PostSnapshot();
    }

    private void BtnDefaults_Click(object? sender, EventArgs e)
    {
        ShowSettings(new MonitorSettings());
        SetMessage("Default values loaded. Click Apply to use them.");
    }

    private void BtnScope_Click(object? sender, EventArgs e) => SetScopePanel(btnScope.Checked);
    private void MnuViewScope_Click(object? sender, EventArgs e) => SetScopePanel(!btnScope.Checked);

    private void SetScopePanel(bool visible)
    {
        pnlScope.Visible = visible;
        btnScope.Checked = mnuViewScope.Checked = visible;
    }

    // ================================================================ commands

    private void BtnStart_Click(object? sender, EventArgs e) => StartStream();
    private async void BtnStop_Click(object? sender, EventArgs e) => await StopStreamAsync();

    private void BtnPause_Click(object? sender, EventArgs e) => SetPaused(btnPause.Checked);
    private void MnuStreamPause_Click(object? sender, EventArgs e) => SetPaused(!_paused);

    private void SetPaused(bool paused)
    {
        _paused = paused;
        btnPause.Checked = mnuStreamPause.Checked = paused;
        Post(new { type = "paused", value = paused });
        if (!paused) PostSnapshot();
    }

    private async void BtnRecord_Click(object? sender, EventArgs e) => await SetRecordingAsync(btnRecord.Checked);
    private async void MnuStreamRecord_Click(object? sender, EventArgs e) => await SetRecordingAsync(_recorder == null);

    private async Task SetRecordingAsync(bool record)
    {
        if (record && _recorder == null)
        {
            try
            {
                _recorder = new Recorder(Path.Combine(_outputFolder, "recordings"));
                _session.Recorder = _recorder;
                Toast("Recording every change in scope to the “recordings” folder.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                SetMessage("Recording could not start: " + ex.Message);
            }
        }
        else if (!record && _recorder is Recorder current)
        {
            _recorder = null;
            _session.Recorder = null;
            await current.DisposeAsync();
            Toast($"Recording stopped: {current.Written:N0} events saved with their SHA-256.");
        }
        btnRecord.Checked = mnuStreamRecord.Checked = _recorder != null;
    }

    private void BtnReset_Click(object? sender, EventArgs e)
    {
        if (_session.Received > 0 && MessageBox.Show(this, "Clear all statistics and alerts of this session?",
                AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;

        _session.Reset();
        _pendingUiAlerts.Clear();
        Post(new { type = "reset" });
        PostSnapshot();
        SetMessage("New session started.");
    }

    // ================================================================ reports

    private string ReportsFolder => Path.Combine(_outputFolder, "reports");

    private static string Stamp() => DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + "Z";

    private async Task RunExportAsync(Func<Task<string>> export)
    {
        if (_exporting)
        {
            SetMessage("An export is already running.");
            return;
        }

        _exporting = true;
        UseWaitCursor = true;
        try
        {
            string path = await export();
            Toast("Saved: " + path);
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Export failed", ex);
            SetMessage("Export failed: " + ex.Message);
            if (Visible && WindowState != FormWindowState.Minimized)
                MessageBox.Show(this, "Export failed:\n" + ex.Message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _exporting = false;
            UseWaitCursor = false;
        }
    }

    private Task SaveBundleAsync() => RunExportAsync(async () =>
    {
        ReportData data = _session.CreateReport(includeEvents: true);
        string folder = await Task.Run(() => ReportWriter.WriteBundle(ReportsFolder, data));
        if (CanCapture)
        {
            try { await CapturePngAsync(Path.Combine(folder, "dashboard.png")); }
            catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException or IOException)
            {
                ErrorLog.Write("Dashboard capture skipped", ex);
            }
        }
        await Task.Run(() => ReportWriter.WriteManifest(folder));
        return folder;
    });

    private async Task SaveTextAsync(string filter, string fileName, bool events, bool bom, Func<ReportData, string, string> build)
    {
        // The data is frozen when the command is issued, not when the dialog is closed.
        ReportData data = _session.CreateReport(events);
        Directory.CreateDirectory(ReportsFolder);
        saveDialog.Filter = filter;
        saveDialog.InitialDirectory = ReportsFolder;
        saveDialog.FileName = fileName;
        if (saveDialog.ShowDialog(this) != DialogResult.OK) return;

        string path = saveDialog.FileName;
        await RunExportAsync(async () =>
        {
            await Task.Run(() => ReportWriter.WriteText(path, build(data, path), bom));
            return path;
        });
    }

    private async void MnuReportBundle_Click(object? sender, EventArgs e) => await SaveBundleAsync();

    private async void MnuReportHtml_Click(object? sender, EventArgs e) =>
        await SaveTextAsync("HTML report|*.html", $"wikimonitor_{Stamp()}.html", false, false,
            (data, _) => ReportWriter.Html(data));

    private async void MnuReportMarkdown_Click(object? sender, EventArgs e) =>
        await SaveTextAsync("Markdown report|*.md", $"wikimonitor_{Stamp()}.md", false, false, (data, path) =>
        {
            string name = Path.GetFileNameWithoutExtension(path) + "_diagrams";
            ReportWriter.WriteDiagrams(Path.Combine(Path.GetDirectoryName(path)!, name), data);
            return ReportWriter.Markdown(data, Uri.EscapeDataString(name) + "/");
        });

    private async void MnuReportCsv_Click(object? sender, EventArgs e) =>
        await SaveTextAsync("CSV data|*.csv", $"wikimonitor_events_{Stamp()}.csv", true, true,
            (data, _) => ReportWriter.EventsCsv(data));

    private async void MnuReportJson_Click(object? sender, EventArgs e) =>
        await SaveTextAsync("JSON summary|*.json", $"wikimonitor_summary_{Stamp()}.json", false, false,
            (data, _) => ReportWriter.Summary(data));

    private async void MnuReportSvg_Click(object? sender, EventArgs e) => await RunExportAsync(async () =>
    {
        ReportData data = _session.CreateReport(includeEvents: false);
        string folder = Path.Combine(ReportsFolder, "diagrams_" + Stamp());
        await Task.Run(() => ReportWriter.WriteDiagrams(folder, data));
        return folder;
    });

    // ================================================================ captures

    private bool CanCapture =>
        _webReady && Visible && WindowState != FormWindowState.Minimized && webView.CoreWebView2 != null;

    private async Task CaptureAsync(string extension, Func<string, Task> capture) => await RunExportAsync(async () =>
    {
        if (!CanCapture) throw new InvalidOperationException("The dashboard must be visible to be captured.");
        string folder = Path.Combine(_outputFolder, "captures");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, $"wikimonitor_{Stamp()}{extension}");
        await capture(path);

        // Integrity fingerprint next to each capture.
        await using (FileStream file = File.OpenRead(path))
        {
            byte[] hash = await SHA256.HashDataAsync(file);
            await File.WriteAllTextAsync(path + ".sha256", $"{Convert.ToHexStringLower(hash)}  {Path.GetFileName(path)}\n");
        }
        return path;
    });

    private async Task CapturePngAsync(string path)
    {
        await using FileStream file = File.Create(path);
        await webView.CoreWebView2!.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, file);
    }

    private async Task CaptureFullPageAsync(string path)
    {
        CoreWebView2 core = webView.CoreWebView2!;
        using JsonDocument metrics = JsonDocument.Parse(await core.CallDevToolsProtocolMethodAsync("Page.getLayoutMetrics", "{}"));
        JsonElement size = metrics.RootElement.GetProperty("cssContentSize");
        string parameters = JsonSerializer.Serialize(new
        {
            format = "png",
            captureBeyondViewport = true,
            clip = new
            {
                x = 0,
                y = 0,
                width = size.GetProperty("width").GetDouble(),
                height = Math.Min(size.GetProperty("height").GetDouble(), 16_000),
                scale = 1
            }
        });
        using JsonDocument shot = JsonDocument.Parse(await core.CallDevToolsProtocolMethodAsync("Page.captureScreenshot", parameters));
        await File.WriteAllBytesAsync(path, shot.RootElement.GetProperty("data").GetBytesFromBase64());
    }

    private async Task CapturePdfAsync(string path)
    {
        CoreWebView2 core = webView.CoreWebView2!;
        CoreWebView2PrintSettings print = core.Environment.CreatePrintSettings();
        print.ShouldPrintBackgrounds = true;
        print.Orientation = CoreWebView2PrintOrientation.Landscape;
        print.ScaleFactor = 0.7;
        if (!await core.PrintToPdfAsync(path, print)) throw new IOException("The PDF could not be written.");
    }

    private async void MnuCapturePng_Click(object? sender, EventArgs e) => await CaptureAsync(".png", CapturePngAsync);
    private async void MnuCaptureFull_Click(object? sender, EventArgs e) => await CaptureAsync("_full.png", CaptureFullPageAsync);
    private async void MnuCapturePdf_Click(object? sender, EventArgs e) => await CaptureAsync(".pdf", CapturePdfAsync);

    // ================================================================ window, help, tray

    private void BtnFolder_Click(object? sender, EventArgs e)
    {
        try
        {
            Directory.CreateDirectory(_outputFolder);
            TryShell(_outputFolder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SetMessage("Could not open the output folder: " + ex.Message);
        }
    }

    private void MnuViewTab_Click(object? sender, EventArgs e)
    {
        if (sender is ToolStripMenuItem { Tag: string view }) Post(new { type = "view", name = view });
    }

    private void MnuViewFullScreen_Click(object? sender, EventArgs e) => ToggleFullScreen();

    private void ToggleFullScreen()
    {
        _fullScreen = !_fullScreen;
        if (_fullScreen)
        {
            _stateBeforeFullScreen = WindowState;
            _scopeBeforeFullScreen = btnScope.Checked;
            SetScopePanel(false);
            menuStrip.Visible = toolStrip.Visible = statusStrip.Visible = false;
            WindowState = FormWindowState.Normal;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            Toast("Full screen — press F11 to leave.");
        }
        else
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            WindowState = _stateBeforeFullScreen;
            menuStrip.Visible = toolStrip.Visible = statusStrip.Visible = true;
            SetScopePanel(_scopeBeforeFullScreen);
        }
        mnuViewFullScreen.Checked = _fullScreen;
    }

    private void MnuViewOnTop_Click(object? sender, EventArgs e) => mnuViewOnTop.Checked = TopMost = !TopMost;

    private void MnuHelpStream_Click(object? sender, EventArgs e) => OpenExternal(HelpUrl);

    private void MnuHelpAbout_Click(object? sender, EventArgs e) =>
        MessageBox.Show(this,
            $"{AppInfo.Name} {AppInfo.Version}\nReal-time monitoring of Wikipedia and Wikimedia changes.\n\n" +
            $"Source: {AppInfo.StreamUrl}\nUser-Agent: {AppInfo.UserAgent}\n\nOutput folder:\n{_outputFolder}\n\n" +
            "F5 start · Shift+F5 stop · F6 freeze · F11 full screen\nCtrl+1…6 views · Ctrl+S report · Ctrl+P capture",
            "About " + AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);

    private void MnuTrayShow_Click(object? sender, EventArgs e)
    {
        Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
    }

    private async void MnuTrayToggle_Click(object? sender, EventArgs e)
    {
        if (_streamCts == null) StartStream();
        else await StopStreamAsync();
    }

    private void MnuFileExit_Click(object? sender, EventArgs e) => Close();

    // ================================================================ keyboard

    private void WebView_KeyDown(object? sender, KeyEventArgs e)
    {
        if (HandleShortcut(e.KeyData)) e.Handled = true;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) =>
        HandleShortcut(keyData) || base.ProcessCmdKey(ref msg, keyData);

    private bool HandleShortcut(Keys keys)
    {
        Action? action = keys switch
        {
            Keys.F5 => StartStream,
            Keys.Shift | Keys.F5 => () => BtnStop_Click(this, EventArgs.Empty),
            Keys.F6 => () => SetPaused(!_paused),
            Keys.F11 => ToggleFullScreen,
            Keys.Control | Keys.S => () => MnuReportBundle_Click(this, EventArgs.Empty),
            Keys.Control | Keys.O => () => BtnFolder_Click(this, EventArgs.Empty),
            Keys.Control | Keys.P => () => MnuCapturePng_Click(this, EventArgs.Empty),
            Keys.Control | Keys.R => () => MnuStreamRecord_Click(this, EventArgs.Empty),
            Keys.Control | Keys.B => () => SetScopePanel(!btnScope.Checked),
            Keys.Control | Keys.D1 => () => Post(new { type = "view", name = "overview" }),
            Keys.Control | Keys.D2 => () => Post(new { type = "view", name = "live" }),
            Keys.Control | Keys.D3 => () => Post(new { type = "view", name = "visual" }),
            Keys.Control | Keys.D4 => () => Post(new { type = "view", name = "rankings" }),
            Keys.Control | Keys.D5 => () => Post(new { type = "view", name = "alerts" }),
            Keys.Control | Keys.D6 => () => Post(new { type = "view", name = "logs" }),
            _ => null
        };
        if (action == null) return false;

        // The same key press may arrive both from the WebView2 control and from the form.
        if (keys == _lastShortcut && Environment.TickCount64 - _lastShortcutAt < 150) return true;
        _lastShortcut = keys;
        _lastShortcutAt = Environment.TickCount64;

        BeginInvoke(action); // never run a modal dialog from inside a WebView2 key callback
        return true;
    }
}
