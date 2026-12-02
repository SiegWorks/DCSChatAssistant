namespace DcsChatAssistant;
partial class ChatFilterPage
{
    private ListView listRules = null!;
    private ColumnHeader colName = null!, colShow = null!, colTranslate = null!;
    private Button btnNew = null!, btnEdit = null!, btnDelete = null!, btnSave = null!;
    private void InitializeComponent()
    {
        listRules = new ListView(); colName = new ColumnHeader(); colShow = new ColumnHeader(); colTranslate = new ColumnHeader();
        btnNew = new Button(); btnEdit = new Button(); btnDelete = new Button(); btnSave = new Button();
        SuspendLayout();
        Size = new Size(900,650);
        listRules.Name="listRules"; listRules.Location=new Point(12,12); listRules.Size=new Size(876,582); listRules.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
        colName.Text="プレイヤー名に含む文字列"; colName.Width=590;
        colShow.Text="表示"; colShow.Width=120; colShow.TextAlign=HorizontalAlignment.Center;
        colTranslate.Text="翻訳"; colTranslate.Width=120; colTranslate.TextAlign=HorizontalAlignment.Center;
        listRules.Columns.AddRange(new ColumnHeader[]{colName,colShow,colTranslate}); listRules.View=View.Details; listRules.FullRowSelect=true; listRules.MultiSelect=false; listRules.HideSelection=false; listRules.GridLines=true;
        listRules.SelectedIndexChanged+=ListRules_SelectedIndexChanged; listRules.MouseClick+=ListRules_MouseClick; listRules.MouseDoubleClick+=ListRules_MouseDoubleClick; listRules.KeyDown+=ListRules_KeyDown;
        btnNew.Name="btnNew"; btnNew.Text="追加"; btnNew.Location=new Point(12,606); btnNew.Size=new Size(100,32); btnNew.Anchor=AnchorStyles.Bottom|AnchorStyles.Left; btnNew.Click+=New_Click;
        btnEdit.Name="btnEdit"; btnEdit.Text="編集"; btnEdit.Location=new Point(120,606); btnEdit.Size=new Size(100,32); btnEdit.Anchor=AnchorStyles.Bottom|AnchorStyles.Left; btnEdit.Enabled=false; btnEdit.Click+=Edit_Click;
        btnDelete.Name="btnDelete"; btnDelete.Text="削除"; btnDelete.Location=new Point(228,606); btnDelete.Size=new Size(100,32); btnDelete.Anchor=AnchorStyles.Bottom|AnchorStyles.Left; btnDelete.Enabled=false; btnDelete.Click+=Delete_Click;
        btnSave.Name="btnSave"; btnSave.Text="保存"; btnSave.Location=new Point(778,606); btnSave.Size=new Size(110,32); btnSave.Anchor=AnchorStyles.Bottom|AnchorStyles.Right; btnSave.Click+=Save_Click;
        listRules.TabIndex=0; btnNew.TabIndex=1; btnEdit.TabIndex=2; btnDelete.TabIndex=3; btnSave.TabIndex=4;
        Controls.AddRange(new Control[]{listRules,btnNew,btnEdit,btnDelete,btnSave}); AutoScaleDimensions = new SizeF(96F, 96F); AutoScaleMode = AutoScaleMode.Dpi; ResumeLayout(false);
    }
}
