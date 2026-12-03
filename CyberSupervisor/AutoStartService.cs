using System;
using Microsoft.Win32;

namespace CyberSupervisor;

internal static class AutoStartService
{
    private const string RunKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "CyberSupervisor";

    /// <summary>检查是否已为当前程序路径开启开机自启</summary>
    public static bool IsEnabled()
    {
        string? exePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exePath)) return false;

        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        string? stored = key?.GetValue(ValueName) as string;
        if (string.IsNullOrWhiteSpace(stored)) return false;

        return string.Equals(stored.Trim('"'), exePath, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>一键开启或关闭开机自启</summary>
    public static bool SetEnabled(bool enable)
    {
        string? exePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exePath)) return false;

        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
            if (key is null) return false;

            if (enable)
                key.SetValue(ValueName, $"\"{exePath}\"");
            else
                key.DeleteValue(ValueName, throwOnMissingValue: false);

            return true;
        }
        catch
        {
            return false;
        }
    }
}