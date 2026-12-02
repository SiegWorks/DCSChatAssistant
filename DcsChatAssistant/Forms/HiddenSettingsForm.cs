using DcsChatAssistant.Services;

namespace DcsChatAssistant;

public partial class HiddenSettingsForm : Form
{
    private SettingsService? settings;

    public HiddenSettingsForm() { InitializeComponent(); }

    internal HiddenSettingsForm(SettingsService settings) : this()
    {
        this.settings = settings;
        chkChatSupplement.Checked = settings.Current.ChatSupplement;
    }

    private void Save_Click(object? sender, EventArgs e)
    {
        if (settings is null || settings.Current.NativeLanguage != "ja") return;
        SettingsForm.TrySave(this, () =>
        {
            settings.Update(() => settings.Current.ChatSupplement = chkChatSupplement.Checked);
            return true;
        });
    }

    private void Close_Click(object? sender, EventArgs e) => Close();
}
