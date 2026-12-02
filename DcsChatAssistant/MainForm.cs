using System.Diagnostics;
using System.Globalization;
using System.Collections.Concurrent;
using DcsChatAssistant.Models;
using DcsChatAssistant.Services;

namespace DcsChatAssistant;

public partial class MainForm : Form
{
    private readonly SettingsService _settings = new();
    private readonly JsonlTailReader _tail = new();
    private readonly OpenAiTranslationService _translator = new();
    private readonly ChatContextHistory _chatContext = new();
    private readonly ConcurrentQueue<(ChatRecord Record, Guid Id, bool SuppressVr)> _queue = new();
    private int _processing;
    private bool _outgoingBusy;
    private bool _vrBusy;
    private readonly SemaphoreSlim _sendGate = new(1, 1);
    private sealed class Echo(string message, string destination)
    {
        public string Message = message, Destination = destination;
        public long Started = Stopwatch.GetTimestamp();
        public string? PlayerId;
        public bool WindowsIncoming;
        public List<ChatRecord> Held = new();
        public bool Matches(ChatRecord r) => r.Message == Message && r.ToPlayerId == Destination;
        public bool Expired => Stopwatch.GetElapsedTime(Started).TotalSeconds >= 10;
    }
    private readonly List<Echo> _echoes = new();
    private void ExpireEchoes() => _echoes.RemoveAll(x => x.PlayerId != null && x.Expired);
    private async Task SendSharedAsync(string english, string japanese, bool all, bool fromVr = false)
    {
        english = SingleLine(english).Trim();
        if (string.IsNullOrWhiteSpace(english)) throw new InvalidOperationException("Message is empty.");
        await _sendGate.WaitAsync();
        Echo? echo = null;
        try
        {
            ExpireEchoes();
            bool hasJapanese = NativeEnabled && !string.IsNullOrWhiteSpace(japanese);
            if (hasJapanese || fromVr) { echo = new(english, all ? "-1" : "-2") { WindowsIncoming = !hasJapanese }; _echoes.Add(echo); }
            var record = await ChatSendService.SendAsync(LogPath, english, all);
            if (echo == null) return;
            record.Message = english; record.ToPlayerId = echo.Destination;
            echo.PlayerId = record.FromPlayerId;
            var matched = false;
            foreach (var held in echo.Held)
            {
                if (!matched && held.FromPlayerId == echo.PlayerId) { matched = true; if (echo.WindowsIncoming) DisplayIncoming(held, suppressVr: true); }
                else DisplayIncoming(held);
            }
            echo.Held.Clear();
            if (matched || echo.Expired) _echoes.Remove(echo);
            if (!IsDisposed && !Disposing)
            {
                var now = DateTime.Now;
                if (hasJapanese)
                {
                    var id = AddRows(record, now);
                    SetTranslation(id, japanese, suppressVr: fromVr);
                }
                if (fromVr)
                {
                    var player = record.IsSystem ? L("システム", "System") : record.PlayerName;
                    var color = record.IsSystem ? "FFFFFF" : record.Side switch { 1 => "FF6060", 2 => "609AFF", 0 => "F2F2F2", _ => "FFFFFF" };
                    AddVrLine(color, $"[{now:HH:mm:ss}][{(all ? "2ALL" : "2Allies")}][{player}] {(hasJapanese ? japanese : english)}");
                }
            }
        }
        catch
        {
            if (echo != null) { _echoes.Remove(echo); foreach (var held in echo.Held) DisplayIncoming(held); }
            throw;
        }
        finally { _sendGate.Release(); }
    }
    private string VrDir => Path.Combine(Path.GetDirectoryName(LogPath)!, "vr");
    private readonly List<(Guid Id, string Line)> _vrHistory = new();
    private readonly SemaphoreSlim _translationGate = new(1, 1);
    private IReadOnlyList<ModelPrice> _models = Array.Empty<ModelPrice>();
    private readonly DateTime _startedAt;
    private bool _languagesReady;

    public MainForm() : this(DateTime.Now) { }

