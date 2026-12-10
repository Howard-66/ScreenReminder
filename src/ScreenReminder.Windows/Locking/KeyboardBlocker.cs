using System.Runtime.InteropServices;
using ScreenReminder.Windows.Platform;
using static ScreenReminder.Windows.Platform.NativeMethods;

namespace ScreenReminder.Windows.Locking;

public sealed class KeyboardBlocker : IDisposable
{
    private LowLevelKeyboardProc? _callback;
    private IntPtr _hook;

    public void Start()
    {
        if (_hook != IntPtr.Zero) return;
        _callback = HookCallback;
        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _callback, GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero)
            throw new InvalidOperationException($"Failed to install the rest keyboard hook, error code {Marshal.GetLastWin32Error()}.");
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
            UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
        _callback = null;
    }

    private IntPtr HookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
        {
            var data = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            bool alt = (data.Flags & LLKHF_ALTDOWN) != 0;
            bool ctrl = (GetAsyncKeyState(0x11) & 0x8000) != 0;
            bool blocked = data.VkCode is VK_LWIN or VK_RWIN
                || (alt && data.VkCode is VK_TAB or VK_ESCAPE or VK_F4)
                || (ctrl && data.VkCode == VK_ESCAPE);
            if (blocked)
                return new IntPtr(1);
        }
        return CallNextHookEx(_hook, code, wParam, lParam);
    }

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);
}
