namespace DcsChatAssistant;

partial class HiddenSettingsForm
{
    private CheckBox chkChatSupplement = null!;
    private Button btnSave = null!;
    private Button btnClose = null!;

    private void InitializeComponent()
    {
        chkChatSupplement = new CheckBox();
        btnSave = new Button();
        btnClose = new Button();
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(320, 115);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        Text = "裏設定";
        chkChatSupplement.Name = "chkChatSupplement";
        chkChatSupplement.Text = "チャット補足";
        chkChatSupplement.AutoSize = true;
        chkChatSupplement.Location = new Point(16, 20);
        chkChatSupplement.TabIndex = 0;
        btnSave.Name = "btnSave";
        btnSave.Text = "Save";
        btnSave.Location = new Point(140, 70);
        btnSave.Size = new Size(80, 30);
        btnSave.TabIndex = 1;
        btnSave.Click += Save_Click;
        btnClose.Name = "btnClose";
        btnClose.Text = "Close";
        btnClose.Location = new Point(228, 70);
        btnClose.Size = new Size(80, 30);
        btnClose.TabIndex = 2;
        btnClose.Click += Close_Click;
        btnClose.DialogResult = DialogResult.Cancel;
        CancelButton = btnClose;
        Controls.AddRange(new Control[] { chkChatSupplement, btnSave, btnClose });
        ResumeLayout(false);
        PerformLayout();
    }
}
