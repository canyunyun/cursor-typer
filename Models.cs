namespace CursorTyper;

internal enum TypingState
{
    Idle,
    CountingDown,
    Typing,
    Paused,
    Completed,
    Error,
}

internal enum NewlineMode
{
    Enter,
    ShiftEnter,
    Space,
}

internal sealed class AppSettings
{
    public int Version { get; set; } = 1;
    public int IntervalMs { get; set; } = 45;
    public int JitterPercent { get; set; } = 20;
    public int LinePauseMs { get; set; } = 120;
    public int CountdownSeconds { get; set; } = 3;
    public NewlineMode NewlineMode { get; set; } = NewlineMode.Enter;

    public AppSettings Copy()
    {
        return (AppSettings)MemberwiseClone();
    }

    public void Normalize()
    {
        Version = 1;
        IntervalMs = Math.Clamp(IntervalMs, 1, 1000);
        JitterPercent = Math.Clamp(JitterPercent, 0, 100);
        LinePauseMs = Math.Clamp(LinePauseMs, 0, 2000);
        CountdownSeconds = Math.Clamp(CountdownSeconds, 1, 10);

        if (!Enum.IsDefined(NewlineMode))
        {
            NewlineMode = NewlineMode.Enter;
        }
    }
}