    internal MainForm(DateTime startedAt)
    {
        _startedAt = startedAt.AddTicks(-(startedAt.Ticks % TimeSpan.TicksPerSecond));
        InitializeComponent();
        _settings.Load();
        PrepareMainWindowLocation();
        menuStrip.GestureTarget = settingsMenu;
        menuStrip.SettingsRightDoubleClick += HiddenSettings_Click;
        foreach (var box in new[] { cmbNativeLanguage, cmbTargetLanguage })
        {
            box.Items.Add(new LanguageChoice("en", "English", "English"));
            foreach (var language in LanguageCatalog.Load()) box.Items.Add(language);
        }
        cmbNativeLanguage.SelectedItem = cmbNativeLanguage.Items.Cast<LanguageChoice>().FirstOrDefault(x => x.Code == _settings.Current.NativeLanguage) ?? cmbNativeLanguage.Items[0];
        cmbTargetLanguage.SelectedItem = cmbTargetLanguage.Items.Cast<LanguageChoice>().FirstOrDefault(x => x.Code == _settings.Current.TargetLanguage) ?? cmbTargetLanguage.Items[0];
        _settings.Current.NativeLanguage = ((LanguageChoice)cmbNativeLanguage.SelectedItem).Code;
        _settings.Current.TargetLanguage = ((LanguageChoice)cmbTargetLanguage.SelectedItem).Code;
        _settings.Save();
        _languagesReady = true;
        ApplyLanguage();
        try
        {
            _models = ModelCatalog.Load();
            var selected = _models.FirstOrDefault(m => m.Id == _settings.Current.Model);
            if (selected is null)
            {
                selected = _models.FirstOrDefault(m => m.Id == "gpt-6-luna") ?? _models[0];
                _settings.Current.Model = selected.Id;
                _settings.Current.ReasoningEffort = selected.ResolveEffort("none") ?? "";
                _settings.Save();
                MessageBox.Show(this, "The saved model is unavailable. Changed to " + selected.Id + ".");
            }
            _settings.Current.ReasoningEffort = selected.ResolveEffort(_settings.Current.ReasoningEffort) ?? "";
        }
        catch (Exception ex) { DiagnosticLog.Error("Model definition", ex); MessageBox.Show(this, "Model definition error: " + ex.Message); }
        _tail.RecordReceived += Tail_RecordReceived;
        _tail.Error += (_, message) => SetStatus(message);
        InitializeLog();
        FormClosing += (_, _) => { SaveMainWindow(); _settings.Save(); _tail.Dispose(); };
    }

