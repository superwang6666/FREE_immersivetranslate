using System.Drawing;
using System.Windows.Forms;

namespace LiteTrans;

/// <summary>
/// A minimal dialog for entering and saving the DeepSeek API key.
/// </summary>
public sealed class ApiKeyForm : Form
{
    private readonly TextBox _keyBox;

    public ApiKeyForm()
    {
        Text = "LiteTrans — DeepSeek API Key";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(400, 110);

        var label = new Label
        {
            Text = "DeepSeek API Key:",
            Left = 12, Top = 12,
            AutoSize = true
        };

        _keyBox = new TextBox
        {
            Left = 12, Top = 34,
            Width = 376,
            PasswordChar = '*',
            Text = SettingsManager.Load().ApiKey
        };

        var saveBtn = new Button
        {
            Text = "Save",
            Left = 210, Top = 70,
            Width = 84,
            DialogResult = DialogResult.OK
        };
        saveBtn.Click += (_, _) =>
            SettingsManager.Save(new AppSettings { ApiKey = _keyBox.Text.Trim() });

        var cancelBtn = new Button
        {
            Text = "Cancel",
            Left = 304, Top = 70,
            Width = 84,
            DialogResult = DialogResult.Cancel
        };

        AcceptButton = saveBtn;
        CancelButton = cancelBtn;

        Controls.AddRange(new Control[] { label, _keyBox, saveBtn, cancelBtn });
    }
}
