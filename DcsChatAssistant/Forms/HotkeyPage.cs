namespace DcsChatAssistant;
public partial class HotkeyPage : UserControl
{
    internal Action? EmbeddedSave;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Hotkey => keyBox.Text;
    public HotkeyPage() : this("Ctrl+Shift+j") { }
    internal void LoadKey(string key) => keyBox.Text=key;
    internal bool SaveChanges() { EmbeddedSave?.Invoke(); return true; }
    private void SaveKey(object? sender, EventArgs e) => SettingsForm.TrySave(this, SaveChanges);
    public HotkeyPage(string key) { InitializeComponent(); keyBox.Text = key; }
    private void Capture(object? sender, KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        if (!e.Control && !e.Shift && !e.Alt) return;
        string? key = (int)e.KeyCode >= (int)Keys.A && (int)e.KeyCode <= (int)Keys.Z ? e.KeyCode.ToString().ToLowerInvariant() : (int)e.KeyCode >= (int)Keys.D0 && (int)e.KeyCode <= (int)Keys.D9 ? ((int)e.KeyCode-(int)Keys.D0).ToString() : (int)e.KeyCode >= (int)Keys.F1 && (int)e.KeyCode <= (int)Keys.F12 ? e.KeyCode.ToString() : null;
        if (key != null) keyBox.Text = (e.Control ? "Ctrl+" : "") + (e.Shift ? "Shift+" : "") + (e.Alt ? "Alt+" : "") + key;
    }
    private void ResetKey(object? sender, EventArgs e) => keyBox.Text = "Ctrl+Shift+j";
}
