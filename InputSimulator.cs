using System;
using System.Runtime.InteropServices;

namespace LiteTrans;

/// <summary>
/// Wraps Win32 SendInput to inject keyboard events.
/// All injected events carry INJECTED_SENTINEL in dwExtraInfo so that
/// KeyboardHook ignores them and does not re-trigger translation.
/// </summary>
public static class InputSimulator
{
    // ── Win32 P/Invoke ────────────────────────────────────────────────────────

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    private const int INPUT_KEYBOARD        = 1;
    private const uint KEYEVENTF_KEYUP    = 0x0002;
    private const uint KEYEVENTF_UNICODE  = 0x0004;

    // Virtual-key codes
    private const ushort VK_BACK    = 0x08;
    private const ushort VK_END     = 0x23;

    private static readonly IntPtr Sentinel = (IntPtr)KeyboardHook.INJECTED_SENTINEL;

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

    // On 64-bit Windows the union inside INPUT is aligned to pointer size (8 bytes).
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
        ki   = new KEYBDINPUT
        {
            wVk         = vk,
            dwFlags     = up ? KEYEVENTF_KEYUP : 0u,
            dwExtraInfo = Sentinel
        }
    };

    private static void Send(INPUT[] inputs) =>
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());

    // ── Public Methods ────────────────────────────────────────────────────────

    /// <summary>Sends <paramref name="count"/> Backspace key press+release pairs.</summary>
    public static void SendBackspaces(int count)
    {
        if (count <= 0) return;
        var inputs = new INPUT[count * 2];
        for (int i = 0; i < count; i++)
        {
            inputs[i * 2]     = Key(VK_BACK, false);
            inputs[i * 2 + 1] = Key(VK_BACK, true);
        }
        Send(inputs);
    }

    /// <summary>Moves the caret to the end of the text field (deselects selection).</summary>
    public static void SendEnd() =>
        Send(new[] { Key(VK_END, false), Key(VK_END, true) });

    /// <summary>
    /// Types an arbitrary Unicode string into the focused control via KEYEVENTF_UNICODE.
    /// Safe to call from any thread.
    /// </summary>
    public static void SendString(string text)
    {
        if (string.IsNullOrEmpty(text)) return;

        var inputs = new INPUT[text.Length * 2];
        for (int i = 0; i < text.Length; i++)
        {
            inputs[i * 2] = new INPUT
            {
                type = INPUT_KEYBOARD,
                ki   = new KEYBDINPUT
                {
                    wVk         = 0,
                    wScan       = text[i],
                    dwFlags     = KEYEVENTF_UNICODE,
                    dwExtraInfo = Sentinel
                }
            };
            inputs[i * 2 + 1] = new INPUT
            {
                type = INPUT_KEYBOARD,
                ki   = new KEYBDINPUT
                {
                    wVk         = 0,
                    wScan       = text[i],
                    dwFlags     = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP,
                    dwExtraInfo = Sentinel
                }
            };
        }
        Send(inputs);
    }
}
