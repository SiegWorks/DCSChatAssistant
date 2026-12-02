namespace DcsChatAssistant;
partial class ChatFilterEditForm
{
    private Label lblName=null!;
    private TextBox txtName=null!;
    private CheckBox chkShow=null!, chkTranslate=null!;
    private Button btnOk=null!, btnCancel=null!;
    private void InitializeComponent()
    {
        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(ChatFilterEditForm));
        Icon = (Icon?)resources.GetObject("$this.Icon");
        lblName=new Label(); txtName=new TextBox(); chkShow=new CheckBox(); chkTranslate=new CheckBox(); btnOk=new Button(); btnCancel=new Button();
        SuspendLayout(); ClientSize=new Size(460,170); FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false; StartPosition=FormStartPosition.CenterParent; ShowInTaskbar=false;
        lblName.Text="プレイヤー名に含む文字列"; lblName.Location=new Point(12,12); lblName.Size=new Size(436,24);
        txtName.Location=new Point(12,40); txtName.Size=new Size(436,25); txtName.TabIndex=0;
        chkShow.Text="表示する"; chkShow.Location=new Point(12,78); chkShow.Size=new Size(150,25); chkShow.TabIndex=1; chkShow.CheckedChanged+=ShowChanged;
        chkTranslate.Text="翻訳する"; chkTranslate.Location=new Point(170,78); chkTranslate.Size=new Size(150,25); chkTranslate.TabIndex=2;
        btnOk.Text="OK"; btnOk.Location=new Point(240,126); btnOk.Size=new Size(100,32); btnOk.TabIndex=3; btnOk.Click+=OkClick;
        btnCancel.Text="キャンセル"; btnCancel.Location=new Point(348,126); btnCancel.Size=new Size(100,32); btnCancel.TabIndex=4; btnCancel.DialogResult=DialogResult.Cancel;
        AcceptButton=btnOk; CancelButton=btnCancel; Controls.AddRange(new Control[]{lblName,txtName,chkShow,chkTranslate,btnOk,btnCancel}); AutoScaleDimensions = new SizeF(96F, 96F); AutoScaleMode = AutoScaleMode.Dpi; ResumeLayout(false); PerformLayout();
    }
}
