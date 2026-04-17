using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace LiteTrans;

/// <summary>
/// Handles window operations including copying, pasting, and window activation.
/// </summary>
public static class WindowOperations
{
    // Timing constants for window operations
    private const int COPY_RETRY_DELAY_MS = 200;  // Delay between WM_COPY attempts
    private const int FORCE_ACTIVATE_DELAY_MS = 150;  // Delay after ForceActivate before input
    private const int CLIPBOARD_SETTLE_MS = 100;  // Delay after clipboard operations
    private const int PASTE_COMPLETE_DELAY_MS = 400;  // Delay after paste operations

    // Win32 API declarations
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
    [DllImport("user32.dll")] private static extern IntPtr GetFocus();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] private static extern bool SetFocus(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr hWndParent, EnumChildProc lpEnumFunc, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);
    private delegate bool EnumChildProc(IntPtr hwnd, IntPtr lParam);

    private const uint WM_COPY = 0x0301;
    private const uint WM_PASTE = 0x0302;
    private const uint WM_KEYDOWN = 0x0100;
    private const uint WM_KEYUP = 0x0101;
    private const uint VK_CONTROL = 0x11;
    private const uint VK_C = 0x43;

    /// <summary>
    /// Gets the currently foreground window.
    /// </summary>
    public static IntPtr GetForegroundWindowHandle() => GetForegroundWindow();

    /// <summary>
    /// Attempts to copy selected text from the target window using multiple strategies.
    /// </summary>
    public static async Task CopySelectedTextFromWindow(IntPtr targetWindow)
    {
        IntPtr focusedWnd = GetFocusedWindow(targetWindow);
        IntPtr scintillaWnd = FindScintillaWindow(targetWindow);
        IntPtr chromiumWnd = FindChromiumRenderWindow(targetWindow);
        IntPtr copyTarget = focusedWnd != IntPtr.Zero ? focusedWnd : targetWindow;

        uint seqBefore = GetClipboardSequenceNumber();
        Logger.Log($"目标 HWND=0x{targetWindow:X}，焦点子窗口=0x{focusedWnd:X}，Scintilla 窗口=0x{scintillaWnd:X}，Chromium 渲染窗口=0x{chromiumWnd:X}，发送 WM_COPY 到 0x{copyTarget:X}");

        // Strategy 1: Try focused window
        SendCopyMessage(copyTarget);
        await Task.Delay(COPY_RETRY_DELAY_MS);

        // Strategy 2: Try Scintilla control (Notepad++)
        if (GetClipboardSequenceNumber() == seqBefore && scintillaWnd != IntPtr.Zero)
        {
            Logger.Log($"尝试 Scintilla 控件=0x{scintillaWnd:X}，发送 WM_COPY");
            SendCopyMessage(scintillaWnd);
            await Task.Delay(COPY_RETRY_DELAY_MS);
        }

        // Strategy 3: Try Chromium render window (VS Code, Chrome, etc.)
        if (GetClipboardSequenceNumber() == seqBefore && chromiumWnd != IntPtr.Zero)
        {
            Logger.Log($"尝试 Chrome_RenderWidgetHostHWND=0x{chromiumWnd:X}，发送 WM_COPY");
            SendCopyMessage(chromiumWnd);
            await Task.Delay(COPY_RETRY_DELAY_MS);
        }

        // Strategy 4: Retry focused window if different from initial target
        if (GetClipboardSequenceNumber() == seqBefore && focusedWnd != IntPtr.Zero && focusedWnd != copyTarget)
        {
            Logger.Log($"再次尝试焦点子窗口=0x{focusedWnd:X}，发送 WM_COPY");
            SendCopyMessage(focusedWnd);
            await Task.Delay(COPY_RETRY_DELAY_MS);
        }

        // Strategy 5: Force activate and send window-level Ctrl+C as last resort
        if (GetClipboardSequenceNumber() == seqBefore)
        {
            IntPtr targetForCtrlC = chromiumWnd != IntPtr.Zero ? chromiumWnd :
                                   scintillaWnd != IntPtr.Zero ? scintillaWnd : targetWindow;

            string targetType = chromiumWnd != IntPtr.Zero ? "Chromium 渲染窗口" :
                               scintillaWnd != IntPtr.Zero ? "Scintilla 控件" : "顶层窗口";

            Logger.Log($"回退到强制激活 {targetType} 并发送窗口级 Ctrl+C");
            ForceActivate(targetForCtrlC);
            await Task.Delay(FORCE_ACTIVATE_DELAY_MS);
            SendCtrlCToWindow(targetForCtrlC);
            await Task.Delay(PASTE_COMPLETE_DELAY_MS);
        }
    }

    /// <summary>
    /// Pastes the result to the target window.
    /// </summary>
    public static void PasteResultToWindow(IntPtr targetWindow, string result)
    {
        if (targetWindow == IntPtr.Zero)
            return;

        ForceActivate(targetWindow);
        Thread.Sleep(300);

        IntPtr scintillaWnd = FindScintillaWindow(targetWindow);
        IntPtr chromiumWnd = FindChromiumRenderWindow(targetWindow);
        IntPtr focusedWnd = GetFocusedWindow(targetWindow);

        // Priority: Scintilla > Chromium > Focused child > Top window
        IntPtr pasteTarget = IntPtr.Zero;
        if (scintillaWnd != IntPtr.Zero)
            pasteTarget = scintillaWnd;
        else if (chromiumWnd != IntPtr.Zero)
            pasteTarget = chromiumWnd;
        else if (focusedWnd != IntPtr.Zero && focusedWnd != targetWindow)
            pasteTarget = focusedWnd;

        if (pasteTarget != IntPtr.Zero)
        {
            Logger.Log($"尝试向目标窗口 0x{pasteTarget:X} 发送 WM_PASTE");
            SendPasteMessage(pasteTarget);
            Thread.Sleep(300);
            return;
        }

        Logger.Log($"向顶层窗口 0x{targetWindow:X} 发送 Ctrl+V");
        InputSimulator.SendCtrlV();
        Logger.Log("SendCtrlV 已发送");
        Thread.Sleep(300);
    }

    /// <summary>
    /// Force a window to the foreground using the AttachThreadInput trick.
    /// </summary>
    private static void ForceActivate(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero)
            return;

        uint targetThread = GetWindowThreadProcessId(hWnd, out _);
        uint ourThread = GetCurrentThreadId();
        if (!AttachThreadInput(ourThread, targetThread, true))
            return;

        try
        {
            SetForegroundWindow(hWnd);
            SetFocus(hWnd);
        }
        finally
        {
            AttachThreadInput(ourThread, targetThread, false);
        }
    }

    private static IntPtr GetFocusedWindow(IntPtr targetWindow)
    {
        if (targetWindow == IntPtr.Zero)
            return IntPtr.Zero;

        uint targetThread = GetWindowThreadProcessId(targetWindow, out _);
        uint ourThread = GetCurrentThreadId();
        if (!AttachThreadInput(ourThread, targetThread, true))
            return IntPtr.Zero;

        try
        {
            return GetFocus();
        }
        finally
        {
            AttachThreadInput(ourThread, targetThread, false);
        }
    }

    private static void SendPasteMessage(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero)
            return;

        uint threadId = GetWindowThreadProcessId(hWnd, out _);
        uint ourThread = GetCurrentThreadId();
        if (!AttachThreadInput(ourThread, threadId, true))
            return;

        try
        {
            SetFocus(hWnd);
            SendMessage(hWnd, WM_PASTE, IntPtr.Zero, IntPtr.Zero);
        }
        finally
        {
            AttachThreadInput(ourThread, threadId, false);
        }
    }

    private static void SendCtrlCToWindow(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero)
            return;

        uint threadId = GetWindowThreadProcessId(hWnd, out _);
        uint ourThread = GetCurrentThreadId();
        if (!AttachThreadInput(ourThread, threadId, true))
            return;

        try
        {
            SetFocus(hWnd);
            SendMessage(hWnd, WM_KEYDOWN, (IntPtr)VK_CONTROL, IntPtr.Zero);
            SendMessage(hWnd, WM_KEYDOWN, (IntPtr)VK_C, IntPtr.Zero);
            SendMessage(hWnd, WM_KEYUP, (IntPtr)VK_C, IntPtr.Zero);
            SendMessage(hWnd, WM_KEYUP, (IntPtr)VK_CONTROL, IntPtr.Zero);
        }
        finally
        {
            AttachThreadInput(ourThread, threadId, false);
        }
    }

    /// <summary>
    /// Sends WM_COPY to the target window.
    /// </summary>
    private static void SendCopyMessage(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero)
            return;

        uint threadId = GetWindowThreadProcessId(hWnd, out _);
        uint ourThread = GetCurrentThreadId();
        if (!AttachThreadInput(ourThread, threadId, true))
            return;

        try
        {
            SetFocus(hWnd);
            SendMessage(hWnd, WM_COPY, IntPtr.Zero, IntPtr.Zero);
        }
        finally
        {
            AttachThreadInput(ourThread, threadId, false);
        }
    }

    /// <summary>
    /// Returns the Scintilla control child if the window is Notepad++ or similar.
    /// </summary>
    private static IntPtr FindScintillaWindow(IntPtr parent)
    {
        if (parent == IntPtr.Zero)
            return IntPtr.Zero;

        IntPtr found = IntPtr.Zero;
        EnumChildWindows(parent, (hwnd, _) =>
        {
            var sb = new System.Text.StringBuilder(256);
            GetClassName(hwnd, sb, 256);
            string className = sb.ToString();
            if (className.StartsWith("Scintilla", StringComparison.OrdinalIgnoreCase))
            {
                found = hwnd;
                return false; // stop enumeration
            }

            found = FindScintillaWindow(hwnd);
            return found == IntPtr.Zero;
        }, IntPtr.Zero);
        return found;
    }

    /// <summary>
    /// Returns the Chrome_RenderWidgetHostHWND child if the window is a Chromium app.
    /// </summary>
    private static IntPtr FindChromiumRenderWindow(IntPtr parent)
    {
        if (parent == IntPtr.Zero)
            return IntPtr.Zero;

        IntPtr found = IntPtr.Zero;
        EnumChildWindows(parent, (hwnd, _) =>
        {
            var sb = new System.Text.StringBuilder(256);
            GetClassName(hwnd, sb, 256);
            if (sb.ToString() == "Chrome_RenderWidgetHostHWND")
            {
                found = hwnd;
                return false; // stop enumeration
            }

            found = FindChromiumRenderWindow(hwnd);
            return found == IntPtr.Zero;
        }, IntPtr.Zero);
        return found;
    }
}