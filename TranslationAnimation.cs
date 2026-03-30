using System;
using System.Threading;
using System.Threading.Tasks;

namespace LiteTrans;

/// <summary>
/// Appends a bouncing three-dot indicator (e.g. "●○○" → "○●○" → "○○●")
/// after the cursor position to signal that translation is in progress.
///
/// Usage:
///   var anim = new TranslationAnimation();
///   anim.Start();          // types the initial frame
///   ...await API call...
///   await anim.StopAsync(); // waits for animation to end cleanly
///   // then write the translation via UIA ValuePattern or SendString
/// </summary>
public sealed class TranslationAnimation : IDisposable
{
    // Three frames of equal width that cycle to give a "bouncing dot" effect.
    private static readonly string[] Frames = { "●○○", "○●○", "○○●" };

    // Space typed before the dots to separate them from the source text.
    private const string Prefix = " ";

    private bool _started;

    // Total chars injected into the text field (prefix + one frame).
    // Returns 0 if Start() was never called, so error cleanup never sends spurious backspaces.
    public int CharsAdded => _started ? Prefix.Length + Frames[0].Length : 0;

    private readonly CancellationTokenSource _cts = new();
    private Task? _animTask;

    /// <summary>
    /// Types the first animation frame and starts the background cycling loop.
    /// Call from the UI thread after moving the caret to the end of the text.
    /// </summary>
    public void Start()
    {
        _started = true;
        InputSimulator.SendString(Prefix + Frames[0]);
        _animTask = CycleAsync(_cts.Token);
    }

    private static async Task CycleAsync(CancellationToken ct)
    {
        int frameIndex = 0;

        while (true)
        {
            try
            {
                await Task.Delay(400, ct);
            }
            catch (OperationCanceledException)
            {
                return; // clean exit — caller is responsible for removing the chars
            }

            // Erase the current frame and write the next one.
            int nextIndex = (frameIndex + 1) % Frames.Length;
            InputSimulator.SendBackspaces(Frames[frameIndex].Length);
            InputSimulator.SendString(Frames[nextIndex]);
            frameIndex = nextIndex;
        }
    }

    /// <summary>
    /// Cancels the animation and waits for the background task to exit.
    /// Must be awaited before sending further input to the text field.
    /// </summary>
    public async Task StopAsync()
    {
        _cts.Cancel();
        if (_animTask != null)
            await _animTask; // wait for the cycling loop to return cleanly
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
    }
}