    private bool NativeEnabled => !string.IsNullOrEmpty(LanguageCatalog.Prompt(_settings.Current.NativeLanguage));
    private string L(string ja,string en) => en;
    private void ApplyLanguage()
    {
        fileMenu.Text=L("ファイル","File"); exitMenu.Text=L("終了","Exit"); settingsMenu.Text=L("設定","Settings");
        column1.HeaderText=L("時刻","Time"); column2.HeaderText=L("プレイヤー名/送信先","Player / Channel"); column3.HeaderText=L("メッセージ","Message");
        lblJapanese.Text=L("母国語","Native"); lblEnglish.Text=L("翻訳先","Target"); btnTranslate.Text=L("翻訳","Translate");
        chatFilterMenu.Text=L("チャットフィルター...","Chat Filter...");
        if (!NativeEnabled) txtJapanese.Clear(); UpdateSendButtons(); RefreshUsage();
    }
    private void PublishLanguage()=>WriteVr("language", "en\n"+_settings.Current.NativeLanguage+"\n"+(NativeEnabled?"1":"0"));
    private void HelpMenu_DropDownOpening(object? sender, EventArgs e)
    {
        while (manualMenu.DropDownItems.Count > 0)
            manualMenu.DropDownItems[0].Dispose();

        var folder = Path.Combine(AppContext.BaseDirectory, "Manuals");
        (string Code, string Name)[] languages =
        [
            ("EN", "English"), ("JA", "日本語"),
            ("ZH-CN", "简体中文"), ("ZH-TW", "繁體中文"),
            ("RU", "Русский"), ("DE", "Deutsch"), ("FR", "Français"),
            ("KO", "한국어"), ("ES", "Español"), ("PT-BR", "Português (Brasil)"),
            ("IT", "Italiano"), ("PL", "Polski"), ("TR", "Türkçe")
        ];
        foreach (var language in languages)
        {
            var path = Path.Combine(folder, $"DCSChatAssistant{language.Code}.pdf");
            if (!File.Exists(path)) continue;
            var item = new ToolStripMenuItem(language.Name);
            item.Click += (_, _) => OpenManual(path);
            manualMenu.DropDownItems.Add(item);
        }
        manualMenu.Enabled = manualMenu.DropDownItems.Count > 0;
    }
    private void OpenManual(string path)
    {
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
        catch (Exception ex) { DiagnosticLog.Error("Open manual", ex); MessageBox.Show(this, "Unable to open the manual: " + ex.Message, "Help", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
    private void About_Click(object? sender, EventArgs e)
    {
        using var form = new AboutForm();
        form.ShowDialog(this);
    }
    private void Settings_Click(object? sender, EventArgs e)
    {
        using var form=new SettingsForm(_settings,_models); form.SettingsChanged += () => { ApplyLanguage(); PublishHotkey(); PublishLanguage(); };
        form.ShowDialog(this);
        ApplyLanguage(); PublishHotkey(); PublishLanguage();
    }
    private void HiddenSettings_Click(object? sender, EventArgs e)
    {
        if (_settings.Current.NativeLanguage != "ja") return;
        using var form = new HiddenSettingsForm(_settings);
        form.ShowDialog(this);
    }
    private void PublishOriginal(ChatRecord record, DateTime dt)
    {
        var color=record.IsSystem?"FFFFFF":record.Side switch {1=>"FF6060",2=>"609AFF",0=>"F2F2F2",_=>"FFFFFF"};
        var channel=record.IsSystem?"":record.ToPlayerId switch {"-1"=>"[2ALL]","-2"=>"[2Allies]",_=>record.IsPrivate?"[Private]":""};
        AddVrLine(color,$"[{dt:HH:mm:ss}]{channel}[{(record.IsSystem?L("システム","System"):record.PlayerName)}] {record.Message}");
    }

    // Choose the saved monitor before handle creation so WinForms initializes at its DPI.
    private void PrepareMainWindowLocation()
    {
        var settings = _settings.Current;
        if (settings.MainWindowX is not int x || settings.MainWindowY is not int y ||
            Math.Abs((long)x) > 1000000 || Math.Abs((long)y) > 1000000) return;
        var area = SavedWindowScreen(x, y).WorkingArea;
        StartPosition = FormStartPosition.Manual;
        Location = new Point(Math.Clamp(x, area.Left, area.Right - 1),
            Math.Clamp(y, area.Top, area.Bottom - 1));
    }

    private Screen SavedWindowScreen(int x, int y)
    {
        var settings = _settings.Current;
        if (settings.MainWindowWidth is int width && settings.MainWindowHeight is int height &&
            width > 0 && height > 0 && width <= 100000 && height <= 100000)
            return Screen.FromRectangle(new Rectangle(x, y, width, height));
        return Screen.FromPoint(new Point(x, y));
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        RestoreMainWindow();
    }

    private void RestoreMainWindow()
    {
        var settings = _settings.Current;
        if (settings.MainWindowX is not int x || settings.MainWindowY is not int y ||
            settings.MainWindowWidth is not int width || settings.MainWindowHeight is not int height ||
            width <= 0 || height <= 0 || width > 100000 || height > 100000 ||
            Math.Abs((long)x) > 1000000 || Math.Abs((long)y) > 1000000) return;
        // Select the monitor from the saved desktop rectangle, not the startup HWND.
        // Negative coordinates are valid on monitors to the left/above the primary monitor.
        var area = SavedWindowScreen(x, y).WorkingArea;
        StartPosition = FormStartPosition.Manual;

        // Move the hidden form to the target monitor first. Its per-monitor DPI can
        // then be used to restore the saved physical dimensions correctly.
        int initialWidth = Math.Min(area.Width, Math.Max(MinimumSize.Width, width));
        int initialHeight = Math.Min(area.Height, Math.Max(MinimumSize.Height, height));
        Bounds = new Rectangle(Math.Clamp(x, area.Left, area.Right - initialWidth),
            Math.Clamp(y, area.Top, area.Bottom - initialHeight), initialWidth, initialHeight);

        // Legacy settings have no DPI: retain their physical size, then clamp to the scaled minimum.
        int savedDpi = settings.MainWindowDpi is >= 48 and <= 960 ? settings.MainWindowDpi.Value : DeviceDpi;
        width = (int)Math.Round(width * (double)DeviceDpi / savedDpi);
        height = (int)Math.Round(height * (double)DeviceDpi / savedDpi);
        width = Math.Min(area.Width, Math.Max(MinimumSize.Width, width));
        height = Math.Min(area.Height, Math.Max(MinimumSize.Height, height));
        Bounds = new Rectangle(Math.Clamp(x, area.Left, area.Right - width),
            Math.Clamp(y, area.Top, area.Bottom - height), width, height);
        if (settings.MainWindowMaximized) WindowState = FormWindowState.Maximized;
    }

    private FormWindowState _lastNonMinimizedState = FormWindowState.Normal;
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState != FormWindowState.Minimized) _lastNonMinimizedState = WindowState;
    }

    private void SaveMainWindow()
    {
        var bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        if (bounds.Width <= 0 || bounds.Height <= 0) return;
        var settings = _settings.Current;
        settings.MainWindowX = bounds.X;
        settings.MainWindowY = bounds.Y;
        settings.MainWindowWidth = bounds.Width;
        settings.MainWindowHeight = bounds.Height;
        settings.MainWindowDpi = DeviceDpi;
        settings.MainWindowMaximized = (WindowState == FormWindowState.Minimized ? _lastNonMinimizedState : WindowState) == FormWindowState.Maximized;
    }

    private static string LogPath => DiagnosticLog.ChatPath(DateTime.Now);
    private string? _monitoredPath;

    private void InitializeLog()
    {
        var path = LogPath;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            Directory.CreateDirectory(VrDir);
            foreach (var file in Directory.GetFiles(VrDir)) if (Path.GetFileName(file) is "request" or "response" or "history" or "request.tmp" or "response.tmp" or "history.tmp") File.Delete(file);
            PublishHistory();
            PublishHotkey(); PublishLanguage();
            _monitoredPath = path; _tail.SetFile(path); pollTimer.Start(); SetStatus("Monitoring: " + Path.GetFileName(path));
        }
        catch (Exception ex) { SetStatus("Log initialization error: " + ex.Message); MessageBox.Show(this, ex.Message, "Log initialization error"); }
    }

