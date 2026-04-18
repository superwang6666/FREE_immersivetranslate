using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace LiteTrans;

/// <summary>
/// Manages the system tray icon and context menu for the MU Awakening generator.
/// </summary>
public sealed class TrayIconManager : IDisposable
{
    private readonly NotifyIcon _tray;
    private readonly Icon _trayIcon;
    private readonly ContextMenuStrip _menu;

    public event EventHandler? SettingsClicked;
    public event EventHandler? ExitClicked;

    public TrayIconManager()
    {
        _trayIcon = CreateTrayIcon();
        _menu = BuildMenu();

        _tray = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = "MU觉醒生成器",
            Visible = true,
            ContextMenuStrip = _menu
        };
    }

    public void ShowBalloon(string title, string text, ToolTipIcon icon) =>
        _tray.ShowBalloonTip(4000, title, text, icon);

    public void SetStatusText(string text) => _tray.Text = text;

    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();

        // Mode label (display only)
        var modeLabel = new ToolStripMenuItem("模式: A-物品命名") { Enabled = false };
        menu.Items.Add(modeLabel);
        menu.Items.Add(new ToolStripSeparator());

        // Mode submenu
        var modeMenu = new ToolStripMenuItem("切换模式");
        var modeA = new ToolStripMenuItem("A — 物品命名", null, (_, _) => SetMode(GenerationMode.ItemName, modeLabel));
        var modeB = new ToolStripMenuItem("B — 技能命名", null, (_, _) => SetMode(GenerationMode.SkillName, modeLabel));
        var modeC = new ToolStripMenuItem("C — 物品描述", null, (_, _) => SetMode(GenerationMode.ItemDescription, modeLabel));
        var modeD = new ToolStripMenuItem("D — 背景故事", null, (_, _) => SetMode(GenerationMode.BackgroundStory, modeLabel));
        var modeE = new ToolStripMenuItem("E — 活动说明", null, (_, _) => SetMode(GenerationMode.ActivityDescription, modeLabel));
        var modeF = new ToolStripMenuItem("F — 功能开启说明", null, (_, _) => SetMode(GenerationMode.FeatureUnlockGuide, modeLabel));
        modeMenu.DropDownItems.AddRange(new ToolStripItem[] { modeA, modeB, modeC, modeD, modeE, modeF });
        menu.Items.Add(modeMenu);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("设置...", null, OnSettingsClicked);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, OnExitClicked);

        // Sync label to persisted mode on open
        menu.Opening += (_, _) =>
        {
            var current = SettingsManager.Load().CurrentMode;
            modeLabel.Text = ModeLabel(current);
        };

        return menu;
    }

    private static string ModeLabel(GenerationMode m) => m switch
    {
        GenerationMode.ItemName => "模式: A-物品命名",
        GenerationMode.SkillName => "模式: B-技能命名",
        GenerationMode.ItemDescription => "模式: C-物品描述",
        GenerationMode.BackgroundStory => "模式: D-背景故事",
        GenerationMode.ActivityDescription => "模式: E-活动说明",
        GenerationMode.FeatureUnlockGuide => "模式: F-功能开启说明",
        _ => "模式: 未知"
    };

    private static void SetMode(GenerationMode mode, ToolStripMenuItem label)
    {
        var s = SettingsManager.Load();
        SettingsManager.Save(s with { CurrentMode = mode });
        label.Text = ModeLabel(mode);
    }

    private void OnSettingsClicked(object? sender, EventArgs e) => SettingsClicked?.Invoke(this, e);
    private void OnExitClicked(object? sender, EventArgs e) => ExitClicked?.Invoke(this, e);

    public void Dispose()
    {
        _tray?.Dispose();
        _trayIcon?.Dispose();
        _menu?.Dispose();
    }

    // ── Tray icon: gold "MU" on dark background ───────────────────────────────

    private static Icon CreateTrayIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);

        g.Clear(Color.FromArgb(64, 64, 64));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        using var font = new Font("Arial", 14, FontStyle.Bold);
        using var brush = new SolidBrush(Color.Gold);
        var text = "MU";
        var size = g.MeasureString(text, font);
        var x = (bmp.Width - size.Width) / 2;
        var y = (bmp.Height - size.Height) / 2;
        g.DrawString(text, font, brush, x, y);

        return Icon.FromHandle(bmp.GetHicon());
    }
}