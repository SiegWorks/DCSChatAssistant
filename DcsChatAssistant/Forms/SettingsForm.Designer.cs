namespace DcsChatAssistant;
partial class SettingsForm
{
    private RoleSettingsPage rolePage = null!;
    private ChatFilterPage filterPage = null!;
    private HotkeyPage hotkeyPage = null!;
    private OpenAiSettingsPage openAiPage = null!;
    private TabControl tabs = null!;
    private TabPage roleTab = null!, filterTab = null!, keyTab = null!, apiTab = null!;
    private Button closeButton = null!;
    private void InitializeComponent()
    {
        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(SettingsForm));
        Icon = (Icon?)resources.GetObject("$this.Icon");
        tabs = new TabControl(); roleTab = new TabPage(); filterTab = new TabPage(); keyTab = new TabPage(); apiTab = new TabPage();
        closeButton = new Button();
        rolePage = new RoleSettingsPage();
        filterPage = new ChatFilterPage();
        hotkeyPage = new HotkeyPage();
        openAiPage = new OpenAiSettingsPage();
        SuspendLayout();
        ClientSize = new Size(934,754);
        tabs.SuspendLayout();
        tabs.Location = new Point(12,12); tabs.Size = new Size(910,690); tabs.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        roleTab.Text="Translation Role"; filterTab.Text="Chat Filter"; keyTab.Text="Hotkey"; apiTab.Text="OpenAI";
        tabs.TabPages.AddRange(new TabPage[]{apiTab,roleTab,filterTab,keyTab});
        closeButton.Text="Close"; closeButton.Location=new Point(812,710); closeButton.Size=new Size(110,32); closeButton.Anchor=AnchorStyles.Bottom|AnchorStyles.Right; closeButton.Click+=Close_Click;
        rolePage.Dock = DockStyle.Fill; roleTab.Controls.Add(rolePage);
        filterPage.Dock = DockStyle.Fill; filterTab.Controls.Add(filterPage);
        hotkeyPage.Dock = DockStyle.Fill; keyTab.Controls.Add(hotkeyPage);
        openAiPage.Dock = DockStyle.Fill; apiTab.Controls.Add(openAiPage);
        Controls.Add(tabs); Controls.Add(closeButton); tabs.ResumeLayout(false); MinimumSize=new Size(950,790); Text="Settings"; StartPosition=FormStartPosition.CenterParent; AutoScaleDimensions = new SizeF(96F, 96F); AutoScaleMode = AutoScaleMode.Dpi; ResumeLayout(false);
    }
}
