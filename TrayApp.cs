using System;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LiteTrans;

/// <summary>
/// MU觉醒文案生成器 — 系统托盘应用。
/// 按下 Ctrl+3 后读取选中文本，调用 Claude API 生成游戏文案，并粘贴回原位。
/// </summary>
public sealed class TrayApp : ApplicationContext
{
    private readonly TrayIconManager _trayIconManager;
    private readonly HotkeyManager _hotkeyManager;
    private bool _busy;

    // Timing constants for window operations
    private const int CLIPBOARD_SETTLE_MS = 100;  // Delay after clipboard operations
    private const int PASTE_COMPLETE_DELAY_MS = 400;  // Delay after paste operations

    // ── Constructor ───────────────────────────────────────────────────────────

    public TrayApp()
    {
        _trayIconManager = new TrayIconManager();
        _hotkeyManager = new HotkeyManager();

        // Wire up events
        _hotkeyManager.HotKeyPressed += OnHotKeyPressed;
        _trayIconManager.SettingsClicked += OnOpenSettings;
        _trayIconManager.ExitClicked += OnExit;

        // Load settings and register hotkey
        var settings = SettingsManager.Load();
        Logger.Log($"加载设置: UseCustomHotkey={settings.UseCustomHotkey}, Modifiers={settings.HotkeyModifiers}, Key={settings.HotkeyKeyName}");
        
        // Ensure settings are saved with defaults if file didn't exist
        SettingsManager.Save(settings);
        
        _hotkeyManager.UpdateHotkey(settings);

        Logger.Log("MU觉醒生成器已启动。");
    }

    private static GenerationMode DetectModeFromText(string text, GenerationMode fallback)
    {
        if (string.IsNullOrWhiteSpace(text))
            return fallback;

        string lower = text.ToLowerInvariant();

        // 优先检查描述类关键词
        if (ContainsAny(lower, "物品描述", "装备描述", "道具描述", "描述", "介绍", "说明"))
            return GenerationMode.ItemDescription;

        // 检查技能名称关键词
        if (ContainsAny(lower, "技能名称", "技能名", "技能名字", "技能"))
            return GenerationMode.SkillName;

        // 检查物品名称关键词
        if (ContainsAny(lower, "物品名称", "物品名", "装备名称", "装备名", "道具名称", "道具名", "名称", "名字"))
            return GenerationMode.ItemName;

        return fallback;
    }

    private static string RemoveModeHint(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        string result = text;
        foreach (string token in new[]
        {
            "技能名称", "技能名", "技能名字", "技能",
            "物品描述", "装备描述", "道具描述", "描述", "介绍", "说明",
            "物品名称", "物品名", "装备名称", "装备名", "道具名称", "道具名", "名称", "名字"
        })
        {
            result = result.Replace(token, string.Empty, StringComparison.OrdinalIgnoreCase);
        }

        return NormalizeWhitespace(result);
    }

