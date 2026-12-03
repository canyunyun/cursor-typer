namespace CursorTyper;

internal sealed class CompactForm : Form
{
    private readonly Label _titleLabel;
    private readonly Label _statusLabel;
    private readonly ProgressBar _progressBar;
    private readonly Button _pauseButton;
    private readonly Button _stopButton;

    internal event EventHandler? PauseRequested;
    internal event EventHandler? StopRequested;
    internal event EventHandler? ExpandRequested;

    internal CompactForm()
    {
        Text = "光标输入助手";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size(520, 106);
        BackColor = Color.FromArgb(24, 34, 50);
        Padding = new Padding(14, 10, 12, 10);
        DoubleBuffered = true;
        Icon = AppAssets.CreateIcon();

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230F));

        var details = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = new Padding(0),
        };
        details.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        details.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        details.RowStyles.Add(new RowStyle(SizeType.Absolute, 18F));

        _titleLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = "光标输入助手",
            ForeColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
        };
        _statusLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = "准备就绪",
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Microsoft YaHei UI", 8.7F),
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft,
        };
        _progressBar = new ProgressBar
        {
            Dock = DockStyle.Fill,
            Minimum = 0,
            Maximum = 100,
            Value = 0,
            Margin = new Padding(0, 2, 8, 2),
        };
        details.Controls.Add(_titleLabel, 0, 0);
        details.Controls.Add(_statusLabel, 0, 1);
        details.Controls.Add(_progressBar, 0, 2);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 8, 0, 0),
            Margin = new Padding(0),
        };

        _pauseButton = CreateButton("暂停", 68);
        _pauseButton.Click += (_, _) => PauseRequested?.Invoke(this, EventArgs.Empty);
        _stopButton = CreateButton("停止", 68);
        _stopButton.Click += (_, _) => StopRequested?.Invoke(this, EventArgs.Empty);
        var expandButton = CreateButton("展开", 68);
        expandButton.Click += (_, _) => ExpandRequested?.Invoke(this, EventArgs.Empty);
        expandButton.ForeColor = Color.FromArgb(191, 219, 254);

        buttons.Controls.Add(_stopButton);
        buttons.Controls.Add(_pauseButton);
        buttons.Controls.Add(expandButton);

        layout.Controls.Add(details, 0, 0);
        layout.Controls.Add(buttons, 1, 0);
        Controls.Add(layout);

        WireDrag(this);
        WireDrag(details);
        WireDrag(_titleLabel);
        WireDrag(_statusLabel);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= NativeMethods.WsExNoactivate | NativeMethods.WsExToolwindow;
            return parameters;
        }
    }

    internal void ShowNearCursor()
    {
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(area.Right - Width - 18, area.Top + 18);
        if (!Visible)
        {
            Show();
        }

        BringToFront();
    }

    internal void UpdateRunState(TypingState state, string status, int progress)
    {
        _titleLabel.Text = state switch
        {
            TypingState.CountingDown => "准备输入",
            TypingState.Typing => "正在输入",
            TypingState.Paused => "输入已暂停",
            TypingState.Completed => "输入完成",
            TypingState.Error => "输入未开始",
            _ => "光标输入助手",
        };

        _statusLabel.Text = status;
        _progressBar.Value = Math.Clamp(progress, _progressBar.Minimum, _progressBar.Maximum);
        _pauseButton.Enabled = state is TypingState.Typing or TypingState.Paused;
        _pauseButton.Text = state == TypingState.Paused ? "继续" : "暂停";
        _stopButton.Enabled = state is TypingState.CountingDown or TypingState.Typing or TypingState.Paused;
        _statusLabel.ForeColor = state switch
        {
            TypingState.Paused => Color.FromArgb(253, 230, 138),
            TypingState.Completed => Color.FromArgb(187, 247, 208),
            TypingState.Error => Color.FromArgb(254, 202, 202),
            _ => Color.FromArgb(203, 213, 225),
        };
    }

    private static Button CreateButton(string text, int width)
    {
        var button = new Button
        {
            Width = width,
            Height = 31,
            Text = text,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(45, 58, 78),
            ForeColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 8.5F),
            Margin = new Padding(6, 0, 0, 0),
            Cursor = Cursors.Hand,
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(71, 85, 105);
        return button;
    }

    private void WireDrag(Control control)
    {
        control.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            NativeMethods.ReleaseCapture();
            NativeMethods.SendMessage(
                Handle,
                NativeMethods.WmNclbuttondown,
                (IntPtr)NativeMethods.HtCaption,
                IntPtr.Zero);
        };
        control.DoubleClick += (_, _) => ExpandRequested?.Invoke(this, EventArgs.Empty);
    }
}
