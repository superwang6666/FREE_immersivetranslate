using System.Drawing;
using System.Windows.Forms;

namespace LiteTrans;

/// <summary>
/// Settings dialog: API key, Base URL, model name, default generation mode, and hotkey configuration.
/// </summary>
public sealed class ApiKeyForm : Form
{
    private readonly TextBox      _keyBox;
    private readonly TextBox      _baseUrlBox;
    private readonly TextBox      _modelBox;
    private readonly RadioButton  _modeA;
    private readonly RadioButton  _modeB;
    private readonly RadioButton  _modeC;
    private readonly RadioButton  _modeD;
    private readonly RadioButton  _modeE;
    private readonly RadioButton  _modeF;

    // Hotkey controls
    private readonly CheckBox     _useCustomHotkey;
    private readonly CheckBox     _ctrlCheck;
    private readonly CheckBox     _altCheck;
    private readonly CheckBox     _shiftCheck;
    private readonly CheckBox     _winCheck;
    private readonly ComboBox     _keyCombo;

    public ApiKeyForm()
    {
        Text            = "MU觉醒生成器 — 设置";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox     = false;
        MinimizeBox     = false;
        StartPosition   = FormStartPosition.CenterScreen;
        ClientSize      = new Size(420, 466);  // Extra height for 3 new generation modes

        var s = SettingsManager.Load();

        // ── API Key ──────────────────────────────────────────────────────────
        Controls.Add(new Label { Text = "Claude API Key:", Left = 12, Top = 12, AutoSize = true });
        _keyBox = new TextBox { Left = 12, Top = 30, Width = 396, PasswordChar = '*', Text = s.ApiKey };
        Controls.Add(_keyBox);

        // ── Base URL ─────────────────────────────────────────────────────────
        Controls.Add(new Label { Text = "Base URL（留空使用官方，内网填转发地址）:", Left = 12, Top = 62, AutoSize = true });
        _baseUrlBox = new TextBox { Left = 12, Top = 80, Width = 396, Text = s.BaseUrl };
        Controls.Add(_baseUrlBox);

        // ── Model ─────────────────────────────────────────────────────────────
        Controls.Add(new Label { Text = "模型（Model）:", Left = 12, Top = 112, AutoSize = true });
        _modelBox = new TextBox { Left = 12, Top = 130, Width = 396, Text = s.ModelName };
        Controls.Add(_modelBox);

        // ── Mode ──────────────────────────────────────────────────────────────
        Controls.Add(new Label { Text = "默认生成模式:", Left = 12, Top = 162, AutoSize = true });

        _modeA = new RadioButton { Text = "A — 物品命名（3-6字，含卓越/龙王等词根）", Left = 20, Top = 180, Width = 380, Checked = s.CurrentMode == GenerationMode.ItemName };
        _modeB = new RadioButton { Text = "B — 技能命名（3-6字，动感有力）",           Left = 20, Top = 202, Width = 380, Checked = s.CurrentMode == GenerationMode.SkillName };
        _modeC = new RadioButton { Text = "C — 物品描述（一句话，30字内，史诗感）",   Left = 20, Top = 224, Width = 380, Checked = s.CurrentMode == GenerationMode.ItemDescription };
        _modeD = new RadioButton { Text = "D — 背景故事（80-150字，史诗传说）",       Left = 20, Top = 246, Width = 380, Checked = s.CurrentMode == GenerationMode.BackgroundStory };
        _modeE = new RadioButton { Text = "E — 活动说明（40-80字，活动公告）",         Left = 20, Top = 268, Width = 380, Checked = s.CurrentMode == GenerationMode.ActivityDescription };
        _modeF = new RadioButton { Text = "F — 功能开启说明（30-60字，新功能引导）",   Left = 20, Top = 290, Width = 380, Checked = s.CurrentMode == GenerationMode.FeatureUnlockGuide };
        Controls.AddRange(new Control[] { _modeA, _modeB, _modeC, _modeD, _modeE, _modeF });

        // ── Hotkey Configuration ──────────────────────────────────────────────
        Controls.Add(new Label { Text = "快捷键设置:", Left = 12, Top = 322, AutoSize = true });

        _useCustomHotkey = new CheckBox { Text = "使用自定义快捷键", Left = 20, Top = 340, Width = 150, Checked = s.UseCustomHotkey };
        _useCustomHotkey.CheckedChanged += OnUseCustomHotkeyChanged;
        Controls.Add(_useCustomHotkey);

        // Modifier checkboxes
        _ctrlCheck = new CheckBox { Text = "Ctrl", Left = 40, Top = 362, Width = 60, Checked = s.HotkeyModifiers.HasFlag(HotkeyModifier.Control), Enabled = s.UseCustomHotkey };
        _altCheck = new CheckBox { Text = "Alt", Left = 110, Top = 362, Width = 50, Checked = s.HotkeyModifiers.HasFlag(HotkeyModifier.Alt), Enabled = s.UseCustomHotkey };
        _shiftCheck = new CheckBox { Text = "Shift", Left = 170, Top = 362, Width = 60, Checked = s.HotkeyModifiers.HasFlag(HotkeyModifier.Shift), Enabled = s.UseCustomHotkey };
        _winCheck = new CheckBox { Text = "Win", Left = 240, Top = 362, Width = 50, Checked = s.HotkeyModifiers.HasFlag(HotkeyModifier.Win), Enabled = s.UseCustomHotkey };
        Controls.AddRange(new Control[] { _ctrlCheck, _altCheck, _shiftCheck, _winCheck });

        // Key selection
        Controls.Add(new Label { Text = "+", Left = 300, Top = 365, AutoSize = true });
        _keyCombo = new ComboBox { Left = 320, Top = 362, Width = 80, Enabled = s.UseCustomHotkey, DropDownStyle = ComboBoxStyle.DropDownList };
        PopulateKeyCombo();
        _keyCombo.SelectedItem = s.HotkeyKeyName;
        Controls.Add(_keyCombo);

        // ── Buttons ───────────────────────────────────────────────────────────
        var saveBtn = new Button { Text = "保存", Left = 228, Top = 404, Width = 84, DialogResult = DialogResult.OK };
        saveBtn.Click += (_, _) =>
        {
            var mode = _modeA.Checked ? GenerationMode.ItemName
                     : _modeB.Checked ? GenerationMode.SkillName
                     : _modeC.Checked ? GenerationMode.ItemDescription
                     : _modeD.Checked ? GenerationMode.BackgroundStory
                     : _modeE.Checked ? GenerationMode.ActivityDescription
                     : GenerationMode.FeatureUnlockGuide;

            var modifiers = HotkeyModifier.None;
            if (_ctrlCheck.Checked) modifiers |= HotkeyModifier.Control;
            if (_altCheck.Checked) modifiers |= HotkeyModifier.Alt;
            if (_shiftCheck.Checked) modifiers |= HotkeyModifier.Shift;
            if (_winCheck.Checked) modifiers |= HotkeyModifier.Win;

            var hotkeyKey = _keyCombo.SelectedItem?.ToString() ?? "D3";

            SettingsManager.Save(new AppSettings
            {
                ApiKey      = _keyBox.Text.Trim(),
                BaseUrl     = _baseUrlBox.Text.Trim(),
                ModelName   = _modelBox.Text.Trim(),
                CurrentMode = mode,
                UseCustomHotkey = _useCustomHotkey.Checked,
                HotkeyModifiers = modifiers,
                HotkeyKeyName = hotkeyKey,
            });
        };

        var cancelBtn = new Button { Text = "取消", Left = 324, Top = 404, Width = 84, DialogResult = DialogResult.Cancel };

        AcceptButton = saveBtn;
        CancelButton = cancelBtn;
        Controls.AddRange(new Control[] { saveBtn, cancelBtn });
    }

    private void PopulateKeyCombo()
    {
        // Add common hotkey keys (A-Z, 0-9, F1-F12)
        for (char c = 'A'; c <= 'Z'; c++)
            _keyCombo.Items.Add(c.ToString());

        for (char c = '0'; c <= '9'; c++)
            _keyCombo.Items.Add(c.ToString());

        for (int i = 1; i <= 12; i++)
            _keyCombo.Items.Add($"F{i}");

        // Add some special keys
        _keyCombo.Items.AddRange(new string[] { "Space", "Enter", "Tab", "Escape", "Delete", "Insert", "Home", "End", "PageUp", "PageDown" });
    }

    private void OnUseCustomHotkeyChanged(object? sender, EventArgs e)
    {
        bool enabled = _useCustomHotkey.Checked;
        _ctrlCheck.Enabled = enabled;
        _altCheck.Enabled = enabled;
        _shiftCheck.Enabled = enabled;
        _winCheck.Enabled = enabled;
        _keyCombo.Enabled = enabled;
    }
}
