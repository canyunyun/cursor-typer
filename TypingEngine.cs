namespace CursorTyper;

internal sealed class TypingStateChangedEventArgs(TypingState state) : EventArgs
{
    internal TypingState State { get; } = state;
}

internal sealed class TypingProgressEventArgs(int completed, int total) : EventArgs
{
    internal int Completed { get; } = completed;
    internal int Total { get; } = total;
    internal int Percent => Total == 0 ? 0 : (int)Math.Round(Completed * 100d / Total);
}

internal sealed class TypingEngine : IDisposable
{
    private CancellationTokenSource? _runCancellation;
    private TaskCompletionSource<bool>? _resumeSignal;
    private AppSettings _activeSettings = new();
    private bool _disposed;

    internal TypingState State { get; private set; } = TypingState.Idle;
    internal IntPtr TargetWindow { get; private set; }
    internal bool IsActive => State is TypingState.CountingDown or TypingState.Typing or TypingState.Paused;

    internal event EventHandler<TypingStateChangedEventArgs>? StateChanged;
    internal event EventHandler<TypingProgressEventArgs>? ProgressChanged;
    internal event EventHandler<string>? StatusChanged;

    internal async Task StartAsync(
        string text,
        AppSettings settings,
        CancellationToken externalCancellation = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (IsActive)
        {
            return;
        }

        _activeSettings = settings.Copy();
        _activeSettings.Normalize();
        TargetWindow = IntPtr.Zero;
        _resumeSignal = null;
        _runCancellation?.Dispose();
        _runCancellation = CancellationTokenSource.CreateLinkedTokenSource(externalCancellation);
        var token = _runCancellation.Token;

        try
        {
            SetState(TypingState.CountingDown);
            for (var remaining = _activeSettings.CountdownSeconds; remaining > 0; remaining--)
            {
                StatusChanged?.Invoke(this, $"准备输入：{remaining} 秒后开始");
                await Task.Delay(TimeSpan.FromSeconds(1), token);
            }

            var foreground = NativeMethods.GetForegroundWindow();
            if (!NativeMethods.TryGetInputTarget(foreground, out var targetError))
            {
                Fail(targetError);
                return;
            }

            TargetWindow = foreground;
            var pieces = TextPreparation.Prepare(text, _activeSettings.NewlineMode);
            if (pieces.Count == 0)
            {
                Fail("正文为空或只包含不支持的控制字符。");
                return;
            }

            SetState(TypingState.Typing);
            ProgressChanged?.Invoke(this, new TypingProgressEventArgs(0, pieces.Count));
            StatusChanged?.Invoke(this, $"正在输入 0 / {pieces.Count}");

            for (var index = 0; index < pieces.Count; index++)
            {
                token.ThrowIfCancellationRequested();
                await WaitUntilResumedAsync(token);
                await EnsureTargetFocusAsync(token);
                await WaitUntilResumedAsync(token);

                var piece = pieces[index];
                var sent = SendPiece(piece, out var inputError);
                if (!sent)
                {
                    EnterPaused(NativeMethods.DescribeInputError(inputError));
                    await WaitUntilResumedAsync(token);
                    index--;
                    continue;
                }

                var completed = index + 1;
                ProgressChanged?.Invoke(this, new TypingProgressEventArgs(completed, pieces.Count));
                StatusChanged?.Invoke(this, $"正在输入 {completed} / {pieces.Count}");

                var delay = piece.IsLineBreak
                    ? _activeSettings.LinePauseMs
                    : NextCharacterDelay();
                if (delay > 0 && index < pieces.Count - 1)
                {
                    await DelayWithFocusGuardAsync(delay, token);
                }
            }

            ProgressChanged?.Invoke(this, new TypingProgressEventArgs(pieces.Count, pieces.Count));
            SetState(TypingState.Completed);
            StatusChanged?.Invoke(this, "输入完成，未自动提交。");
        }
        catch (OperationCanceledException)
        {
            SetState(TypingState.Idle);
            StatusChanged?.Invoke(this, "输入已停止。");
        }
        catch (Exception ex)
        {
            Fail($"输入失败：{ex.Message}");
        }
    }

    internal void Pause()
    {
        if (State != TypingState.Typing)
        {
            return;
        }

        EnterPaused("已暂停。点击“继续”后会重新倒计时。");
    }

