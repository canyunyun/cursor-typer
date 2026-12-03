using System.Runtime.InteropServices;
using System.Text;

namespace CursorTyper;

internal static class NativeMethods
{
    internal const int WsExNoactivate = 0x08000000;
    internal const int WsExToolwindow = 0x00000080;
    internal const int WmNclbuttondown = 0x00A1;
    internal const int HtCaption = 0x0002;

    private const uint InputKeyboard = 1;
    private const uint KeyeventfKeyup = 0x0002;
    private const uint KeyeventfUnicode = 0x0004;
    private const ushort VkReturn = 0x0D;
    private const ushort VkShift = 0x10;
    private static readonly HashSet<string> NonInputWindowClasses =
    [
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
    ];

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern uint SendInput(uint inputCount, INPUT[] inputs, int inputSize);

    [DllImport("user32.dll")]
    internal static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool IsWindow(IntPtr window);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetGUIThreadInfo(uint threadId, ref GUITHREADINFO info);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetClassName(IntPtr window, StringBuilder className, int maxCount);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool ReleaseCapture();

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    internal static extern IntPtr SendMessage(
        IntPtr window,
        int message,
        IntPtr wParam,
        IntPtr lParam);

    internal static bool TrySendUnicodeText(string text, out int errorCode)
    {
        errorCode = 0;
        if (text.Length == 0)
        {
            return true;
        }

        var inputs = new INPUT[checked(text.Length * 2)];
        for (var index = 0; index < text.Length; index++)
        {
            var scanCode = text[index];
            inputs[index * 2] = CreateUnicodeInput(scanCode, keyUp: false);
            inputs[index * 2 + 1] = CreateUnicodeInput(scanCode, keyUp: true);
        }

        return SendAll(inputs, out errorCode);
    }

    internal static bool TrySendEnter(bool withShift, out int errorCode)
    {
        if (!withShift)
        {
            return SendAll(
                [
                    CreateVirtualKeyInput(VkReturn, keyUp: false),
                    CreateVirtualKeyInput(VkReturn, keyUp: true),
                ],
                out errorCode);
        }

        return SendAll(
            [
                CreateVirtualKeyInput(VkShift, keyUp: false),
                CreateVirtualKeyInput(VkReturn, keyUp: false),
                CreateVirtualKeyInput(VkReturn, keyUp: true),
                CreateVirtualKeyInput(VkShift, keyUp: true),
            ],
            out errorCode);
    }

    internal static bool IsOwnProcessWindow(IntPtr window)
    {
        if (window == IntPtr.Zero)
        {
            return false;
        }

        GetWindowThreadProcessId(window, out var processId);
        return processId == (uint)Environment.ProcessId;
    }

    internal static bool TryGetInputTarget(IntPtr window, out string error)
    {
        error = string.Empty;
        if (window == IntPtr.Zero)
        {
            error = "没有找到可输入的前台窗口。";
            return false;
        }

        if (IsOwnProcessWindow(window))
        {
            error = "工具仍在前台。请切换到目标输入位置。";
            return false;
        }

        var threadId = GetWindowThreadProcessId(window, out _);
        var className = new StringBuilder(256);
        GetClassName(window, className, className.Capacity);
        if (NonInputWindowClasses.Contains(className.ToString()))
        {
            error = "当前前台是桌面或任务栏。请点击目标输入框后再试。";
            return false;
        }

        var info = new GUITHREADINFO
        {
            Size = (uint)Marshal.SizeOf<GUITHREADINFO>(),
        };
        if (!GetGUIThreadInfo(threadId, ref info))
        {
            error = $"无法读取目标窗口的输入焦点（错误 {Marshal.GetLastPInvokeError()}）。";
            return false;
        }

        if (info.FocusWindow == IntPtr.Zero)
        {
            error = "当前窗口没有检测到输入焦点。请点击目标输入框后再试。";
            return false;
        }

        return true;
    }

    internal static string DescribeInputError(int errorCode)
    {
        if (errorCode == 5)
        {
            return "系统拒绝发送按键，目标窗口可能以更高权限运行。";
        }

        return errorCode == 0
            ? "系统未接受模拟按键。"
            : $"系统未接受模拟按键（错误 {errorCode}）。";
    }

    private static bool SendAll(INPUT[] inputs, out int errorCode)
    {
        errorCode = 0;
        var expected = (uint)inputs.Length;
        var sent = SendInput(expected, inputs, Marshal.SizeOf<INPUT>());
        if (sent == expected)
        {
            return true;
        }

        errorCode = Marshal.GetLastPInvokeError();
        return false;
    }

    private static INPUT CreateUnicodeInput(char scanCode, bool keyUp)
    {
        return new INPUT
        {
            Type = InputKeyboard,
            Union = new InputUnion
            {
                Keyboard = new KEYBDINPUT
                {
                    VirtualKey = 0,
                    ScanCode = scanCode,
                    Flags = KeyeventfUnicode | (keyUp ? KeyeventfKeyup : 0),
                    Time = 0,
                    ExtraInfo = IntPtr.Zero,
                },
            },
        };
    }

    private static INPUT CreateVirtualKeyInput(ushort virtualKey, bool keyUp)
    {
        return new INPUT
        {
            Type = InputKeyboard,
            Union = new InputUnion
            {
                Keyboard = new KEYBDINPUT
                {
                    VirtualKey = virtualKey,
                    ScanCode = 0,
                    Flags = keyUp ? KeyeventfKeyup : 0,
                    Time = 0,
                    ExtraInfo = IntPtr.Zero,
                },
            },
        };
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct INPUT
    {
        internal uint Type;
        internal InputUnion Union;
    }

    [StructLayout(LayoutKind.Explicit)]
    internal struct InputUnion
    {
        [FieldOffset(0)]
        internal MOUSEINPUT Mouse;

        [FieldOffset(0)]
        internal KEYBDINPUT Keyboard;

        [FieldOffset(0)]
        internal HARDWAREINPUT Hardware;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MOUSEINPUT
    {
        internal int Dx;
        internal int Dy;
        internal uint MouseData;
        internal uint Flags;
        internal uint Time;
        internal IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct KEYBDINPUT
    {
        internal ushort VirtualKey;
        internal ushort ScanCode;
        internal uint Flags;
        internal uint Time;
        internal IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct HARDWAREINPUT
    {
        internal uint Message;
        internal ushort ParameterLow;
        internal ushort ParameterHigh;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GUITHREADINFO
    {
        internal uint Size;
        internal uint Flags;
        internal IntPtr ActiveWindow;
        internal IntPtr FocusWindow;
        internal IntPtr CaptureWindow;
        internal IntPtr MenuOwnerWindow;
        internal IntPtr MoveSizeWindow;
        internal IntPtr CaretWindow;
        internal RECT CaretRectangle;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        internal int Left;
        internal int Top;
        internal int Right;
        internal int Bottom;
    }
}
