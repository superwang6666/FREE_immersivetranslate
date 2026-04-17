using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LiteTrans;

/// <summary>
/// Manages global hotkey registration and handling.
/// </summary>
public sealed class HotkeyManager : IDisposable
{
    // WM_HOTKEY registration
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const int HOTKEY_ID = 1;

    private readonly HotKeyForm _hiddenForm;

    public event EventHandler? HotKeyPressed;

    public HotkeyManager()
    {
        // Hidden message-pump form (provides HWND for RegisterHotKey)
        _hiddenForm = new HotKeyForm
        {
            ShowInTaskbar = false,
            WindowState = FormWindowState.Minimized,
            FormBorderStyle = FormBorderStyle.None,
            Size = new Size(1, 1),
        };
        _hiddenForm.HotKeyPressed += OnHotKeyPressedInternal;
        _hiddenForm.Load += OnFormLoad;
        _hiddenForm.Show();
        _hiddenForm.Hide();
    }

    public void UpdateHotkey(AppSettings settings)
    {
        // Unregister current hotkey
        UnregisterHotKey(_hiddenForm.Handle, HOTKEY_ID);

        // Register new hotkey
        uint modifiers = 0;
        uint vk = 0;

        if (settings.UseCustomHotkey)
        {
            // Use custom hotkey
            if (settings.HotkeyModifiers.HasFlag(HotkeyModifier.Alt)) modifiers |= 0x0001;
            if (settings.HotkeyModifiers.HasFlag(HotkeyModifier.Control)) modifiers |= 0x0002;
            if (settings.HotkeyModifiers.HasFlag(HotkeyModifier.Shift)) modifiers |= 0x0004;
            if (settings.HotkeyModifiers.HasFlag(HotkeyModifier.Win)) modifiers |= 0x0008;

            // Convert key name to virtual key code
            vk = KeyNameToVirtualKey(settings.HotkeyKeyName);
        }
        else
        {
            // Use default Ctrl+3
            modifiers = 0x0002; // MOD_CONTROL
            vk = 0x33; // VK_3
        }

        bool ok = RegisterHotKey(_hiddenForm.Handle, HOTKEY_ID, modifiers, vk);
        int err = Marshal.GetLastWin32Error();
        Logger.Log(ok
            ? $"热键注册成功: {GetHotkeyDescription(settings)}"
            : $"热键注册失败: {GetHotkeyDescription(settings)} — Win32 错误码: {err}（1409=已被占用）");
    }

    private static string GetHotkeyDescription(AppSettings settings)
    {
        if (!settings.UseCustomHotkey)
            return "Ctrl+3";

        var mods = new System.Collections.Generic.List<string>();
        if (settings.HotkeyModifiers.HasFlag(HotkeyModifier.Control)) mods.Add("Ctrl");
        if (settings.HotkeyModifiers.HasFlag(HotkeyModifier.Alt)) mods.Add("Alt");
        if (settings.HotkeyModifiers.HasFlag(HotkeyModifier.Shift)) mods.Add("Shift");
        if (settings.HotkeyModifiers.HasFlag(HotkeyModifier.Win)) mods.Add("Win");

        return $"{string.Join("+", mods)}+{settings.HotkeyKeyName}";
    }

    private static uint KeyNameToVirtualKey(string keyName)
    {
        // Handle A-Z
        if (keyName.Length == 1 && char.IsLetter(keyName[0]))
            return (uint)keyName[0];

        // Handle 0-9
        if (keyName.Length == 1 && char.IsDigit(keyName[0]))
            return (uint)keyName[0];

        // Handle F1-F12
        if (keyName.StartsWith("F") && int.TryParse(keyName.Substring(1), out int fKey) && fKey >= 1 && fKey <= 12)
            return (uint)(0x70 + fKey - 1); // VK_F1 = 0x70, VK_F2 = 0x71, etc.

        // Handle special keys
        return keyName switch
        {
            "Space" => 0x20,    // VK_SPACE
            "Enter" => 0x0D,    // VK_RETURN
            "Tab" => 0x09,      // VK_TAB
            "Escape" => 0x1B,   // VK_ESCAPE
            "Delete" => 0x2E,   // VK_DELETE
            "Insert" => 0x2D,   // VK_INSERT
            "Home" => 0x24,     // VK_HOME
            "End" => 0x23,      // VK_END
            "PageUp" => 0x21,   // VK_PRIOR
            "PageDown" => 0x22, // VK_NEXT
            _ => 0x33,          // Default to '3'
        };
    }

    private void OnFormLoad(object? sender, EventArgs e)
    {
        _hiddenForm.Hide();
        // Initial hotkey registration will be done by UpdateHotkey() call
    }

    private void OnHotKeyPressedInternal(object? sender, EventArgs e)
    {
        Logger.Log($"WM_HOTKEY 收到，wParam={HOTKEY_ID}");
        HotKeyPressed?.Invoke(this, e);
    }

    public void Dispose()
    {
        UnregisterHotKey(_hiddenForm.Handle, HOTKEY_ID);
        _hiddenForm?.Dispose();
    }

    // ── WndProc subclass to receive WM_HOTKEY ─────────────────────────────────

    private sealed class HotKeyForm : Form
    {
        public event EventHandler? HotKeyPressed;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312) // WM_HOTKEY
            {
                if (m.WParam.ToInt32() == HOTKEY_ID)
                    HotKeyPressed?.Invoke(this, EventArgs.Empty);
            }
            base.WndProc(ref m);
        }
    }
}