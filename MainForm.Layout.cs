namespace CursorTyper;

internal sealed partial class MainForm
{
    private TextBox _inputText = null!;
    private Label _countLabel = null!;
    private Label _statusLabel = null!;
    private ProgressBar _progressBar = null!;
    private NumericUpDown _intervalInput = null!;
    private NumericUpDown _jitterInput = null!;
    private NumericUpDown _linePauseInput = null!;
    private NumericUpDown _countdownInput = null!;
    private ComboBox _newlineModeInput = null!;
    private Button _startButton = null!;
    private Button _pauseButton = null!;
    private Button _stopButton = null!;
    private Button _clipboardButton = null!;
    private Button _clearButton = null!;
    private GroupBox _settingsGroup = null!;

    private void InitializeUi()
    {
        SuspendLayout();

        Text = "光标输入助手";
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size(900, 760);
        MinimumSize = new Size(820, 700);
        BackColor = Color.FromArgb(243, 246, 249);
        Font = new Font("Microsoft YaHei UI", 9F);
        Icon = AppAssets.CreateIcon();
        ShowInTaskbar = true;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = BackColor,
            Padding = new Padding(16, 14, 16, 12),
            ColumnCount = 1,
            RowCount = 6,
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 96F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 138F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
        Controls.Add(root);

        root.Controls.Add(CreateHeader(), 0, 0);
        root.Controls.Add(CreateInputToolbar(), 0, 1);
        root.Controls.Add(CreateInputArea(), 0, 2);
        root.Controls.Add(CreateSettingsArea(), 0, 3);
        root.Controls.Add(CreateStatusArea(), 0, 4);
        root.Controls.Add(CreateActionArea(), 0, 5);

        ResumeLayout(performLayout: true);
    }

