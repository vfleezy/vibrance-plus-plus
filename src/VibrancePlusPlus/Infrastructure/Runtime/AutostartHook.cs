using System;
using System.IO;
using Microsoft.Win32;

namespace VibrancePlusPlus.Infrastructure.Runtime;

public sealed class AutostartHook
{
    private const string RunBranch = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "VibrancePlusPlus";

    public bool IsEnabled()
    {
        string? registered = Registered();
        string? current = Command();

        if (registered is null || current is null) return false;

        return string.Equals(
            ExecutableOf(registered),
            ExecutableOf(current),
            StringComparison.OrdinalIgnoreCase);
    }

    public bool SetEnabled(bool enabled)
    {
        string? command = Command();

        if (enabled && command is null) return false;

        try
        {
            using RegistryKey? branch = Registry.CurrentUser.CreateSubKey(RunBranch);

            if (branch is null) return false;

            if (enabled)
                branch.SetValue(ValueName, command!, RegistryValueKind.String);
            else
                branch.DeleteValue(ValueName, false);

            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            return false;
        }
    }

    private static string? Registered()
    {
        try
        {
            using RegistryKey? branch = Registry.CurrentUser.OpenSubKey(RunBranch);

            return branch?.GetValue(ValueName) as string;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }

    private static string? Command()
    {
        string? executable = Environment.ProcessPath;

        return string.IsNullOrWhiteSpace(executable)
            ? null
            : "\"" + executable + "\"";
    }

    private static string ExecutableOf(string command)
    {
        ReadOnlySpan<char> text = command.AsSpan().Trim();

        if (text.IsEmpty) return string.Empty;

        if (text[0] == '"')
        {
            int closing = text[1..].IndexOf('"');

            return closing < 0
                ? text[1..].ToString()
                : text[1..(closing + 1)].ToString();
        }

        int gap = text.IndexOf(' ');

        return (gap < 0 ? text : text[..gap]).ToString();
    }
}
