using DcsChatAssistant.Models;
using DcsChatAssistant.Services;
namespace DcsChatAssistant;
public partial class ChatFilterEditForm : Form
{
    private ChatFilterRule _rule = new();
    private Func<string,bool> _duplicate = _=>false;
    internal ChatFilterRule Result => _rule;
    public ChatFilterEditForm() { InitializeComponent(); }
    internal ChatFilterEditForm(ChatFilterRule rule, Func<string,bool> duplicate) : this()
    {
        _rule=rule.Copy(); _duplicate=duplicate; txtName.Text=rule.IsSystem && UiText.English?"System":rule.Name; txtName.ReadOnly=rule.IsFixed;
        chkShow.Checked=rule.Show; chkTranslate.Checked=rule.Show && rule.Translate; chkTranslate.Enabled=rule.Show;
        UiText.Apply(this); Text=UiText.English?"Chat filter":"チャットフィルター";
    }
    private void ShowChanged(object? sender,EventArgs e) { if(!chkShow.Checked) chkTranslate.Checked=false; chkTranslate.Enabled=chkShow.Checked; }
    private void OkClick(object? sender,EventArgs e)
    {
        string name=_rule.IsFixed?_rule.Name:txtName.Text.Trim();
        if(name.Length==0 || (!_rule.IsFixed && _duplicate(name))) { MessageBox.Show(this,name.Length==0?(UiText.English?"Enter a name filter.":"文字列を入力してください。"): (UiText.English?"This filter already exists.":"同じ文字列が登録されています。")); return; }
        _rule.Name=name; _rule.Show=chkShow.Checked; _rule.Translate=chkShow.Checked && chkTranslate.Checked; DialogResult=DialogResult.OK; Close();
    }
}
