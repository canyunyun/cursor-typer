using System.Media;

namespace CursorTyper;

internal sealed partial class MainForm : Form
{
    private readonly TypingEngine _engine = new();
    private AppSettings _settings;
    private CompactForm? _compactForm;
    private NotifyIcon? _trayIcon;
    private ToolStripMenuItem? _trayPauseItem;
    private ToolStripMenuItem? _trayStopItem;
    private bool _allowExit;
    private bool _trayHintShown;
    private bool _suppressSettingEvents;
    private string? _startupStatus;
    private int _lastProgress;

    internal MainForm()
    {
        _settings = SettingsStore.Load(out var settingsWarning);
        _startupStatus = settingsWarning;

        InitializeUi();
        ApplySettingsToControls();
        WireEngineEvents();
        CreateTrayIcon();

        FormClosing += MainForm_FormClosing;
        Shown += (_, _) =>
        {
            BeginInvoke(() => FitWindowToWorkingArea());
            if (!string.IsNullOrWhiteSpace(_startupStatus))
            {
                SetStatus(_startupStatus, isWarning: true);
            }
        };
    }

    internal void ShowMainWindow()
    {
        if (InvokeRequired)
        {
            BeginInvoke(ShowMainWindow);
            return;
        }

        if (_compactForm?.Visible == true)
        {
            _compactForm.Hide();
        }

        Show();
        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = FormWindowState.Normal;
        }

