using System;
using System.Windows.Automation;

namespace LiteTrans;

/// <summary>
/// Reads text from the currently focused UI element using Windows UI Automation.
/// Works with any accessible app: Win32, WinUI 3, WPF, Electron, browsers, etc.
/// Does NOT touch the clipboard at all.
/// </summary>
public static class UiaTextReader
{
    /// <summary>
    /// Replaces the entire content of the focused element using ValuePattern.
    /// Returns (true, method) on success, (false, reason) on failure.
    /// </summary>
    public static (bool success, string method) TrySetFocusedValue(string value)
    {
        try
        {
            AutomationElement? focused = AutomationElement.FocusedElement;
            if (focused == null) return (false, "no focused element");

            if (focused.TryGetCurrentPattern(ValuePattern.Pattern, out object vpObj))
            {
                ((ValuePattern)vpObj).SetValue(value);
                return (true, "ValuePattern");
            }
            return (false, "no ValuePattern");
        }
        catch (Exception ex)
        {
            return (false, $"exception: {ex.Message}");
        }
    }

    /// <summary>
    /// Returns the full text content of the currently focused element, or null if unavailable.
    /// Must be called from the STA thread.
    /// </summary>
    public static (string? text, string method) GetFocusedText()
    {
        try
        {
            AutomationElement? focused = AutomationElement.FocusedElement;
            if (focused == null)
                return (null, "no focused element");

            // TextPattern — works for multi-line editors, rich text, browsers
            if (focused.TryGetCurrentPattern(TextPattern.Pattern, out object textPatternObj))
            {
                var tp = (TextPattern)textPatternObj;
                string text = tp.DocumentRange.GetText(-1);
                return (text, "TextPattern");
            }

            // ValuePattern — works for single-line inputs (HTML <input>, Win32 Edit)
            if (focused.TryGetCurrentPattern(ValuePattern.Pattern, out object valuePatternObj))
            {
                string text = ((ValuePattern)valuePatternObj).Current.Value;
                return (text, "ValuePattern");
            }

            return (null, "no supported pattern");
        }
        catch (Exception ex)
        {
            return (null, $"exception: {ex.Message}");
        }
    }
}
