using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace LiteTrans;

/// <summary>
/// Installs a system-wide WH_KEYBOARD_LL hook and fires TripleSpaceDetected
/// when the Space key is pressed 3 times within 800 ms.
/// </summary>
public sealed class KeyboardHook : IDisposable
{
    // ── Win32 P/Invoke ────────────────────────────────────────────────────────

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(
        int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    // ── Constants ─────────────────────────────────────────────────────────────

    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN     = 0x0100;
    private const uint VK_SPACE      = 0x20;

    // Sentinel stamped on all keystrokes we inject ourselves so the hook ignores them.
    // Value = 0x4C544B ("LTK") — arbitrary but unlikely to collide with real input.
    internal const int INJECTED_SENTINEL = 0x4C544B;

    private const int TRIPLE_SPACE_WINDOW_MS = 800;

    // ── State ─────────────────────────────────────────────────────────────────

    private readonly Queue<long> _spaceTimes = new(4);
    private IntPtr _hookId = IntPtr.Zero;
    private LowLevelKeyboardProc? _proc; // field prevents GC from collecting the delegate

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>Fires each time a Space is recorded, with the current count in the window.</summary>
    public event Action<int>? SpaceCountChanged;
    public event EventHandler? TripleSpaceDetected;

    public void Install()
    {
        _proc   = HookCallback;
        // null = current process module — more reliable than "user32.dll" across .NET hosts
        _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
        if (_hookId == IntPtr.Zero)
            throw new InvalidOperationException(
                $"SetWindowsHookEx failed with error {Marshal.GetLastWin32Error()}");
    }

    public void Uninstall()
    {
        if (_hookId != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }
    }

    public void Dispose() => Uninstall();

    // ── Hook callback (runs on the UI/message-pump thread) ────────────────────

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == (IntPtr)WM_KEYDOWN)
        {
            var kb = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);

            // Skip our own injected keystrokes to prevent re-entrancy.
            bool isOurInjection = (int)kb.dwExtraInfo == INJECTED_SENTINEL;

            if (!isOurInjection && kb.vkCode == VK_SPACE)
            {
                long now = Environment.TickCount64;
                _spaceTimes.Enqueue(now);

                // Discard timestamps outside the detection window.
                while (_spaceTimes.Count > 0 && now - _spaceTimes.Peek() > TRIPLE_SPACE_WINDOW_MS)
                    _spaceTimes.Dequeue();

                SpaceCountChanged?.Invoke(_spaceTimes.Count);

                if (_spaceTimes.Count >= 3)
                {
                    _spaceTimes.Clear();
                    TripleSpaceDetected?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }
}
