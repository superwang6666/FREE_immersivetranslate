using System;
using System.IO;

namespace LiteTrans;

public static class Logger
{
    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "litrans_debug.txt");

    public static void Log(string msg)
    {
        try
        {
            File.AppendAllText(LogPath, $"{DateTime.Now:HH:mm:ss.fff}  {msg}\n");
        }
        catch { }
    }
}