    private static string NormalizeWhitespace(string text) =>
        string.Join(' ', text.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries));

    private static bool ContainsAny(string source, params string[] values)
    {
        foreach (string value in values)
        {
            if (source.Contains(value, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    // ── Generation pipeline ───────────────────────────────────────────────────

    private async void OnHotKeyPressed(object? sender, EventArgs e)
    {
        Logger.Log("OnHotKeyPressed 触发");
        if (_busy) return;
        _busy = true;

        // Remember target window BEFORE any async work
        IntPtr targetWindow = WindowOperations.GetForegroundWindowHandle();

        string? savedClipboard = null;
        try
        {
            // [1] Save current clipboard, then clear it (so we can detect if Ctrl+C actually works)
            savedClipboard = Clipboard.ContainsText() ? Clipboard.GetText() : null;
            ClipboardClear();

            // [2] Copy selected text from target window
            await WindowOperations.CopySelectedTextFromWindow(targetWindow);

            string keyword = Clipboard.ContainsText() ? Clipboard.GetText().Trim() : string.Empty;
            Logger.Log($"剪贴板读取结果: [{keyword}]（长度={keyword.Length}）");
            if (string.IsNullOrEmpty(keyword))
            {
                // Restore original clipboard before returning
                if (savedClipboard != null) ClipboardSetText(savedClipboard);
                _trayIconManager.ShowBalloon("未选中文本", "请先选中关键词再按 Ctrl+3", ToolTipIcon.Warning);
                Logger.Log("keyword 为空，已退出");
                return;
            }

            // [3] Check API key
            AppSettings settings = SettingsManager.Load();
            if (string.IsNullOrWhiteSpace(settings.ApiKey))
            {
                _trayIconManager.ShowBalloon("未设置 API Key", "右键托盘图标 → 设置...", ToolTipIcon.Error);
                return;
            }

            _trayIconManager.SetStatusText("MU觉醒生成器 — 识别中...");
            var mode = await TextProcessor.DetectModeAsync(keyword, settings);
            var generationText = TextProcessor.RemoveModeHint(keyword);
            if (string.IsNullOrWhiteSpace(generationText))
                generationText = keyword;

            Logger.Log($"生成中 mode={mode} keyword=[{generationText}] 原文=[{keyword}]");
            _trayIconManager.SetStatusText("MU觉醒生成器 — 生成中...");

            // [4] Call Claude API
            string result = await TextProcessor.GenerateTextAsync(generationText, mode, settings);
            Logger.Log($"生成结果: [{result}]");

            // [5] Restore focus to original window, then paste
            if (!ClipboardSetText(result))
            {
                _trayIconManager.ShowBalloon("剪贴板写入失败", "请稍候再试，或关闭其它可能占用剪贴板的程序。", ToolTipIcon.Error);
                return;
            }

            await Task.Delay(CLIPBOARD_SETTLE_MS); // give clipboard a moment to settle
            WindowOperations.PasteResultToWindow(targetWindow, result);

            // [6] Restore clipboard after paste completes
            await Task.Delay(PASTE_COMPLETE_DELAY_MS);
            if (savedClipboard != null)
                ClipboardSetText(savedClipboard);
            else
                ClipboardClear();

            _trayIconManager.ShowBalloon("生成完成", result, ToolTipIcon.Info);
        }
        catch (HttpRequestException ex)
        {
            Logger.Log($"HttpRequestException: {ex.Message}");
            _trayIconManager.ShowBalloon("API 请求失败", ex.Message, ToolTipIcon.Error);
        }
        catch (Exception ex)
        {
            Logger.Log($"Exception: {ex}");
            _trayIconManager.ShowBalloon("生成出错", ex.Message, ToolTipIcon.Error);
        }
        finally
        {
            _trayIconManager.SetStatusText("MU觉醒生成器");
            _busy = false;
        }
    }

    // ── Menu actions ──────────────────────────────────────────────────────────

    private void OnOpenSettings(object? sender, EventArgs e)
    {
        using var form = new ApiKeyForm();
        if (form.ShowDialog() == DialogResult.OK)
        {
            // Reload settings and update hotkey after settings dialog closes
            var settings = SettingsManager.Load();
            _hotkeyManager.UpdateHotkey(settings);
        }
    }

    private void OnExit(object? sender, EventArgs e)
    {
        _trayIconManager.Dispose();
        _hotkeyManager.Dispose();
        Application.Exit();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Sets clipboard text with retry for transient clipboard locks (0x800401D0).
    /// </summary>
    private const uint CF_UNICODETEXT = 13;
    private const uint GMEM_MOVEABLE = 0x0002;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool OpenClipboard(IntPtr hWndNewOwner);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool CloseClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EmptyClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalAlloc(uint uFlags, UIntPtr dwBytes);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalLock(IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalUnlock(IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalFree(IntPtr hMem);

    private static bool ClipboardSetText(string text)
    {
        const int maxAttempts = 12;
        const int delayMs = 120;
        byte[] bytes = Encoding.Unicode.GetBytes(text + "\0");

        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            if (!OpenClipboard(IntPtr.Zero))
            {
                Logger.Log($"ClipboardSetText attempt {attempt} failed to open clipboard: {Marshal.GetLastWin32Error()}");
                Thread.Sleep(delayMs);
                continue;
            }

            IntPtr hGlobal = IntPtr.Zero;
            try
            {
                if (!EmptyClipboard())
                {
                    Logger.Log($"ClipboardSetText attempt {attempt} failed to empty clipboard: {Marshal.GetLastWin32Error()}");
                    Thread.Sleep(delayMs);
                    continue;
                }

                hGlobal = GlobalAlloc(GMEM_MOVEABLE, (UIntPtr)bytes.Length);
                if (hGlobal == IntPtr.Zero)
                {
                    Logger.Log($"ClipboardSetText attempt {attempt} failed to allocate memory: {Marshal.GetLastWin32Error()}");
                    return false;
                }

                IntPtr target = GlobalLock(hGlobal);
                if (target == IntPtr.Zero)
                {
                    Logger.Log($"ClipboardSetText attempt {attempt} failed to lock memory: {Marshal.GetLastWin32Error()}");
                    return false;
                }

                Marshal.Copy(bytes, 0, target, bytes.Length);
                GlobalUnlock(hGlobal);

                if (SetClipboardData(CF_UNICODETEXT, hGlobal) == IntPtr.Zero)
                {
                    Logger.Log($"ClipboardSetText attempt {attempt} failed to set data: {Marshal.GetLastWin32Error()}");
                    hGlobal = IntPtr.Zero; // ownership not transferred
                    Thread.Sleep(delayMs);
                    continue;
                }

                hGlobal = IntPtr.Zero; // ownership transferred to clipboard
                return true;
            }
            catch (Exception ex)
            {
                Logger.Log($"ClipboardSetText attempt {attempt} unexpected exception: {ex}");
                Thread.Sleep(delayMs);
            }
            finally
            {
                if (hGlobal != IntPtr.Zero)
                    GlobalFree(hGlobal);

                CloseClipboard();
            }
        }

        return false;
    }

    private static void ClipboardClear()
    {
        const int maxAttempts = 8;
        const int delayMs = 120;

        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            if (!OpenClipboard(IntPtr.Zero))
            {
                Thread.Sleep(delayMs);
                continue;
            }

            try
            {
                if (EmptyClipboard())
                    return;
            }
            finally
            {
                CloseClipboard();
            }

            Thread.Sleep(delayMs);
        }
    }
}
