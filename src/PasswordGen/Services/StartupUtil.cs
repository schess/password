using System;
using Microsoft.Win32;

namespace PasswordGen;

/// <summary>
/// Автозапуск вместе с Windows через раздел реестта HKCU\...\CurrentVersion\Run.
/// Прав доступа не требует (HKCU), снимается так же просто, как ставится.
/// </summary>
public static class StartupUtil
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "PasswordGen";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        return key?.GetValue(ValueName) != null;
    }

    public static void Set(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        if (enabled)
            key.SetValue(ValueName, "\"" + Environment.ProcessPath + "\"");
        else
            key.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
