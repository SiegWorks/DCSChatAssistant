using DcsChatAssistant.Services;
namespace DcsChatAssistant;
public partial class SettingsForm : Form
{
    internal event Action? SettingsChanged;
    private readonly SettingsService settings;
    private readonly IReadOnlyList<ModelPrice> models;
    public SettingsForm() { settings=new SettingsService(); models=Array.Empty<ModelPrice>(); InitializeComponent(); }
    internal SettingsForm(SettingsService settings, IReadOnlyList<ModelPrice> models)
    {
        this.settings=settings; this.models=models; InitializeComponent();
        BuildPages();
        tabs.Deselecting += Tabs_Deselecting; FormClosing += Settings_Closing;
    }
    private void Close_Click(object? sender, EventArgs e) => Close();
    internal void OpenFilter(string? playerName, bool system, bool privateChat = false)
    {
        tabs.SelectedTab=filterTab;
        filterPage.LoadSettings(settings, playerName, system, privateChat);
    }
    private void BuildPages()
    {
        rolePage.LoadRoles(settings.Current.Roles,settings.Current.SelectedRoleName);
        rolePage.EmbeddedSave=()=>{settings.Update(()=>{settings.Current.Roles=rolePage.Roles.Select(r=>new Models.TranslationRole{Name=r.Name,Instructions=r.Instructions}).ToList();settings.Current.SelectedRoleName=rolePage.SelectedRoleName;});};
        filterPage.LoadSettings(settings,null,false);
        hotkeyPage.LoadKey(settings.Current.GameHotkey);
        hotkeyPage.EmbeddedSave=()=>{settings.Update(()=>settings.Current.GameHotkey=hotkeyPage.Hotkey);SettingsChanged?.Invoke();};
        openAiPage.LoadSettings(settings,models);
        UiText.Apply(this);
        Text=UiText.English?"Settings":"設定";
        string[] names=["OpenAI","Translation Role","Chat Filter","Hotkey"];
        for(int i=0;i<names.Length;i++) tabs.TabPages[i].Text=names[i];
        closeButton.Text="Close";
    }
    internal static bool TrySave(Control owner, Func<bool> save)
    {
        try { return save(); }
        catch(Exception ex) { MessageBox.Show(owner,(UiText.English?"Save failed: ":"保存エラー: ")+ex.Message); return false; }
    }
    private bool ConfirmLeave(TabPage? page)
    {
        bool dirty = page==roleTab?rolePage.IsDirty:page==filterTab?filterPage.IsDirty:page==keyTab?hotkeyPage.Hotkey!=settings.Current.GameHotkey:page==apiTab && openAiPage.IsDirty;
        if(!dirty) return true;
        var answer=MessageBox.Show(this,UiText.English?"There are unsaved changes. Save them?":"設定内容が変更されています。変更内容を保存しますか？",UiText.English?"Save Changes":"保存確認",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button3);
        if(answer!=DialogResult.Yes && answer!=DialogResult.No) return false;
        if(answer==DialogResult.Yes) return TrySave(this,()=>page==roleTab?rolePage.SaveChanges():page==filterTab?filterPage.SaveChanges():page==keyTab?hotkeyPage.SaveChanges():openAiPage.SaveChanges());
        if(page==roleTab) rolePage.LoadRoles(settings.Current.Roles,settings.Current.SelectedRoleName);
        else if(page==filterTab) filterPage.LoadSettings(settings,null,false);
        else if(page==keyTab) hotkeyPage.LoadKey(settings.Current.GameHotkey);
        else if(page==apiTab) openAiPage.LoadSettings(settings,models);
        return true;
    }
    private void Tabs_Deselecting(object? sender, TabControlCancelEventArgs e) => e.Cancel=!ConfirmLeave(e.TabPage);
    private void Settings_Closing(object? sender, FormClosingEventArgs e) => e.Cancel=!ConfirmLeave(tabs.SelectedTab);
}
