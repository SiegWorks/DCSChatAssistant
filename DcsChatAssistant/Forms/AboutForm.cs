namespace DcsChatAssistant;
public partial class AboutForm : Form
{
    public AboutForm()
    {
        InitializeComponent();
        versionLabel.Text = "Version " + typeof(AboutForm).Assembly.GetName().Version?.ToString(3);
    }
}