    private void PollTimer_Tick(object? sender, EventArgs e) { RefreshUsage(); ExpireEchoes(); _tail.ReadNewLines(); var path = LogPath; if (path != _monitoredPath) { _monitoredPath = path; _tail.SetFile(path); SetStatus("Monitoring: " + Path.GetFileName(path)); } _ = PollVrAsync(); }

    private void WriteVr(string name, string value)
    {
        var path = Path.Combine(VrDir, name);
        File.WriteAllText(path + ".tmp", value, new System.Text.UTF8Encoding(false));
        File.Move(path + ".tmp", path, true);
    }
    private void PublishHotkey() => WriteVr("hotkey", _settings.Current.GameHotkey);
    private void PublishHistory()
    {
        try { WriteVr("history", string.Join("\n", _vrHistory.Select(x => x.Line))); }
        catch (Exception ex) { SetStatus(ex.Message); }
    }
    private static string SingleLine(string text) => text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
    private async Task<string> TranslateOutgoingAsync(string text, string targetLanguage = "English")
    {
        if (!NativeEnabled) throw new InvalidOperationException(L("母国語が未設定です。", "Native language is not set."));
        text = SingleLine(text).Trim();
        if (string.IsNullOrWhiteSpace(text)) throw new InvalidOperationException("Input is empty.");
        if (!_models.Any(m => m.Id == _settings.Current.Model)) throw new InvalidOperationException("Select a supported model in OpenAI settings.");
        var role = _settings.Current.Roles.FirstOrDefault(r => r.Name == _settings.Current.SelectedRoleName) ?? _settings.Current.Roles.First();
        var key = _settings.GetApiKey(); var model = _settings.Current.Model;
        var at = DateTime.Now;
        var state = DcsContextState.Read(LogPath);
        var context = _chatContext.Snapshot(at, state?.SessionId,
            string.IsNullOrWhiteSpace(state?.PlayerName) ? "Self" : state.PlayerName, _settings.Current);
        await _translationGate.WaitAsync();
        try { if (!NativeEnabled) throw new InvalidOperationException(L("母国語が未設定です。","Native language is not set.")); return await _translator.TranslateAsync(text, role, key, model, toEnglish: true, effort: _settings.Current.ReasoningEffort, nativeLanguage: LanguageCatalog.Prompt(_settings.Current.NativeLanguage), targetLanguage: targetLanguage, context: context); }
        finally { _translationGate.Release(); }
    }
    private async Task PollVrAsync()
    {
        if (_vrBusy) return;
        var path = Path.Combine(VrDir, "request");
        if (!File.Exists(path)) return;
        _vrBusy = true;
        string id = "";
        try
        {
            var parts = File.ReadAllText(path).Split('\n', 4);
            File.Delete(path);
            if (parts.Length != 4) return;
            id = parts[0];
            if (!long.TryParse(parts[1], out var expires) || expires < DateTimeOffset.UtcNow.ToUnixTimeSeconds()) throw new InvalidOperationException("Request expired");
            if (string.IsNullOrWhiteSpace(parts[3])) throw new InvalidOperationException("Input is empty.");
            string result;
            if (parts[2] == "translate") result = await TranslateOutgoingAsync(parts[3], LanguageCatalog.Prompt(_settings.Current.TargetLanguage));
            else if (parts[2] is "all" or "team") {
                var payload = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(parts[3]);
                if (payload == null || !payload.TryGetValue("english", out var english) || string.IsNullOrWhiteSpace(english)) throw new InvalidOperationException("Invalid message");
                await SendSharedAsync(english.Trim(), payload.GetValueOrDefault("japanese") ?? "", parts[2] == "all", fromVr: true); result = "DCS API call completed";
            }
            else throw new InvalidOperationException("Unknown request");
            WriteVr("response", id + "\nOK\n" + result);
        }
        catch (Exception ex) { try { WriteVr("response", id + "\nERROR\n" + ex.Message); } catch { } SetStatus(ex.Message); }
        finally { _vrBusy = false; }
    }

