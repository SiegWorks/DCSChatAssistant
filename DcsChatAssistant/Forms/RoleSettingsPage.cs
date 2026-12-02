using DcsChatAssistant.Services;
using DcsChatAssistant.Models;

namespace DcsChatAssistant;

public partial class RoleSettingsPage : UserControl
{
    internal Action? EmbeddedSave;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public List<TranslationRole> Roles { get; private set; } = new();
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string SelectedRoleName { get; private set; } = "";
    private int _selectedIndex = -1;
    private bool _newItem;
    private bool _refreshing;

    public RoleSettingsPage() : this(new List<TranslationRole> { TranslationRole.Standard("en") }, TranslationRole.StandardName) { }
    public RoleSettingsPage(List<TranslationRole> roles, string selectedRoleName)
    {
        InitializeComponent(); LoadRoles(roles, selectedRoleName);
    }
    internal void LoadRoles(List<TranslationRole> roles, string selectedRoleName)
    {
        Roles = roles.Select(Clone).ToList(); SelectedRoleName = selectedRoleName; _newItem=false; _selectedIndex=-1;
        RefreshList();
        int selected = Roles.FindIndex(r => r.Name == selectedRoleName); _refreshing=true; lstRoles.SelectedIndex = selected >= 0 ? selected : (Roles.Count > 0 ? 0 : -1); _refreshing=false; _selectedIndex=lstRoles.SelectedIndex; LoadEditor(); _baseline = Snapshot();
    }
    private static TranslationRole Clone(TranslationRole r) => new() { Name = r.Name, Instructions = r.Instructions };
    private void RefreshList() { _refreshing=true; try { lstRoles.Items.Clear(); foreach (var role in Roles) lstRoles.Items.Add(role.Name); } finally { _refreshing=false; } }
    private void LstRoles_SelectedIndexChanged(object? sender, EventArgs e) { if (_refreshing) return; if (_newItem || EditorDirty) { var target=lstRoles.SelectedIndex; if (!SaveEditor(true)) { _refreshing=true; lstRoles.SelectedIndex=_selectedIndex; _refreshing=false; return; } _refreshing=true; lstRoles.SelectedIndex=target; _refreshing=false; } _selectedIndex = lstRoles.SelectedIndex; _newItem = false; LoadEditor(); }
    private bool IsStandardSelected => !_newItem && _selectedIndex >= 0 && _selectedIndex < Roles.Count && Roles[_selectedIndex].Name == TranslationRole.StandardName;
    private void LoadEditor()
    {
        btnDelete.Enabled = _selectedIndex >= 0 && !IsStandardSelected;
        if (_selectedIndex < 0 || _selectedIndex >= Roles.Count) { txtName.Clear(); txtInstructions.Clear(); return; }
        var r = Roles[_selectedIndex]; txtName.Text = r.Name; txtInstructions.Text = r.Instructions;
    }
    private bool SaveEditor(bool showMessage)
    {
        string name = txtName.Text.Trim();
        if (name.Length == 0) { if (showMessage) MessageBox.Show(this, (UiText.English?"Enter a role name.":"ロール名を入力してください。")); return false; }
        bool copyStandard = IsStandardSelected;
        if (copyStandard && string.Equals(name, TranslationRole.StandardName, StringComparison.OrdinalIgnoreCase))
        {
            if (!EditorDirty) return true;
            if (showMessage) MessageBox.Show(this, "Standard Translation cannot be overwritten. Please enter a different name to save your custom translation role.");
            return false;
        }
        if (Roles.Where((_, i) => i != _selectedIndex).Any(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase))) { if (showMessage) MessageBox.Show(this, (UiText.English?"A role with this name already exists.":"同じ名前のロールが既にあります。")); return false; }
        var item = new TranslationRole { Name = name, Instructions = txtInstructions.Text.Trim() };
        _refreshing=true;
        try {
            if (_newItem || copyStandard) { Roles.Add(item); lstRoles.Items.Add(item.Name); _selectedIndex = Roles.Count - 1; _newItem = false; }
            else if (_selectedIndex >= 0 && _selectedIndex < Roles.Count) { Roles[_selectedIndex] = item; if(!Equals(lstRoles.Items[_selectedIndex],item.Name)) lstRoles.Items[_selectedIndex]=item.Name; }
            else return false;
            lstRoles.SelectedIndex = _selectedIndex;
        } finally { _refreshing=false; }
        LoadEditor(); return true;
    }
    private void BtnNew_Click(object? sender, EventArgs e)
    {
        if ((_newItem || EditorDirty) && !SaveEditor(true)) return;
        _refreshing=true; lstRoles.ClearSelected(); _refreshing=false; _newItem = true; _selectedIndex = -1; txtName.Text = (UiText.English?"New role":"新しいロール"); txtInstructions.Clear(); btnDelete.Enabled = false; txtName.Focus();
    }
    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (_selectedIndex < 0 || _selectedIndex >= Roles.Count) return;
        if (IsStandardSelected) return;
        if (Roles.Count == 1) { MessageBox.Show(this, (UiText.English?"At least one role is required.":"最低1つのロールが必要です。")); return; }
        if (MessageBox.Show(this, UiText.English ? $"Delete {Roles[_selectedIndex].Name}?" : $"「{Roles[_selectedIndex].Name}」を削除しますか？", (UiText.English?"Confirm":"確認"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        _refreshing=true; Roles.RemoveAt(_selectedIndex); lstRoles.Items.RemoveAt(_selectedIndex); _selectedIndex = Math.Min(_selectedIndex, Roles.Count - 1); lstRoles.SelectedIndex = _selectedIndex; _refreshing=false; LoadEditor();
    }
    internal bool IsDirty => _newItem || SelectedRoleName != (_selectedIndex >= 0 ? txtName.Text.Trim() : "") || EditorDirty || Snapshot() != _baseline;
    private string _baseline = "";
    private string Snapshot() => System.Text.Json.JsonSerializer.Serialize(Roles);
    private bool EditorDirty => _selectedIndex >= 0 && _selectedIndex < Roles.Count && (txtName.Text != Roles[_selectedIndex].Name || txtInstructions.Text != Roles[_selectedIndex].Instructions);
    internal bool SaveChanges()
    {
        if (!SaveEditor(true)) return false;
        var oldName=SelectedRoleName; SelectedRoleName = Roles[_selectedIndex].Name;
        try { EmbeddedSave?.Invoke(); } catch { SelectedRoleName=oldName; throw; } _baseline = Snapshot(); return true;
    }
    private void BtnSave_Click(object? sender, EventArgs e) { SettingsForm.TrySave(this, SaveChanges); }
}