    internal async Task<bool> ResumeWithCountdownAsync()
    {
        if (State != TypingState.Paused)
        {
            return false;
        }

        var token = _runCancellation?.Token ?? CancellationToken.None;
        var signal = _resumeSignal;
        if (signal is null)
        {
            return false;
        }

        try
        {
            SetState(TypingState.CountingDown);
            for (var remaining = _activeSettings.CountdownSeconds; remaining > 0; remaining--)
            {
                StatusChanged?.Invoke(this, $"准备继续：{remaining} 秒后开始");
                await Task.Delay(TimeSpan.FromSeconds(1), token);
            }

            token.ThrowIfCancellationRequested();
            var foreground = NativeMethods.GetForegroundWindow();
            if (!NativeMethods.TryGetInputTarget(foreground, out var targetError))
            {
                SetState(TypingState.Paused);
                StatusChanged?.Invoke(this, $"{targetError} 再次点击“继续”重新倒计时。");
                return false;
            }

            TargetWindow = foreground;
            _resumeSignal = null;
            SetState(TypingState.Typing);
            signal.TrySetResult(true);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    internal void Stop()
    {
        if (!IsActive)
        {
            return;
        }

        _runCancellation?.Cancel();
        _resumeSignal?.TrySetResult(false);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _runCancellation?.Cancel();
        _runCancellation?.Dispose();
        _runCancellation = null;
        _resumeSignal?.TrySetResult(false);
        _resumeSignal = null;
    }

    private bool SendPiece(InputPiece piece, out int errorCode)
    {
        if (!piece.IsLineBreak)
        {
            return NativeMethods.TrySendUnicodeText(piece.Text, out errorCode);
        }

        return NativeMethods.TrySendEnter(
            withShift: _activeSettings.NewlineMode == NewlineMode.ShiftEnter,
            out errorCode);
    }

    private int NextCharacterDelay()
    {
        var baseDelay = _activeSettings.IntervalMs;
        if (_activeSettings.JitterPercent == 0)
        {
            return baseDelay;
        }

        var variation = _activeSettings.JitterPercent / 100d;
        var factor = 1d + ((Random.Shared.NextDouble() * 2d - 1d) * variation);
        return Math.Max(1, (int)Math.Round(baseDelay * factor));
    }

    private async Task EnsureTargetFocusAsync(CancellationToken token)
    {
        if (TargetWindow == IntPtr.Zero)
        {
            EnterPaused("目标窗口已丢失。点击“继续”后会重新倒计时。");
            await WaitUntilResumedAsync(token);
            return;
        }

        if (!NativeMethods.IsWindow(TargetWindow))
        {
            EnterPaused("目标窗口已关闭。点击“继续”，在倒计时内切换到新的输入位置。");
            await WaitUntilResumedAsync(token);
            return;
        }

        if (NativeMethods.GetForegroundWindow() != TargetWindow)
        {
            EnterPaused("活动窗口已变化，输入已暂停。点击“继续”后会重新倒计时。");
            await WaitUntilResumedAsync(token);
        }
    }

    private async Task DelayWithFocusGuardAsync(int milliseconds, CancellationToken token)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        while (stopwatch.ElapsedMilliseconds < milliseconds)
        {
            token.ThrowIfCancellationRequested();
            await WaitUntilResumedAsync(token);
            await EnsureTargetFocusAsync(token);

            var remaining = milliseconds - (int)stopwatch.ElapsedMilliseconds;
            if (remaining <= 0)
            {
                break;
            }

            await Task.Delay(Math.Min(remaining, 20), token);
        }
    }

    private async Task WaitUntilResumedAsync(CancellationToken token)
    {
        var signal = _resumeSignal;
        if (signal is null)
        {
            return;
        }

        await signal.Task.WaitAsync(token);
        token.ThrowIfCancellationRequested();
        await Task.Delay(120, token);
    }

    private void EnterPaused(string message)
    {
        if (State == TypingState.Paused)
        {
            StatusChanged?.Invoke(this, message);
            return;
        }

        _resumeSignal = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        SetState(TypingState.Paused);
        StatusChanged?.Invoke(this, message);
    }

    private void Fail(string message)
    {
        SetState(TypingState.Error);
        StatusChanged?.Invoke(this, message);
    }

    private void SetState(TypingState state)
    {
        State = state;
        StateChanged?.Invoke(this, new TypingStateChangedEventArgs(state));
    }
}
