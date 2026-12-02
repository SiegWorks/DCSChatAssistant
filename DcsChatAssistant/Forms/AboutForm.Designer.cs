namespace DcsChatAssistant;
partial class AboutForm
{
    private PictureBox iconPicture = null!;
    private Label titleLabel = null!, versionLabel = null!, authorLabel = null!, descriptionLabel = null!;
    private Button closeButton = null!;
    private void InitializeComponent()
    {
        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(AboutForm));
        iconPicture = new PictureBox();
        titleLabel = new Label(); versionLabel = new Label(); authorLabel = new Label(); descriptionLabel = new Label(); closeButton = new Button();
        ((System.ComponentModel.ISupportInitialize)iconPicture).BeginInit();
        SuspendLayout();
        iconPicture.Image = (Image?)resources.GetObject("iconPicture.Image");
        iconPicture.Location = new Point(20, 20); iconPicture.Size = new Size(112, 112); iconPicture.SizeMode = PictureBoxSizeMode.Zoom;
        titleLabel.Text = "DCS Chat Assistant"; titleLabel.Font = new Font("Segoe UI", 16F, FontStyle.Bold); titleLabel.Location = new Point(150, 20); titleLabel.Size = new Size(320, 34);
        versionLabel.Text = "Version"; versionLabel.Location = new Point(152, 60); versionLabel.Size = new Size(310, 24);
        authorLabel.Text = "Copyright © 2026 Sukiyaki"; authorLabel.Location = new Point(152, 90); authorLabel.Size = new Size(310, 24);
        descriptionLabel.Text = "Real-time multilingual chat translation for DCS World."; descriptionLabel.Location = new Point(20, 150); descriptionLabel.Size = new Size(450, 48);
        closeButton.Text = "Close"; closeButton.Location = new Point(370, 210); closeButton.Size = new Size(100, 32); closeButton.DialogResult = DialogResult.OK;
        AcceptButton = closeButton; CancelButton = closeButton;
        ClientSize = new Size(490, 258);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent;
        Icon = (Icon?)resources.GetObject("$this.Icon"); Text = "About DCS Chat Assistant";
        Controls.AddRange(new Control[] { iconPicture, titleLabel, versionLabel, authorLabel, descriptionLabel, closeButton });
        ((System.ComponentModel.ISupportInitialize)iconPicture).EndInit(); AutoScaleDimensions = new SizeF(96F, 96F); AutoScaleMode = AutoScaleMode.Dpi; ResumeLayout(false);
    }
}
