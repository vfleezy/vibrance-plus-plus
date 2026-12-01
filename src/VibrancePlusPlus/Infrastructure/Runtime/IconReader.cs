using System;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using VibrancePlusPlus.Infrastructure.Platform;

namespace VibrancePlusPlus.Infrastructure.Runtime;

public static class IconReader
{
    private const int Requested = 128;

    public static ImageSource? Grab(string binaryPath)
    {
        if (string.IsNullOrWhiteSpace(binaryPath) || !File.Exists(binaryPath))
            return null;

        IntPtr[] icons = new IntPtr[1];
        int[] identifiers = new int[1];

        int extracted = IconApi.Extract(
            binaryPath, 0, Requested, Requested, icons, identifiers, 1, 0);

        if (extracted <= 0 || icons[0] == IntPtr.Zero) return null;

        try
        {
            BitmapSource image = Imaging.CreateBitmapSourceFromHIcon(
                icons[0],
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());

            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is ArgumentException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
        finally
        {
            IconApi.Release(icons[0]);
        }
    }

    public static string FriendlyName(string binaryPath)
    {
        try
        {
            System.Diagnostics.FileVersionInfo details =
                System.Diagnostics.FileVersionInfo.GetVersionInfo(binaryPath);

            string? name = FirstFilled(details.ProductName, details.FileDescription);

            if (name is not null) return name;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        return Path.GetFileNameWithoutExtension(binaryPath);
    }

    private static string? FirstFilled(string? primary, string? secondary)
    {
        if (!string.IsNullOrWhiteSpace(primary)) return primary.Trim();
        if (!string.IsNullOrWhiteSpace(secondary)) return secondary.Trim();

        return null;
    }
}