    private Control CreateHeader()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, 10),
            Padding = new Padding(18, 8, 18, 8),
        };

        var title = new Label
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            Text = "光标输入助手",
            Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold),
            ForeColor = Color.FromArgb(23, 37, 58),
            Margin = new Padding(0, 0, 0, 2),
        };

        var subtitle = new Label
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            Text = "把文字逐个发送到当前光标 · 不自动提交",
            Font = new Font("Microsoft YaHei UI", 9F),
            ForeColor = Color.FromArgb(100, 116, 139),
            Margin = new Padding(2, 0, 0, 0),
        };

        var badge = new Label
        {
            AutoSize = true,
            Anchor = AnchorStyles.Right,
            Text = "Unicode · 前台输入",
            ForeColor = Color.FromArgb(37, 99, 235),
            BackColor = Color.FromArgb(239, 246, 255),
            Padding = new Padding(10, 6, 10, 6),
        };

        var textStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0),
        };
        textStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        textStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        textStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        textStack.Controls.Add(title, 0, 0);
        textStack.Controls.Add(subtitle, 0, 1);

        var headerLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
        };
        headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        headerLayout.Controls.Add(textStack, 0, 0);
        headerLayout.Controls.Add(badge, 1, 0);
        panel.Controls.Add(headerLayout);
        return panel;
    }

    private Control CreateInputToolbar()
    {
        var toolbar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
        };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
        };

        _clipboardButton = CreateToolbarButton("从剪贴板读取");
        _clipboardButton.Click += (_, _) => ReadClipboard();

        _clearButton = CreateToolbarButton("清空");
        _clearButton.Click += (_, _) => _inputText.Clear();

        actions.Controls.Add(_clipboardButton);
        actions.Controls.Add(_clearButton);

        _countLabel = new Label
        {
            AutoSize = true,
            Anchor = AnchorStyles.Right,
            Margin = new Padding(8, 11, 4, 0),
            Text = "0 个字符",
            ForeColor = Color.FromArgb(100, 116, 139),
        };

        toolbar.Controls.Add(actions, 0, 0);
        toolbar.Controls.Add(_countLabel, 1, 0);
        return toolbar;
    }

    private Control CreateInputArea()
    {
        var frame = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(203, 213, 225),
            Padding = new Padding(1),
            Margin = new Padding(0, 0, 0, 10),
        };

        _inputText = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            AcceptsReturn = true,
            AcceptsTab = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(30, 41, 59),
            Font = new Font("Microsoft YaHei UI", 11.5F),
            PlaceholderText = "在这里粘贴要输入的文字，然后按“开始输入”。",
            Margin = new Padding(0),
        };
        _inputText.TextChanged += (_, _) => UpdateCharacterCount();

        frame.Controls.Add(_inputText);
        return frame;
    }

    private Control CreateSettingsArea()
    {
        _settingsGroup = new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = " 输入设置 ",
            ForeColor = Color.FromArgb(51, 65, 85),
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(10, 8, 10, 8),
            Margin = new Padding(0, 0, 0, 10),
        };

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 6,
            RowCount = 2,
            Padding = new Padding(2, 4, 2, 0),
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 17F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22F));
        for (var row = 0; row < 2; row++)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        }

        _intervalInput = CreateNumericInput(1, 1000);
        _jitterInput = CreateNumericInput(0, 100);
        _linePauseInput = CreateNumericInput(0, 2000);
        _countdownInput = CreateNumericInput(1, 10);

        _newlineModeInput = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Margin = new Padding(5, 7, 5, 7),
        };
        _newlineModeInput.Items.Add(new NewlineOption("发送 Enter", NewlineMode.Enter));
        _newlineModeInput.Items.Add(new NewlineOption("发送 Shift+Enter", NewlineMode.ShiftEnter));
        _newlineModeInput.Items.Add(new NewlineOption("换行替换为空格", NewlineMode.Space));

        AddSettingLabel(grid, "字符间隔 (ms)", 0, 0);
        grid.Controls.Add(_intervalInput, 1, 0);
        AddSettingLabel(grid, "随机浮动 (%)", 2, 0);
        grid.Controls.Add(_jitterInput, 3, 0);
        AddSettingLabel(grid, "换行停顿 (ms)", 4, 0);
        grid.Controls.Add(_linePauseInput, 5, 0);

        AddSettingLabel(grid, "倒计时 (秒)", 0, 1);
        grid.Controls.Add(_countdownInput, 1, 1);
        AddSettingLabel(grid, "换行方式", 2, 1);
        grid.Controls.Add(_newlineModeInput, 3, 1);

        _intervalInput.ValueChanged += (_, _) => UpdateNumericSetting(
            value => _settings.IntervalMs = value,
            _intervalInput);
        _jitterInput.ValueChanged += (_, _) => UpdateNumericSetting(
            value => _settings.JitterPercent = value,
            _jitterInput);
        _linePauseInput.ValueChanged += (_, _) => UpdateNumericSetting(
            value => _settings.LinePauseMs = value,
            _linePauseInput);
        _countdownInput.ValueChanged += (_, _) => UpdateNumericSetting(
            value => _settings.CountdownSeconds = value,
            _countdownInput);
        _newlineModeInput.SelectedIndexChanged += (_, _) => UpdateNewlineSetting();

        _settingsGroup.Controls.Add(grid);
        return _settingsGroup;
    }

    private Control CreateStatusArea()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, 8),
            Padding = new Padding(12, 8, 12, 8),
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68F));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));

        _statusLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = "准备就绪",
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(71, 85, 105),
            AutoEllipsis = true,
        };

        _progressBar = new ProgressBar
        {
            Dock = DockStyle.Fill,
            Minimum = 0,
            Maximum = 100,
            Value = 0,
            Margin = new Padding(8, 7, 0, 7),
        };

        panel.Controls.Add(_statusLabel, 0, 0);
        panel.Controls.Add(_progressBar, 1, 0);
        return panel;
    }

    private Control CreateActionArea()
    {
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0, 8, 0, 0),
        };

        _startButton = CreatePrimaryButton("开始输入", 126);
        _startButton.Click += async (_, _) => await StartFromButtonAsync();

        _pauseButton = CreateSecondaryButton("暂停", 104);
        _pauseButton.Click += (_, _) => TogglePause();

        _stopButton = CreateSecondaryButton("停止", 104);
        _stopButton.Click += (_, _) => _engine.Stop();

        actions.Controls.Add(_startButton);
        actions.Controls.Add(_pauseButton);
        actions.Controls.Add(_stopButton);
        return actions;
    }

    private static Button CreateToolbarButton(string text)
    {
        return new Button
        {
            AutoSize = true,
            Height = 31,
            Text = text,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(51, 65, 85),
            Margin = new Padding(0, 1, 8, 1),
            Padding = new Padding(10, 0, 10, 0),
            Cursor = Cursors.Hand,
        };
    }

    private static Button CreatePrimaryButton(string text, int width)
    {
        var button = new Button
        {
            Width = width,
            Height = 40,
            Text = text,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(37, 99, 235),
            ForeColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold),
            Margin = new Padding(8, 0, 0, 0),
            Cursor = Cursors.Hand,
            Enabled = false,
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private static Button CreateSecondaryButton(string text, int width)
    {
        var button = new Button
        {
            Width = width,
            Height = 40,
            Text = text,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(51, 65, 85),
            Margin = new Padding(8, 0, 0, 0),
            Cursor = Cursors.Hand,
            Enabled = false,
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        return button;
    }

    private static NumericUpDown CreateNumericInput(int minimum, int maximum)
    {
        return new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = minimum,
            Maximum = maximum,
            TextAlign = HorizontalAlignment.Center,
            Margin = new Padding(5, 7, 5, 7),
        };
    }

    private static void AddSettingLabel(TableLayoutPanel grid, string text, int column, int row)
    {
        grid.Controls.Add(
            new Label
            {
                Dock = DockStyle.Fill,
                Text = text,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(71, 85, 105),
                Margin = new Padding(4, 0, 2, 0),
            },
            column,
            row);
    }

    private sealed record NewlineOption(string Text, NewlineMode Value)
    {
        public override string ToString() => Text;
    }
}
