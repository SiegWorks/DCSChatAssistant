namespace DcsChatAssistant;

partial class RoleSettingsPage
{
    private System.ComponentModel.IContainer? components = null;
    private ListBox lstRoles = null!;
        private TextBox txtName = null!, txtInstructions = null!;
    private Button btnNew = null!, btnDelete = null!, btnSave = null!;
    private Label lblSelected = null!;
    protected override void Dispose(bool disposing) { if (disposing) components?.Dispose();
        base.Dispose(disposing); }
    private Label label5 = null!;
    private Label label6 = null!;
    private Label label9 = null!;

    private void InitializeComponent()
    {
        SuspendLayout();
        components = new System.ComponentModel.Container();
        label5 = new Label();
        label5.Text = "ロール名";
        label6 = new Label();
        label6.Text = "翻訳指示";
        label9 = new Label();
        label9.Text = "ロール設定";
        label9.TextAlign = ContentAlignment.MiddleLeft;
 lstRoles = new ListBox();
        txtName = new TextBox();
        txtInstructions = new TextBox();
        btnNew = new Button();
        btnDelete = new Button();
        btnSave = new Button();
        lblSelected = new Label();
        lblSelected.Text = "登録済みロール";
        lblSelected.TextAlign = ContentAlignment.MiddleLeft;
        lstRoles.SelectedIndexChanged += LstRoles_SelectedIndexChanged;
        btnNew.Text = "新規";
        btnNew.Click += BtnNew_Click;
        btnDelete.Text = "削除";
        btnDelete.Click += BtnDelete_Click;
        txtInstructions.Multiline = true;
        txtInstructions.ScrollBars = ScrollBars.Vertical;
        btnSave.Text = "保存";
        btnSave.Click += BtnSave_Click;
        Size = new Size(884, 641);
        lblSelected.Name = "lblSelected";
        lblSelected.Location = new Point(12, 12);
        lblSelected.Size = new Size(180, 25);
        lblSelected.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        lblSelected.TabIndex = 0;
        Controls.Add(lblSelected);
        lstRoles.Name = "lstRoles";
        lstRoles.Location = new Point(12, 42);
        lstRoles.Size = new Size(180, 545);
        lstRoles.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
        lstRoles.TabIndex = 1;
        Controls.Add(lstRoles);
        btnNew.Name = "btnNew";
        btnNew.Location = new Point(12, 599);
        btnNew.Size = new Size(85, 30);
        btnNew.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnNew.TabIndex = 2;
        Controls.Add(btnNew);
        btnDelete.Name = "btnDelete";
        btnDelete.Location = new Point(103, 599);
        btnDelete.Size = new Size(89, 30);
        btnDelete.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnDelete.TabIndex = 3;
        Controls.Add(btnDelete);
        label9.Name = "label9";
        label9.Location = new Point(206, 12);
        label9.Size = new Size(666, 25);
        label9.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        label9.TabIndex = 4;
        Controls.Add(label9);
        label5.Name = "label5";
        label5.Location = new Point(206, 42);
        label5.Size = new Size(666, 23);
        label5.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        label5.TabIndex = 5;
        Controls.Add(label5);
        txtName.Name = "txtName";
        txtName.Location = new Point(206, 68);
        txtName.Size = new Size(666, 25);
        txtName.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        txtName.TabIndex = 6;
        Controls.Add(txtName);
        label6.Name = "label6";
        label6.Location = new Point(206, 101);
        label6.Size = new Size(666, 23);
        label6.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        label6.TabIndex = 7;
        Controls.Add(label6);
        txtInstructions.Name = "txtInstructions";
        txtInstructions.Location = new Point(206, 127);
        txtInstructions.Size = new Size(666, 460);
        txtInstructions.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        txtInstructions.TabIndex = 8;
        Controls.Add(txtInstructions);
        btnSave.Name = "btnSave";
        btnSave.Location = new Point(752, 599);
        btnSave.Size = new Size(120, 30);
        btnSave.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnSave.TabIndex = 13;
        Controls.Add(btnSave);
        Text = "翻訳ロール管理";




        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ResumeLayout(false);
    }
}
