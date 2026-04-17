using System.Runtime.InteropServices;

namespace LiteTrans;

/// <summary>
/// Wraps Win32 SendInput to inject keyboard events (Ctrl+C / Ctrl+V).
/// </summary>
public static class InputSimulator
{
    // ── Win32 P/Invoke ────────────────────────────────────────────────────────

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    private const int  INPUT_KEYBOARD     = 1;
    private const uint KEYEVENTF_KEYUP    = 0x0002;

    // Virtual-key codes
    private const ushort VK_CONTROL = 0x11;
    private const ushort VK_C       = 0x43;
    private const ushort VK_V       = 0x56;

    // ── Struct layout (x64: KEYBDINPUT starts at offset 8 inside INPUT) ───────

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint   dwFlags;
        public uint   time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct INPUT
    {
        [FieldOffset(0)] public int        type;
        [FieldOffset(8)] public KEYBDINPUT ki;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static INPUT Key(ushort vk, bool up) => new INPUT
    {
        type = INPUT_KEYBOARD,
        ki   = new KEYBDINPUT { wVk = vk, dwFlags = up ? KEYEVENTF_KEYUP : 0u }
    };

    private static void Send(INPUT[] inputs) =>
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());

    // ── Public Methods ────────────────────────────────────────────────────────

    /// <summary>Sends Ctrl+C to copy selected text to clipboard.</summary>
    public static void SendCtrlC() =>
        Send(new[] { Key(VK_CONTROL, false), Key(VK_C, false), Key(VK_C, true), Key(VK_CONTROL, true) });

    /// <summary>Sends Ctrl+V to paste clipboard content, replacing any selection.</summary>
    public static void SendCtrlV() =>
        Send(new[] { Key(VK_CONTROL, false), Key(VK_V, false), Key(VK_V, true), Key(VK_CONTROL, true) });
}
