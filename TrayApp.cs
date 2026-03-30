using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;


namespace LiteTrans;

/// <summary>
/// The application's "main window" — an ApplicationContext with no visible
/// form, living entirely in the system tray via NotifyIcon.
/// </summary>
public sealed class TrayApp : ApplicationContext
{
    private readonly NotifyIcon   _tray;
    private readonly KeyboardHook _hook;
    private readonly Icon         _trayIcon;

    // A hidden form is needed so that BeginInvoke (posted from the hook callback)
    // has a valid Win32 HWND to post WM_APP messages to.
    private readonly Form _hiddenForm;

    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr hIcon);

    public TrayApp()
    {
        // ── App icon ──────────────────────────────────────────────────────────
        _trayIcon = CreateTrayIcon();

        // ── Hidden pump form ──────────────────────────────────────────────────
        _hiddenForm = new Form
        {
            ShowInTaskbar = false,
            WindowState   = FormWindowState.Minimized,
            FormBorderStyle = FormBorderStyle.None,
            Size = new Size(1, 1),
            Icon = _trayIcon,
        };
        _hiddenForm.Load += (_, _) => _hiddenForm.Hide();
        _hiddenForm.Show(); // creates the HWND
        _hiddenForm.Hide();

        // ── Tray icon ─────────────────────────────────────────────────────────
        var menu = new ContextMenuStrip();
        menu.Items.Add("Set API Key", null, OnSetApiKey);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, OnExit);

        _tray = new NotifyIcon
        {
            Icon             = _trayIcon,
            Text             = "LiteTrans",
            ContextMenuStrip = menu,
            Visible          = true
        };

        // ── Keyboard hook ─────────────────────────────────────────────────────
        _hook = new KeyboardHook();
        _hook.TripleSpaceDetected += OnTripleSpaceDetected;
        _hook.Install();

        Logger.Log($"Hook installed.");
    }

    // ── Icon creation ─────────────────────────────────────────────────────────

    private static Icon CreateTrayIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode      = SmoothingMode.AntiAlias;
        g.TextRenderingHint  = TextRenderingHint.AntiAliasGridFit;

        // Blue rounded-square background
        var bg = Color.FromArgb(0x29, 0x62, 0xFF);
        using var brush = new SolidBrush(bg);
        using var path  = new GraphicsPath();
        int r = 6;
        path.AddArc(0, 0, r * 2, r * 2, 180, 90);
        path.AddArc(32 - r * 2, 0, r * 2, r * 2, 270, 90);
        path.AddArc(32 - r * 2, 32 - r * 2, r * 2, r * 2, 0, 90);
        path.AddArc(0, 32 - r * 2, r * 2, r * 2, 90, 90);
        path.CloseFigure();
        g.FillPath(brush, path);

        // White "T" centered
        using var font = new Font("Segoe UI", 18f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var white = new SolidBrush(Color.White);
        var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString("T", font, white, new RectangleF(0, 1, 32, 32), fmt);

        IntPtr hIcon = bmp.GetHicon();
        var icon = (Icon)Icon.FromHandle(hIcon).Clone();
        DestroyIcon(hIcon);
        return icon;
    }

    // ── Win32 diagnostics ────────────────────────────────────────────────────

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    private static string ForegroundWindowTitle()
    {
        var sb = new StringBuilder(256);
        GetWindowText(GetForegroundWindow(), sb, 256);
        return sb.ToString();
    }

    // ── Translation pipeline ──────────────────────────────────────────────────

    private async void OnTripleSpaceDetected(object? sender, EventArgs e)
    {
        Logger.Log("OnTripleSpaceDetected fired");
        _tray.Text = "LiteTrans";  // reset tooltip

        using var anim = new TranslationAnimation();

        try
        {
            // [Step 1] Yield so hook callback returns and space #3 reaches target app first.
            Logger.Log($"[1] Hook fired. Yielding 30ms. foreground='{ForegroundWindowTitle()}'");
            await Task.Delay(30);

            // [Step 2] Try UI Automation first (no clipboard, works for most apps).
            Logger.Log("[2] Reading text via UI Automation...");
            var (uiaText, uiaMethod) = UiaTextReader.GetFocusedText();
            Logger.Log($"[2] UIA method='{uiaMethod}' len={uiaText?.Length ?? 0}");

            string? sourceText = uiaText?.TrimEnd();

            // [Step 3] Erase the 3 spaces from the input field.
            Logger.Log("[3] Sending 3 backspaces...");
            InputSimulator.SendBackspaces(3);

            if (string.IsNullOrWhiteSpace(sourceText))
            {
                Logger.Log("[3] FAIL: no text found in focused element.");
                ShowBalloon("读取失败", "请确保光标在文字输入框内", ToolTipIcon.Warning);
                return;
            }

            // [Step 4] Check API key.
            AppSettings settings = SettingsManager.Load();
            if (string.IsNullOrWhiteSpace(settings.ApiKey))
            {
                Logger.Log("[4] FAIL: no API key configured.");
                ShowBalloon("未设置 API Key", "右键托盘图标 → Set API Key", ToolTipIcon.Error);
                return;
            }
            Logger.Log("[4] API key OK.");

            // [Step 5] Move caret to end, start animation.
            Logger.Log("[5] Sending End key, starting animation...");
            InputSimulator.SendEnd();
            anim.Start();

            // [Step 6] Call DeepSeek API.
            Logger.Log("[6] Calling DeepSeek...");
            string translated = await DeepSeekClient.TranslateAsync(sourceText, settings.ApiKey);
            Logger.Log($"[6] Got translation: [{translated}]");

            // [Step 7] Write translation back.
            //   Path A — UIA ValuePattern: works in WinUI 3 Notepad and most native apps.
            //            Replaces entire field content directly, no SendInput needed.
            //   Path B — keyboard injection fallback: works in Electron, browsers, Win32.
            //            Erases old text via backspaces then types translation via KEYEVENTF_UNICODE.
            Logger.Log("[7] Stopping animation...");
            await anim.StopAsync();

            Logger.Log("[7] Trying UIA ValuePattern write...");
            var (setOk, setMethod) = UiaTextReader.TrySetFocusedValue(translated);
            Logger.Log($"[7] UIA write: method='{setMethod}' success={setOk}");

            if (!setOk)
            {
                int charsToErase = anim.CharsAdded + sourceText.Length;
                Logger.Log($"[7] Keyboard fallback: erasing {charsToErase} chars, then typing {translated.Length} chars...");
                InputSimulator.SendBackspaces(charsToErase);
                InputSimulator.SendString(translated);
            }
            Logger.Log("[7] Done.");
        }
        catch (Exception ex)
        {
            await anim.StopAsync();
            InputSimulator.SendBackspaces(anim.CharsAdded);
            if (ex is HttpRequestException)
            {
                Logger.Log($"HttpRequestException: {ex.Message}");
                ShowBalloon("网络错误", ex.Message, ToolTipIcon.Error);
            }
            else
            {
                Logger.Log($"Exception: {ex}");
                ShowBalloon("LiteTrans 出错", ex.Message, ToolTipIcon.Error);
            }
        }
    }

    // ── Tray menu actions ─────────────────────────────────────────────────────

    private void OnSetApiKey(object? sender, EventArgs e)
    {
        using var form = new ApiKeyForm();
        form.ShowDialog(_hiddenForm);
    }

    private void OnExit(object? sender, EventArgs e)
    {
        _hook.Uninstall();
        _tray.Visible = false;
        Application.Exit();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void ShowBalloon(string title, string text, ToolTipIcon icon) =>
        _tray.ShowBalloonTip(4000, title, text, icon);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hook.Dispose();
            _tray.Dispose();
            _trayIcon.Dispose();
            _hiddenForm.Dispose();
        }
        base.Dispose(disposing);
    }
}