    private void Tail_RecordReceived(object? sender, ChatRecord record)
    {
        if (InvokeRequired) { BeginInvoke(new Action(() => Tail_RecordReceived(sender, record))); return; }
        if (DateTime.TryParseExact(record.CapturedAt, "yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var capturedAt)
            && capturedAt >= _startedAt)
        {
            if (record.Source == "contextSession") { _chatContext.SetSession(record.SessionId); return; }
            _chatContext.Capture(record, capturedAt, _settings.Current);
        }
        else if (record.Source == "contextSession") return;
        ExpireEchoes();
        foreach (var echo in _echoes.ToArray())
        {
            if (echo.Expired || !echo.Matches(record)) continue;
            if (echo.PlayerId == null) { echo.Held.Add(record); return; }
            if (echo.PlayerId == record.FromPlayerId) { _echoes.Remove(echo); if (echo.WindowsIncoming) DisplayIncoming(record, suppressVr: true); return; }
        }
        DisplayIncoming(record);
    }
    private void DisplayIncoming(ChatRecord record, bool suppressVr = false)
    {
        if (IsDisposed || Disposing) return;
        // Filter before adding a row or enqueueing an API request.
        if (!DateTime.TryParseExact(record.CapturedAt, "yyyy-MM-dd'T'HH:mm:ss",
                CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dt))
        {
            SetStatus("Invalid log timestamp: " + record.CapturedAt);
            return;
        }
        if (dt < _startedAt) return;
        var rule = ChatFilterRule.Match(_settings.Current.ChatFilters!, record.PlayerName, record.IsSystem, record.IsPrivate);
        if (!rule.Show) return;
        var id = AddRows(record, dt);
        if (!rule.Translate || !NativeEnabled) { if (!suppressVr) PublishOriginal(record, dt); return; }
        _queue.Enqueue((record, id, suppressVr)); _ = ProcessQueueAsync();
    }
    private Guid AddRows(ChatRecord record, DateTime dt)
    {
        var id = Guid.NewGuid();
        var player = record.IsSystem ? L("システム", "System") : record.PlayerName;
        var destination = record.IsSystem ? "" : record.ToPlayerId switch { "-1" => "[2ALL]", "-2" => "[2Allies]", _ => record.IsPrivate ? "[Private]" : "" };
        int row = gridChat.Rows.Add(dt.ToString("HH:mm:ss"), player, record.Message);
        int translatedRow = gridChat.Rows.Add("", destination, "");
        gridChat.Rows[row].Tag = new ChatRowIdentity(id, record.PlayerName, record.IsSystem, false, record.Side, record.IsPrivate);
        gridChat.Rows[translatedRow].Tag = new ChatRowIdentity(id, record.PlayerName, record.IsSystem, true, record.Side, record.IsPrivate);
        var color = record.IsSystem ? Color.White : record.Side switch { 1 => Color.FromArgb(252,228,228), 2 => Color.FromArgb(227,238,252), 0 => Color.FromArgb(242,242,242), _ => Color.White };
        foreach (int index in new[] { row, translatedRow }) { gridChat.Rows[index].DefaultCellStyle.BackColor = color; gridChat.Rows[index].DefaultCellStyle.ForeColor = Color.Black; gridChat.Rows[index].DefaultCellStyle.SelectionBackColor = color; gridChat.Rows[index].DefaultCellStyle.SelectionForeColor = Color.Black; }
        gridChat.FirstDisplayedScrollingRowIndex = Math.Max(0, gridChat.Rows.Count - 1);
        return id;
    }

    private async Task ProcessQueueAsync()
    {
        if (Interlocked.Exchange(ref _processing, 1) == 1) return;
        try
        {
            while (_queue.TryDequeue(out var item))
            {
                try
                {
                    if (!NativeEnabled) { if (!item.SuppressVr) PublishOriginal(item.Record, DateTime.Parse(item.Record.CapturedAt, CultureInfo.InvariantCulture)); continue; }
                    if (!_models.Any(m => m.Id == _settings.Current.Model))
                        throw new InvalidOperationException("Select a supported model in OpenAI settings.");
                    var role = _settings.Current.Roles.FirstOrDefault(r => r.Name == _settings.Current.SelectedRoleName) ?? _settings.Current.Roles.First();
                    await _translationGate.WaitAsync();
                    string result;
                    try { if (!NativeEnabled) { if (!item.SuppressVr) PublishOriginal(item.Record, DateTime.Parse(item.Record.CapturedAt, CultureInfo.InvariantCulture)); continue; } result = await _translator.TranslateAsync(item.Record.Message, role, _settings.GetApiKey(), _settings.Current.Model, effort: _settings.Current.ReasoningEffort, nativeLanguage: LanguageCatalog.Prompt(_settings.Current.NativeLanguage), context: item.Record.Context, chatSupplement: _settings.Current.NativeLanguage == "ja" && _settings.Current.ChatSupplement); }
                    finally { _translationGate.Release(); }
                    SetTranslation(item.Id, result, item.SuppressVr);
                }
                catch (Exception ex)
                {
                    SetTranslation(item.Id, "[Translation error] " + ex.Message, item.SuppressVr);
                    SetStatus("Translation error: " + ex.Message);
                }
            }
        }
        finally { Interlocked.Exchange(ref _processing, 0); if (!_queue.IsEmpty) _ = ProcessQueueAsync(); }
    }

    private void NativeLanguage_Changed(object? sender, EventArgs e)
    {
        if (!_languagesReady || cmbNativeLanguage.SelectedItem is not LanguageChoice choice || _settings.Current.NativeLanguage == choice.Code) return;
        _settings.Current.NativeLanguage = choice.Code;
        txtEnglish.Clear();
        _settings.Save();
        ApplyLanguage();
        PublishLanguage();
    }
    private void TargetLanguage_Changed(object? sender, EventArgs e)
    {
        if (!_languagesReady || cmbTargetLanguage.SelectedItem is not LanguageChoice choice) return;
        if (_settings.Current.TargetLanguage == choice.Code) return;
        _settings.Current.TargetLanguage = choice.Code;
        txtEnglish.Clear();
        _settings.Save();
    }
    private void Japanese_TextChanged(object? sender, EventArgs e) { txtEnglish.Clear(); UpdateSendButtons(); }
    private void Input_DoubleClick(object? sender, EventArgs e)
    {
        if (sender is TextBox box && !box.ReadOnly) box.Clear();
    }
    private void English_TextChanged(object? sender, EventArgs e) => UpdateSendButtons();
    private void UpdateSendButtons()
    {
        txtJapanese.Enabled = NativeEnabled;
        btnTranslate.Enabled = NativeEnabled && !_outgoingBusy && !string.IsNullOrWhiteSpace(txtJapanese.Text);
        btnAll.Enabled = btnTeam.Enabled = !_outgoingBusy && !string.IsNullOrWhiteSpace(txtEnglish.Text);
        txtJapanese.ReadOnly = txtEnglish.ReadOnly = _outgoingBusy;
        cmbTargetLanguage.Enabled = cmbNativeLanguage.Enabled = !_outgoingBusy;
    }
    private async void Translate_Click(object? sender, EventArgs e)
    {
        if (!NativeEnabled || _outgoingBusy || string.IsNullOrWhiteSpace(txtJapanese.Text)) return;
        _outgoingBusy = true; txtEnglish.Clear(); UpdateSendButtons();
        try
        {
            string result = await TranslateOutgoingAsync(txtJapanese.Text, (cmbTargetLanguage.SelectedItem as LanguageChoice)?.Prompt ?? "English");
            if (IsDisposed || Disposing) return;
            txtEnglish.Text = result; SetStatus(L("翻訳完了", "Translation complete"));
        }
        catch (Exception ex) { AddVrLine("FFFF00", $"[{DateTime.Now:HH:mm:ss}] 翻訳失敗：{ex.Message}"); SetStatus(L("Translation error: ", "Translation error: ") + ex.Message); if (!IsDisposed && !Disposing) MessageBox.Show(this, ex.Message, L("Translation error", "Translation error")); }
        finally { _outgoingBusy = false; if (!IsDisposed && !Disposing) UpdateSendButtons(); }
    }
    private async void SendAll_Click(object? sender, EventArgs e) => await SendChatAsync(true);
    private async void SendTeam_Click(object? sender, EventArgs e) => await SendChatAsync(false);
    private async Task SendChatAsync(bool all)
    {
        if (_outgoingBusy || string.IsNullOrWhiteSpace(txtEnglish.Text)) return;
        _outgoingBusy = true; UpdateSendButtons();
        try
        {
            SetStatus("Sending to DCS...");
            await SendSharedAsync(txtEnglish.Text.Trim(), txtJapanese.Text, all);
            if (IsDisposed || Disposing) return;
            txtJapanese.Clear(); txtEnglish.Clear(); if (NativeEnabled) txtJapanese.Focus(); else txtEnglish.Focus();
            SetStatus(all ? "All: DCS API call completed" : "Allies: DCS API call completed");
        }
        catch (Exception ex) { AddVrLine("FFFF00", $"[{DateTime.Now:HH:mm:ss}] Send failed: {ex.Message}"); SetStatus("Send: " + ex.Message); if (!IsDisposed && !Disposing) MessageBox.Show(this, ex.Message, "DCS send"); }
        finally { _outgoingBusy = false; if (!IsDisposed && !Disposing) UpdateSendButtons(); }
    }

    private sealed record ChatRowIdentity(Guid Id, string PlayerName, bool IsSystem, bool IsTranslation, int? Side, bool IsPrivate);
    private void GridChat_CellMouseDown(object? sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right) return;
        gridChat.ClearSelection();
        if (e.RowIndex < 0) return;
        gridChat.CurrentCell = gridChat.Rows[e.RowIndex].Cells[Math.Max(0, e.ColumnIndex)];
        gridChat.Rows[e.RowIndex].Selected = true;
    }
    private void GridChat_SelectionChanged(object? sender, EventArgs e)
    {
        // Either physical row highlights the same logical message in merged cells.
        gridChat.Invalidate();
    }

