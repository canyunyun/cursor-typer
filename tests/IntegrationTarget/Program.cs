namespace IntegrationTarget;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new TargetForm());
    }
}

internal sealed class TargetForm : Form
{
    private static readonly string OutputPath =
        Path.Combine(Path.GetTempPath(), "cursortyper-e2e.txt");

    private readonly TextBox _textBox;
    private readonly System.Windows.Forms.Timer _saveTimer;

    internal TargetForm()
    {
        Text = "光标输入测试目标";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(760, 420);
        BackColor = Color.FromArgb(248, 250, 252);

        var label = new Label
        {
            Dock = DockStyle.Top,
            Height = 42,
            Text = "等待模拟输入",
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0),
            ForeColor = Color.FromArgb(51, 65, 85),
        };

        _textBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            AcceptsReturn = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Microsoft YaHei UI", 11F),
            Margin = new Padding(12),
        };

        var frame = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            BackColor = Color.White,
        };
        frame.Controls.Add(_textBox);
        Controls.Add(frame);
        Controls.Add(label);

        File.Delete(OutputPath);
        _saveTimer = new System.Windows.Forms.Timer { Interval = 300 };
        _saveTimer.Tick += (_, _) =>
        {
            _saveTimer.Stop();
            File.WriteAllText(OutputPath, _textBox.Text);
        };
        _textBox.TextChanged += (_, _) =>
        {
            _saveTimer.Stop();
            _saveTimer.Start();
        };

        Shown += (_, _) => _textBox.Focus();
        FormClosing += (_, _) => File.WriteAllText(OutputPath, _textBox.Text);
    }
}
