using DcsChatAssistant.Services;

namespace DcsChatAssistant;

public partial class OpenAiSettingsPage : UserControl
{
    private SettingsService _settings = new();
    private readonly OpenAiTranslationService _api = new();
    public OpenAiSettingsPage() { InitializeComponent(); }
    public OpenAiSettingsPage(SettingsService settings) : this(settings, ModelCatalog.Load()) { }

    internal OpenAiSettingsPage(SettingsService settings, IReadOnlyList<ModelPrice> models)
    {
        InitializeComponent(); LoadSettings(settings, models);
    }
    internal void LoadSettings(SettingsService settings, IReadOnlyList<ModelPrice> models)
    {
        _settings = settings;
        lblTest.Text="";
        cmbModel.Items.Clear();
        txtApiKey.Text = settings.GetApiKey();
        txtContextTime.Text = settings.Current.ChatContextTimeSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        cmbContextMessages.SelectedIndex = Math.Clamp(settings.Current.ChatContextMessages, 0, 5);
        ContextMessages_Changed(this, EventArgs.Empty);
        try
        {
            foreach (var model in models) cmbModel.Items.Add(model);
            for (int i = 0; i < cmbModel.Items.Count; i++)
                if (cmbModel.Items[i] is ModelPrice m && m.Id == settings.Current.Model) { cmbModel.SelectedIndex = i; break; }
            if (cmbModel.SelectedIndex >= 0 && cmbEffort.Items.Contains(settings.Current.ReasoningEffort))
                cmbEffort.SelectedItem = settings.Current.ReasoningEffort;
            if (cmbModel.SelectedIndex < 0)
            {
                lblTest.Text = (UiText.English?"Saved model is unavailable. Select a model.":"保存済みモデルが一覧にありません。モデルを選択してください。");
                CmbModel_SelectedIndexChanged(this, EventArgs.Empty);
            }
        }
        catch (Exception ex)
        {
            lblTest.Text = (UiText.English?"Model catalog error: ":"モデル定義エラー: ") + ex.Message;
            CmbModel_SelectedIndexChanged(this, EventArgs.Empty);
        }
        _baseline = CurrentValues;
    }
    private (string, string, string, int, string) CurrentValues => (txtApiKey.Text.Trim(), (cmbModel.SelectedItem as ModelPrice)?.Id ?? "", cmbEffort.Text, cmbContextMessages.SelectedIndex, txtContextTime.Text);
    internal bool IsDirty => CurrentValues != _baseline;
    private (string, string, string, int, string) _baseline;
    private static bool ValidContextTime(string text, out int seconds) =>
        int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out seconds)
        && text.All(c => c is >= '0' and <= '9') && seconds is >= 1 and <= 300;
    private void ContextMessages_Changed(object? sender, EventArgs e)
    {
        bool enabled = cmbContextMessages.SelectedIndex > 0;
        if (!enabled && !ValidContextTime(txtContextTime.Text, out _))
            txtContextTime.Text = _settings.Current.ChatContextTimeSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        txtContextTime.Enabled = lblContextTime.Enabled = enabled;
    }
    private void ContextTime_KeyPress(object? sender, KeyPressEventArgs e)
    {
        if (!char.IsControl(e.KeyChar) && e.KeyChar is not (>= '0' and <= '9')) e.Handled = true;
    }
    internal bool SaveChanges()
    {
        if (cmbModel.SelectedItem is not ModelPrice model) { MessageBox.Show(this, (UiText.English?"Select a model.":"モデルを選択してください。")); return false; }
        if (!ValidContextTime(txtContextTime.Text, out int seconds)) { MessageBox.Show(this, "Enter a value between 1 and 300 for Chat context time (sec)."); txtContextTime.Focus(); return false; }
        _settings.Update(()=>{ _settings.SetApiKey(txtApiKey.Text.Trim()); _settings.Current.Model = model.Id; _settings.Current.ReasoningEffort = cmbEffort.Text; _settings.Current.ChatContextMessages = Math.Clamp(cmbContextMessages.SelectedIndex, 0, 5); _settings.Current.ChatContextTimeSeconds = seconds; });
        txtContextTime.Text = seconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        _baseline = CurrentValues;
        lblTest.Text = ""; return true;
    }
    private void BtnSave_Click(object? sender, EventArgs e) => SettingsForm.TrySave(this, SaveChanges);
    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (MessageBox.Show(this, (UiText.English?"Delete the saved API key?":"保存済みAPIキーを削除しますか？"), (UiText.English?"Confirm":"確認"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        txtApiKey.Clear(); lblTest.Text = UiText.English?"Save to delete the API key.":"保存するとAPIキーが削除されます。";
    }
    private bool _testing;
    private async void BtnTest_Click(object? sender, EventArgs e)
    {
        if (_testing || cmbModel.SelectedItem is not ModelPrice selected) return;
        string key = txtApiKey.Text.Trim();
        if (string.IsNullOrWhiteSpace(key))
        {
            MessageBox.Show(this, "Connection failed.\r\nEnter an API key.", "Connection Test", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        _testing = true;
        btnTest.Enabled = false;
        try
        {
            var result = await _api.TestAsync(key, selected.Id, effort: cmbEffort.Text, nativeLanguage: LanguageCatalog.Prompt(_settings.Current.NativeLanguage));
            if (string.IsNullOrWhiteSpace(result)) throw new InvalidOperationException("Empty API response.");
            if (!IsDisposed) MessageBox.Show(this, "Connection successful.", "Connection Test", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, "Connection failed.\r\n" + ex.Message.Replace(key, "[redacted]"), "Connection Test", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _testing = false;
            if (!IsDisposed) btnTest.Enabled = cmbModel.SelectedItem is ModelPrice;
        }
    }

    private void CmbModel_SelectedIndexChanged(object? sender, EventArgs e)
    {
        var model = cmbModel.SelectedItem as ModelPrice;
        lblPrice.Text = model is null ? (UiText.English?"Pricing: not selected":"参考料金: 未選択") :
            FormattableString.Invariant($"{(UiText.English?"Pricing (USD / 1M tokens)":"参考料金 (USD / 100万トークン)")}\r\n{(UiText.English?"Input":"入力")}: ${model.Input:0.00####}    {(UiText.English?"Output":"出力")}: ${model.Output:0.00####}");
        var previous = cmbEffort.SelectedItem as string;
        cmbEffort.Items.Clear();
        if (model is not null)
        {
            foreach (var effort in model.SupportedEfforts) cmbEffort.Items.Add(effort);
            var resolved = model.ResolveEffort(previous);
            if (resolved is not null) cmbEffort.SelectedItem = resolved;
        }
        cmbEffort.Enabled = cmbEffort.Items.Count > 0;
        btnSave.Enabled = model is not null;
        btnTest.Enabled = !_testing && model is not null;
    }

    private void ChkShowKey_CheckedChanged(object? sender, EventArgs e) => txtApiKey.UseSystemPasswordChar = !chkShowKey.Checked;
}
