using System;
using System.Diagnostics;
using VibrancePlusPlus.Foundations;

namespace VibrancePlusPlus.Presentation.About;

public sealed class AboutDesk : ObservableNode
{
    public const string SourceUrl = "https://github.com/vfleezy/Vibrance-plus-plus";

    public const string ProfileUrl = "https://github.com/vfleezy";

    public const string CommunityUrl = "https://guns.lol/vfleezy";

    public AboutDesk()
    {
        OpenSourceCommand = new RelayAction(() => Visit(SourceUrl));
        OpenProfileCommand = new RelayAction(() => Visit(ProfileUrl));
        JoinCommunityCommand = new RelayAction(() => Visit(CommunityUrl));
    }

    public RelayAction OpenSourceCommand { get; }

    public RelayAction OpenProfileCommand { get; }

    public RelayAction JoinCommunityCommand { get; }

    public string VersionText
    {
        get
        {
            Version? version = typeof(AboutDesk).Assembly.GetName().Version;
            return version is null ? "0.0" : version.Major + "." + version.Minor;
        }
    }

    public void VisitSource() => Visit(SourceUrl);

    private static void Visit(string address)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = address,
                UseShellExecute = true,
            });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
        }
    }
}