    private void GridChat_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.ColumnIndex > 1 ||
            gridChat.Rows[e.RowIndex].Tag is not ChatRowIdentity identity || e.Graphics is null) return;
        int top = identity.IsTranslation ? e.RowIndex - 1 : e.RowIndex;
        if (top < 0 || top + 1 >= gridChat.Rows.Count ||
            gridChat.Rows[top].Tag is not ChatRowIdentity first || first.IsTranslation ||
            gridChat.Rows[top + 1].Tag is not ChatRowIdentity second || !second.IsTranslation ||
            first.Id != second.Id) return;
        var bounds = e.CellBounds;
        var merged = new Rectangle(bounds.X,
            identity.IsTranslation ? bounds.Y - gridChat.Rows[top].Height : bounds.Y,
            bounds.Width, gridChat.Rows[top].Height + gridChat.Rows[top + 1].Height);
        
        var style = gridChat.Rows[top].Cells[e.ColumnIndex].InheritedStyle;
        var state = e.Graphics.Save();
        try
        {
            e.Graphics.SetClip(Rectangle.Intersect(bounds, e.ClipBounds), System.Drawing.Drawing2D.CombineMode.Intersect);
            using var background = new SolidBrush(style.BackColor);
            e.Graphics.FillRectangle(background, bounds);
            using var pen = new Pen(gridChat.GridColor);
            e.Graphics.DrawLine(pen, bounds.Right - 1, bounds.Top, bounds.Right - 1, bounds.Bottom - 1);
            if (identity.IsTranslation)
                e.Graphics.DrawLine(pen, bounds.Left, bounds.Bottom - 1, bounds.Right - 1, bounds.Bottom - 1);
            var textBounds = Rectangle.Inflate(e.ColumnIndex == 1 ? bounds : merged, -4, -2);
            if (textBounds.Width > 0 && textBounds.Height > 0)
                TextRenderer.DrawText(e.Graphics, Convert.ToString(gridChat.Rows[e.ColumnIndex == 1 ? e.RowIndex : top].Cells[e.ColumnIndex].Value) ?? "",
                    style.Font ?? gridChat.Font, textBounds, style.ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak |
                    TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping);
        }
        finally { e.Graphics.Restore(state); }
        e.Handled = true;
    }

    private void ChatContext_Opening(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        e.Cancel = gridChat.SelectedRows.Count != 1 || gridChat.SelectedRows[0].Tag is not ChatRowIdentity;
    }
    private void ChatFilterMenu_Click(object? sender, EventArgs e)
    {
        if (gridChat.SelectedRows.Count == 1 && gridChat.SelectedRows[0].Tag is ChatRowIdentity identity) OpenFilters(identity);
    }
    private void OpenFilters(ChatRowIdentity? identity)
    {
        using var form = new SettingsForm(_settings,_models);
        form.SettingsChanged += () => { ApplyLanguage(); PublishHotkey(); PublishLanguage(); };
        form.OpenFilter(identity?.PlayerName, identity?.IsSystem == true, identity?.IsPrivate == true);
        form.ShowDialog(this);
        ApplyLanguage(); PublishHotkey(); PublishLanguage();
    }

    private void RefreshUsage()
    {
        usageLabel.Text = L("今回: ", "Session: ") + ApiUsage.CostText(ApiUsage.Get(0)) + L("  本日: ", "  Today: ") + ApiUsage.CostText(ApiUsage.Get(1)) + L("  今月: ", "  Month: ") + ApiUsage.CostText(ApiUsage.Get(2));
        usageLabel.ToolTipText = ApiUsage.Warning;
    }
    private void SetStatus(string message)
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(new Action(() => SetStatus(message))); return; }
        System.Diagnostics.Debug.WriteLine(message);
        DiagnosticLog.Write(message);
    }

    private void ExitMenu_Click(object? sender, EventArgs e) => Close();
    private void AddVrLine(string color, string text)
    {
        _vrHistory.Add((Guid.NewGuid(), color + "\t" + SingleLine(text)));
        if (_vrHistory.Count > 50) _vrHistory.RemoveAt(0);
        PublishHistory();
    }
    private void SetTranslation(Guid id, string text, bool suppressVr = false)
    {
        if (IsDisposed || Disposing) return;
        foreach (DataGridViewRow row in gridChat.Rows)
        {
            if (row.Tag is ChatRowIdentity identity && identity.Id == id && identity.IsTranslation)
            {
                row.Cells[2].Value = text;
                if (suppressVr) return;
                var original = gridChat.Rows[row.Index - 1];
                var color = text.StartsWith("[Translation error]", StringComparison.Ordinal) ? "FFFF00" : identity.IsSystem ? "FFFFFF" : identity.Side switch { 1 => "FF6060", 2 => "609AFF", 0 => "F2F2F2", _ => "FFFFFF" };
                var vrDestination = identity.IsSystem ? "" : Convert.ToString(row.Cells[1].Value) switch
                {
                    "[2ALL]" => "[2ALL]",
                    "[2Allies]" => "[2Allies]",
                    "[Private]" => "[Private]",
                    _ => ""
                };
                AddVrLine(color, $"[{original.Cells[0].Value}]{vrDestination}[{original.Cells[1].Value}] {text}");
                return;
            }
        }
    }
}