        Activate();
        BringToFront();
    }

    private void FitWindowToWorkingArea()
    {
        var area = (Screen.PrimaryScreen ?? Screen.FromControl(this)).WorkingArea;
        const int desiredWidth = 920;
        const int desiredHeight = 790;
        var width = Math.Min(desiredWidth, Math.Max(MinimumSize.Width, area.Width - 48));
        var height = Math.Min(desiredHeight, Math.Max(MinimumSize.Height, area.Height - 48));
        Size = new Size(width, height);
        Location = new Point(
            area.Left + Math.Max(0, (area.Width - width) / 2),
            area.Top + Math.Max(0, (area.Height - height) / 2));
    }

    private void WireEngineEvents()
    {
        _engine.StateChanged += (_, args) =>
        {
            UpdateControlsForState(args.State);
            UpdateCompactState();
        };

        _engine.ProgressChanged += (_, args) =>
        {
            _lastProgress = args.Percent;
            _progressBar.Value = Math.Clamp(args.Percent, _progressBar.Minimum, _progressBar.Maximum);
            UpdateCompactState();
        };

        _engine.StatusChanged += (_, status) =>
        {
            var warning = _engine.State == TypingState.Error;
            SetStatus(status, warning);
            UpdateCompactState();
        };
    }

    private void ApplySettingsToControls()
    {
        _suppressSettingEvents = true;
        try
        {
            _intervalInput.Value = _settings.IntervalMs;
            _jitterInput.Value = _settings.JitterPercent;
            _linePauseInput.Value = _settings.LinePauseMs;
            _countdownInput.Value = _settings.CountdownSeconds;

            for (var index = 0; index < _newlineModeInput.Items.Count; index++)
            {
                if (_newlineModeInput.Items[index] is NewlineOption option &&
                    option.Value == _settings.NewlineMode)
                {
                    _newlineModeInput.SelectedIndex = index;
                    break;
                }
            }

        }
        finally
        {
            _suppressSettingEvents = false;
        }

        UpdateCharacterCount();
        UpdateControlsForState(TypingState.Idle);
    }

    private void UpdateCharacterCount()
    {
        var count = TextPreparation.CountTextElements(_inputText.Text);
        _countLabel.Text = $"{count:N0} 个字符";
        if (!_engine.IsActive)
        {
            _startButton.Enabled = _inputText.TextLength > 0;
        }
    }

    private void UpdateControlsForState(TypingState state)
    {
        var running = state is TypingState.CountingDown or TypingState.Typing or TypingState.Paused;
        _inputText.Enabled = !running;
        _clipboardButton.Enabled = !running;
        _clearButton.Enabled = !running;
        _settingsGroup.Enabled = !running;
        _startButton.Enabled = !running && _inputText.TextLength > 0;
        _pauseButton.Enabled = state is TypingState.Typing or TypingState.Paused;
        _pauseButton.Text = state == TypingState.Paused ? "继续" : "暂停";
        _stopButton.Enabled = running;

        if (_trayPauseItem is not null)
        {
            _trayPauseItem.Enabled = state is TypingState.Typing or TypingState.Paused;
            _trayPauseItem.Text = state == TypingState.Paused ? "继续输入" : "暂停输入";
        }

        if (_trayStopItem is not null)
        {
            _trayStopItem.Enabled = running;
        }
    }

    private async Task StartFromButtonAsync()
    {
        if (_engine.IsActive || _inputText.TextLength == 0)
        {
            return;
        }

        SaveSettings();
        ShowCompactPanel();
        await _engine.StartAsync(_inputText.Text, _settings);
    }

    private async void TogglePause()
    {
        if (_engine.State == TypingState.Typing)
        {
            _engine.Pause();
        }
        else if (_engine.State == TypingState.Paused)
        {
            ShowCompactPanel();
            if (!await _engine.ResumeWithCountdownAsync() &&
                _engine.State == TypingState.Paused)
            {
                SystemSounds.Exclamation.Play();
            }
        }
    }

    private void ShowCompactPanel()
    {
        EnsureCompactForm();
        _compactForm!.UpdateRunState(
            _engine.State,
            _statusLabel.Text,
            _lastProgress);
        _compactForm.ShowNearCursor();
        Hide();
    }

    private void EnsureCompactForm()
    {
        if (_compactForm is { IsDisposed: false })
        {
            return;
        }

        _compactForm = new CompactForm();
        _compactForm.PauseRequested += (_, _) => TogglePause();
        _compactForm.StopRequested += (_, _) => _engine.Stop();
        _compactForm.ExpandRequested += (_, _) => ShowMainWindow();
    }

    private void UpdateCompactState()
    {
        _compactForm?.UpdateRunState(_engine.State, _statusLabel.Text, _lastProgress);
    }

    private void SetStatus(string text, bool isWarning = false)
    {
        _statusLabel.Text = text;
        _statusLabel.ForeColor = isWarning
            ? Color.FromArgb(185, 28, 28)
            : _engine.State switch
            {
                TypingState.Paused => Color.FromArgb(180, 83, 9),
                TypingState.Completed => Color.FromArgb(21, 128, 61),
                _ => Color.FromArgb(71, 85, 105),
            };
    }

    private void ReadClipboard()
    {
        try
        {
            if (!Clipboard.ContainsText(TextDataFormat.UnicodeText))
            {
                SetStatus("剪贴板中没有文本。", isWarning: true);
                return;
            }

            _inputText.Text = Clipboard.GetText(TextDataFormat.UnicodeText);
            _inputText.SelectionStart = _inputText.TextLength;
            SetStatus("已从剪贴板读取文字。");
        }
        catch (Exception ex)
        {
            SetStatus($"读取剪贴板失败：{ex.Message}", isWarning: true);
        }
    }

    private void UpdateNumericSetting(Action<int> apply, NumericUpDown control)
    {
        if (_suppressSettingEvents)
        {
            return;
        }

        apply((int)control.Value);
        SaveSettings();
    }

    private void UpdateNewlineSetting()
    {
        if (_suppressSettingEvents ||
            _newlineModeInput.SelectedItem is not NewlineOption option)
        {
            return;
        }

        _settings.NewlineMode = option.Value;
        SaveSettings();
    }

    private void SaveSettings()
    {
        try
        {
            SettingsStore.Save(_settings);
        }
        catch (Exception ex)
        {
            SetStatus($"设置保存失败：{ex.Message}", isWarning: true);
        }
    }

    private void CreateTrayIcon()
    {
        var menu = new ContextMenuStrip();

        var showItem = new ToolStripMenuItem("显示主窗口");
        showItem.Click += (_, _) => ShowMainWindow();

        _trayPauseItem = new ToolStripMenuItem("暂停输入");
        _trayPauseItem.Click += (_, _) => TogglePause();

        _trayStopItem = new ToolStripMenuItem("停止输入");
        _trayStopItem.Click += (_, _) => _engine.Stop();

        var exitItem = new ToolStripMenuItem("退出");
        exitItem.Click += (_, _) => ExitApplication();

        menu.Items.Add(showItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_trayPauseItem);
        menu.Items.Add(_trayStopItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        _trayIcon = new NotifyIcon
        {
            Icon = AppAssets.CreateIcon(),
            Text = "光标输入助手",
            Visible = true,
            ContextMenuStrip = menu,
        };
        _trayIcon.DoubleClick += (_, _) => ShowMainWindow();
        UpdateControlsForState(_engine.State);
    }

    private void HideToTray(bool showHint)
    {
        Hide();
        if (showHint && !_trayHintShown && _trayIcon is not null)
        {
            _trayHintShown = true;
            _trayIcon.ShowBalloonTip(
                1800,
                "光标输入助手仍在运行",
                "双击托盘图标可以重新打开。",
                ToolTipIcon.Info);
        }
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        SaveSettings();
        if (!_allowExit && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            HideToTray(showHint: true);
        }
    }

    private void ExitApplication()
    {
        _allowExit = true;
        _engine.Dispose();
        Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _engine.Dispose();
            _compactForm?.Dispose();
            _trayIcon?.Dispose();
        }

        base.Dispose(disposing);
    }
}
