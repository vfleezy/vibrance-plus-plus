using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace VibrancePlusPlus.Infrastructure.Updates;

public static class UpdateService
{
    private const string LatestRelease =
        "https://api.github.com/repos/vfleezy/vibrance-plus-plus/releases/latest";

    private static readonly HttpClient Client = CreateClient();

    private static readonly JsonSerializerOptions Shape = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public static async Task CheckAsync(
        Func<Version, Action?>? present,
        Action restart,
        Action<string>? failed = null)
    {
        string? executable = Environment.ProcessPath;

        if (string.IsNullOrWhiteSpace(executable) ||
            !string.Equals(Path.GetFileName(executable), "VibrancePlusPlus.exe",
                StringComparison.OrdinalIgnoreCase))
            return;

        CleanStaleStaging();

        string staging = Path.Combine(
            Path.GetTempPath(),
            "VibrancePlusPlus",
            "update-" + Guid.NewGuid().ToString("N"));

        bool handedOff = false;
        Action? dismiss = null;
        string? failure = null;
        string? cleanup = null;

        try
        {
            using HttpResponseMessage response = await Client.GetAsync(LatestRelease);

            if (!response.IsSuccessStatusCode) return;

            await using Stream payload = await response.Content.ReadAsStreamAsync();
            Release? release = await JsonSerializer.DeserializeAsync<Release>(payload, Shape);
            Version? latest = VersionFrom(release?.TagName);
            Version current = Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(1, 0, 0);

            if (latest is null || latest <= current) return;

            Asset? asset = SelectAsset(release?.Assets);

            if (asset?.DownloadUrl is null)
            {
                failure = "This GitHub release has no ZIP or RAR asset.";
                return;
            }

            dismiss = present?.Invoke(latest);

            Directory.CreateDirectory(staging);
            string archive = Path.Combine(staging, "update" + ExtensionOf(asset.Name));
            await DownloadAsync(asset.DownloadUrl, archive);

            string files = Path.Combine(staging, "files");
            Directory.CreateDirectory(files);
            Unpack(archive, files);

            string source = RootOf(files);

            if (!File.Exists(Path.Combine(source, "VibrancePlusPlus.exe")))
            {
                failure = "The update package does not contain VibrancePlusPlus.exe.";
                return;
            }

            Version? packaged = PayloadVersion(source);

            if (packaged is null || packaged < latest)
            {
                failure = "The update package contains version " +
                          (packaged is null ? "unknown" : Short(packaged)) +
                          ", not " + Short(latest) + ". Rebuild the release with the new version.";
                return;
            }

            string target = Path.Combine(
                DesktopFolder(),
                "Vibrance ++ " + Short(latest));

            if (!EnsureFolder(target))
            {
                failure = "The Desktop update folder could not be created.";
                return;
            }

            if (!CanWrite(target))
            {
                failure = "The Desktop update folder is not writable.";
                return;
            }

            string script = Path.Combine(staging, "apply-update.bat");
            cleanup = Path.Combine(
                Path.GetTempPath(),
                "VibrancePlusPlus",
                "cleanup-" + Guid.NewGuid().ToString("N") + ".bat");
            File.WriteAllText(
                script,
                Helper(source, target, Environment.ProcessId, executable!, cleanup),
                new UTF8Encoding(false));
            File.WriteAllText(
                cleanup,
                CleanupHelper(),
                new UTF8Encoding(false));

            ProcessStartInfo runner = new()
            {
                FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                Arguments = "/d /c \"\"" + script + "\"\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = target,
            };

            if (Process.Start(runner) is null)
            {
                failure = "The update helper could not be started.";
                return;
            }

            handedOff = true;
            restart();
        }
        catch (Exception ex) when (ex is HttpRequestException
                                   or TaskCanceledException
                                   or IOException
                                   or UnauthorizedAccessException
                                   or JsonException
                                   or InvalidDataException
                                   or NotSupportedException
                                   or ArgumentException
                                   or InvalidOperationException
                                   or System.ComponentModel.Win32Exception)
        {
        }
        finally
        {
            if (!handedOff)
            {
                dismiss?.Invoke();

                if (failure is not null) failed?.Invoke(failure);

                TryDelete(staging);
                TryDeleteFile(cleanup);
            }
        }
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("VibrancePlusPlus");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    private static Version? VersionFrom(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return null;

        string value = tag.Trim();

        if (value.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            value = value[1..];

        int suffix = value.IndexOf('-');

        if (suffix >= 0) value = value[..suffix];

        return Version.TryParse(value, out Version? version) ? version : null;
    }

    private static Asset? SelectAsset(IReadOnlyList<Asset>? assets)
    {
        if (assets is null) return null;

        return assets.FirstOrDefault(asset => IsArchive(asset, ".zip", true))
               ?? assets.FirstOrDefault(asset => IsArchive(asset, ".zip", false))
               ?? assets.FirstOrDefault(asset => IsArchive(asset, ".rar", true))
               ?? assets.FirstOrDefault(asset => IsArchive(asset, ".rar", false));
    }

    private static bool IsArchive(Asset asset, string extension, bool windowsOnly)
    {
        if (asset.Name is null) return false;
        if (!asset.Name.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) return false;

        return !windowsOnly || asset.Name.Contains("win", StringComparison.OrdinalIgnoreCase);
    }

    private static string Short(Version version) => version.Major + "." + version.Minor;

    private static string ExtensionOf(string? name)
    {
        if (name is null) return ".zip";

        return name.EndsWith(".rar", StringComparison.OrdinalIgnoreCase) ? ".rar" : ".zip";
    }

    private static async Task DownloadAsync(string url, string path)
    {
        using HttpResponseMessage response =
            await Client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);

        response.EnsureSuccessStatusCode();

        await using Stream input = await response.Content.ReadAsStreamAsync();
        await using FileStream output =
            new(path, FileMode.Create, FileAccess.Write, FileShare.None);

        await input.CopyToAsync(output);
    }

    private static void Unpack(string archive, string files)
    {
        if (archive.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            ZipFile.ExtractToDirectory(archive, files, true);
            return;
        }

        string tar = Path.Combine(Environment.SystemDirectory, "tar.exe");

        if (!File.Exists(tar)) throw new NotSupportedException();

        ProcessStartInfo extraction = new()
        {
            FileName = tar,
            Arguments = "-xf " + Argument(archive) + " -C " + Argument(files),
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
        };

        using Process? process = Process.Start(extraction);

        if (process is null) throw new InvalidDataException();

        if (!process.WaitForExit(60000))
        {
            try
            {
                process.Kill();
            }
            catch
            {
            }

            throw new InvalidDataException();
        }

        if (process.ExitCode != 0) throw new InvalidDataException();
    }

    private static string RootOf(string folder)
    {
        string[] entries = Directory.GetFileSystemEntries(folder);

        return entries.Length == 1 && Directory.Exists(entries[0])
            ? entries[0]
            : folder;
    }

    private static Version? PayloadVersion(string source)
    {
        string dll = Path.Combine(source, "VibrancePlusPlus.dll");
        string exe = Path.Combine(source, "VibrancePlusPlus.exe");
        string candidate = File.Exists(dll) ? dll : exe;

        try
        {
            return AssemblyName.GetAssemblyName(candidate).Version;
        }
        catch (Exception ex) when (ex is IOException
                                   or UnauthorizedAccessException
                                   or BadImageFormatException
                                   or FileLoadException)
        {
            return null;
        }
    }

    private static string DesktopFolder()
    {
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

        if (!string.IsNullOrWhiteSpace(desktop)) return desktop;

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Desktop");
    }

    private static bool EnsureFolder(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static bool CanWrite(string folder)
    {
        try
        {
            string probe = Path.Combine(folder, ".vpp-update-" + Guid.NewGuid().ToString("N"));

            using (File.Create(probe))
            {
            }

            File.Delete(probe);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string Helper(
        string source,
        string target,
        int processId,
        string fallback,
        string cleanup)
    {
        string exe = Path.Combine(target, "VibrancePlusPlus.exe");
        string oldFolder = Path.GetDirectoryName(fallback) ?? target;
        bool removeOld = !string.Equals(
            Path.GetFullPath(fallback),
            Path.GetFullPath(exe),
            StringComparison.OrdinalIgnoreCase);

        string[] lines =
        {
            "@echo off",
            "setlocal EnableExtensions",
            "set \"OLD_PID=" + processId + "\"",
            "set \"SOURCE=" + source + "\"",
            "set \"TARGET=" + target + "\"",
            "set \"EXE=" + exe + "\"",
            "set \"FALLBACK=" + fallback + "\"",
            "set \"OLDDIR=" + oldFolder + "\"",
            "set \"CLEANUP=" + cleanup + "\"",
            "set \"REMOVE_OLD=" + (removeOld ? "1" : "0") + "\"",
            "set \"TRIES=0\"",
            ":wait",
            "tasklist /FI \"PID eq %OLD_PID%\" 2>NUL | findstr /C:\"%OLD_PID%\" >NUL",
            "if errorlevel 1 goto copy",
            "set /a TRIES+=1",
            "if %TRIES% GEQ 15 goto kill",
            "ping -n 2 127.0.0.1 >NUL",
            "goto wait",
            ":kill",
            "taskkill /PID %OLD_PID% /F >NUL 2>&1",
            ":copy",
            "if not exist \"%TARGET%\" mkdir \"%TARGET%\"",
            "xcopy \"%SOURCE%\\*\" \"%TARGET%\\\" /E /I /Y >NUL",
            "if errorlevel 1 goto fail",
            "if not exist \"%EXE%\" goto fail",
            "ping -n 2 127.0.0.1 >NUL",
            "start \"\" /D \"%TARGET%\" \"%EXE%\"",
            "if errorlevel 1 goto fail",
            "ping -n 2 127.0.0.1 >NUL",
            "if not \"%REMOVE_OLD%\"==\"1\" goto cleanup",
            "call :removeold",
            "goto cleanup",
            ":removeold",
            "set \"DELTRIES=0\"",
            ":delold",
            "if not exist \"%FALLBACK%\" goto oldfiles",
            "set /a DELTRIES+=1",
            "if %DELTRIES% GEQ 10 goto oldfiles",
            "attrib -r -h -s \"%FALLBACK%\" >NUL 2>&1",
            "del /f /q \"%FALLBACK%\" >NUL 2>&1",
            "ping -n 2 127.0.0.1 >NUL",
            "goto delold",
            ":oldfiles",
            "for %%F in (\"%OLDDIR%\\VibrancePlusPlus.*\") do if exist \"%%~fF\" del /f /q \"%%~fF\" >NUL 2>&1",
            "rd \"%OLDDIR%\" >NUL 2>&1",
            "exit /b",
            ":fail",
            "echo The update could not be copied.",
            "if exist \"%FALLBACK%\" start \"\" /D \"%OLDDIR%\" \"%FALLBACK%\"",
            ":cleanup",
            "for %%S in (\"%~dp0.\") do set \"STAGE=%%~fS\"",
            "rd /s /q \"%SOURCE%\" >NUL 2>&1",
            "del /f /q \"%~dp0update.*\" >NUL 2>&1",
            "if exist \"%CLEANUP%\" start \"\" /b \"%COMSPEC%\" /d /c \"\"%CLEANUP%\" \"%STAGE%\"\"",
            "del \"%~f0\" >NUL 2>&1",
            "rd /s /q \"%~dp0\" >NUL 2>&1",
            "exit /b",
        };

        return string.Join(Environment.NewLine, lines);
    }

    private static string CleanupHelper()
    {
        string[] lines =
        {
            "@echo off",
            "setlocal EnableExtensions",
            "ping -n 3 127.0.0.1 >NUL",
            "if exist \"%~1\" rd /s /q \"%~1\" >NUL 2>&1",
            "del \"%~f0\" >NUL 2>&1",
            "exit /b",
        };

        return string.Join(Environment.NewLine, lines);
    }

    private static void CleanStaleStaging()
    {
        string root = Path.Combine(Path.GetTempPath(), "VibrancePlusPlus");

        if (!Directory.Exists(root)) return;

        try
        {
            foreach (string folder in Directory.EnumerateDirectories(root, "update-*"))
            {
                try
                {
                    if (DateTime.UtcNow - Directory.GetLastWriteTimeUtc(folder) <
                        TimeSpan.FromMinutes(2)) continue;

                    Directory.Delete(folder, true);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }

            foreach (string file in Directory.EnumerateFiles(root, "cleanup-*.bat"))
            {
                try
                {
                    if (DateTime.UtcNow - File.GetLastWriteTimeUtc(file) <
                        TimeSpan.FromMinutes(2)) continue;

                    File.Delete(file);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static void TryDeleteFile(string? file)
    {
        if (string.IsNullOrWhiteSpace(file)) return;

        try
        {
            if (File.Exists(file)) File.Delete(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static string Argument(string value) => "\"" + value.Replace("\"", "\\\"") + "\"";

    private static void TryDelete(string folder)
    {
        try
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private sealed class Release
    {
        [JsonPropertyName("tag_name")]
        public string? TagName { get; set; }

        [JsonPropertyName("assets")]
        public List<Asset>? Assets { get; set; }
    }

    private sealed class Asset
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("browser_download_url")]
        public string? DownloadUrl { get; set; }
    }
}
