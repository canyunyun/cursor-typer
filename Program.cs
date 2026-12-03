using System.Threading;

namespace CursorTyper;

internal static class Program
{
    private const string MutexName = @"Local\CursorTyper.Instance";
    private const string ShowEventName = @"Local\CursorTyper.ShowWindow";

    [STAThread]
    private static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        using var instanceMutex = new Mutex(
            initiallyOwned: true,
            name: MutexName,
            createdNew: out var createdNew);

        using var showEvent = new EventWaitHandle(
            initialState: false,
            mode: EventResetMode.AutoReset,
            name: ShowEventName);

        if (!createdNew)
        {
            showEvent.Set();
            return;
        }

        using var mainForm = new MainForm();
        var showRegistration = ThreadPool.RegisterWaitForSingleObject(
            showEvent,
            (_, _) =>
            {
                if (!mainForm.IsDisposed)
                {
                    mainForm.BeginInvoke(mainForm.ShowMainWindow);
                }
            },
            state: null,
            Timeout.Infinite,
            executeOnlyOnce: false);

        Application.Run(mainForm);
        showRegistration.Unregister(null);
        instanceMutex.ReleaseMutex();
    }
}
