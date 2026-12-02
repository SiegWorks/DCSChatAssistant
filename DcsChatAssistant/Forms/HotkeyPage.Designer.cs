namespace DcsChatAssistant;
partial class HotkeyPage
{
    private TextBox keyBox = null!;
    private Label label = null!;
    private Button reset = null!, ok = null!;
    private void InitializeComponent()
    {
        SuspendLayout();
        keyBox = new TextBox();
        label = new Label();
        reset = new Button();
        ok = new Button();
        Size = new Size(900, 650);
        label.Text = "入力欄でショートカットキーを押してください。"; label.Location = new Point(12,12); label.Size = new Size(390,28); label.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        keyBox.Name = "keyBox"; keyBox.Location = new Point(12,44); keyBox.Size = new Size(390,28); keyBox.Anchor = AnchorStyles.Top | AnchorStyles.Left; keyBox.ReadOnly = true; keyBox.KeyDown += Capture;
        reset.Text = "初期値"; reset.Location = new Point(12,88); reset.Anchor = AnchorStyles.Top | AnchorStyles.Left; reset.Size = new Size(100,30); reset.Click += ResetKey;
        ok.Text = "保存"; ok.Location = new Point(302,88); ok.Anchor = AnchorStyles.Top | AnchorStyles.Left; ok.Size = new Size(100,30); ok.Click += SaveKey;
        Controls.AddRange(new Control[] {label,keyBox,reset,ok});
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ResumeLayout(false);
    }
}
