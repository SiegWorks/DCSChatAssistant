using DcsChatAssistant.Models;
using DcsChatAssistant.Services;

namespace DcsChatAssistant;

public partial class ChatFilterPage : UserControl
{
    private SettingsService? _settings;
    private List<ChatFilterRule> _rules = ChatFilterRule.Defaults(false);
    private string _baseline = "";
    public ChatFilterPage() { InitializeComponent(); }
    public ChatFilterPage(SettingsService settings, string? playerName, bool system) : this() => LoadSettings(settings, playerName, system);
    internal void LoadSettings(SettingsService settings, string? playerName, bool system, bool privateChat = false)
    {
        _settings = settings;
        _rules = settings.Current.ChatFilters!.Select(r => r.Copy()).ToList();
        listRules.BeginUpdate();
        try { listRules.Items.Clear(); foreach (var rule in _rules) AddRow(rule); }
        finally { listRules.EndUpdate(); }
        _baseline = Snapshot();
        UpdateButtons();
        if (system) SelectRow(0);
        else if (privateChat) SelectRow(1);
        else if (playerName != null)
        {
            int index = _rules.FindIndex(r => !r.IsFixed && string.Equals(r.Name, playerName, StringComparison.OrdinalIgnoreCase));
            if (index >= 0) SelectRow(index);
            else { var match = ChatFilterRule.Match(_rules, playerName, false); var draft = new ChatFilterRule { Name=playerName, Show=match.Show, Translate=match.Translate }; var host=FindForm(); if(host!=null && !host.Visible) { EventHandler? handler=null; handler=(sender,e)=>{ host.Shown-=handler; EditRule(-1,draft); }; host.Shown+=handler; } else EditRule(-1,draft); }
        }
    }
    private string Snapshot() => System.Text.Json.JsonSerializer.Serialize(_rules);
    internal bool IsDirty => Snapshot() != _baseline;
    private int SelectedIndex => listRules.SelectedIndices.Count == 0 ? -1 : listRules.SelectedIndices[0];
    private void AddRow(ChatFilterRule rule) { var item = new ListViewItem(new string[3] { "", "", "" }); UpdateRow(item, rule); listRules.Items.Add(item); }
    private static void UpdateRow(ListViewItem item, ChatFilterRule rule)
    {
        item.Text = rule.IsSystem && UiText.English ? "System" : rule.Name;
        item.SubItems[1].Text = rule.Show ? "☑" : "☐";
        item.SubItems[2].Text = !rule.Show ? "—" : rule.Translate ? "☑" : "☐";
    }
    private void SelectRow(int index) { listRules.Items[index].Selected=true; listRules.Items[index].Focused=true; listRules.Items[index].EnsureVisible(); }
    private void UpdateButtons() { btnEdit.Enabled=SelectedIndex>=0; btnDelete.Enabled=SelectedIndex>=0 && !_rules[SelectedIndex].IsFixed; }
    private void ListRules_SelectedIndexChanged(object? sender, EventArgs e) => UpdateButtons();
    private void ListRules_MouseClick(object? sender, MouseEventArgs e)
    {
        if(e.Button!=MouseButtons.Left || e.Clicks!=1) return;
        var hit=listRules.HitTest(e.Location); if(hit.Item==null || hit.SubItem==null) return;
        int index=hit.Item.Index, column=hit.Item.SubItems.IndexOf(hit.SubItem);
        var rule=_rules[index];
        if(column==1) { rule.Show=!rule.Show; if(!rule.Show) rule.Translate=false; }
        else if(column==2 && rule.Show) rule.Translate=!rule.Translate;
        else return;
        UpdateRow(hit.Item,rule);
    }
    private void ListRules_MouseDoubleClick(object? sender, MouseEventArgs e)
    { var hit=listRules.HitTest(e.Location); if(e.Button==MouseButtons.Left && hit.Item!=null && hit.SubItem==hit.Item.SubItems[0]) Edit_Click(sender,e); }
    private void ListRules_KeyDown(object? sender, KeyEventArgs e)
    { if(e.KeyCode==Keys.Enter && SelectedIndex>=0) { e.SuppressKeyPress=true; Edit_Click(sender,e); } }
    private void New_Click(object? sender, EventArgs e) => EditRule(-1,new ChatFilterRule());
    private void Edit_Click(object? sender, EventArgs e) { int i=SelectedIndex; if(i>=0) EditRule(i,_rules[i]); }
    private void EditRule(int index, ChatFilterRule rule)
    {
        using var dialog=new ChatFilterEditForm(rule, name=>_rules.Where((r,i)=>i!=index && !r.IsFixed).Any(r=>string.Equals(r.Name,name,StringComparison.OrdinalIgnoreCase)));
        if(dialog.ShowDialog(this)!=DialogResult.OK) return;
        var result=dialog.Result;
        if(index<0) { _rules.Add(result); AddRow(result); SelectRow(_rules.Count-1); }
        else { _rules[index]=result; UpdateRow(listRules.Items[index],result); }
    }
    internal bool SaveChanges()
    {
        if(_settings==null) return false;
        _settings.Update(()=>_settings.Current.ChatFilters=_rules.Select(r=>r.Copy()).ToList());
        _baseline=Snapshot(); return true;
    }
    private void Save_Click(object? sender, EventArgs e) => SettingsForm.TrySave(this, SaveChanges);
    private void Delete_Click(object? sender, EventArgs e)
    {
        int i=SelectedIndex; if(i<0 || _rules[i].IsFixed) return;
        if(MessageBox.Show(this,UiText.English?"Delete the selected rule?":"選択した設定を削除しますか？",UiText.English?"Confirm":"確認",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes) return;
        _rules.RemoveAt(i); listRules.Items.RemoveAt(i); SelectRow(Math.Min(i,_rules.Count-1)); UpdateButtons();
    }
}
