namespace Aggregatarr.Models;

public enum ServiceKind
{
    Sonarr,
    Radarr,
    Lidarr,
    Prowlarr,
    Bazarr,
    QBittorrent,
    Sabnzbd
}

public static class ServiceKindInfo
{
    public static string DisplayName(this ServiceKind kind) => kind switch
    {
        ServiceKind.QBittorrent => "qBittorrent",
        ServiceKind.Sabnzbd => "SABnzbd",
        _ => kind.ToString()
    };

    public static bool UsesApiKey(this ServiceKind kind) => true;

    /// <summary>
    /// qBittorrent 5.2+ accepts an API key instead of a WebUI username and password.
    /// Every other app still requires a key.
    /// </summary>
    public static bool RequiresApiKey(this ServiceKind kind) => kind != ServiceKind.QBittorrent;

    public static bool UsesPassword(this ServiceKind kind) => kind == ServiceKind.QBittorrent;

    public static int DefaultPort(this ServiceKind kind) => kind switch
    {
        ServiceKind.Sonarr => 8989,
        ServiceKind.Radarr => 7878,
        ServiceKind.Lidarr => 8686,
        ServiceKind.Prowlarr => 9696,
        ServiceKind.Bazarr => 6767,
        ServiceKind.QBittorrent => 8080,
        ServiceKind.Sabnzbd => 8080,
        _ => 80
    };

    public static string CredentialHint(this ServiceKind kind) => kind switch
    {
        ServiceKind.Sonarr => "Sonarr → Settings → General → Security → API Key.",
        ServiceKind.Radarr => "Radarr → Settings → General → Security → API Key.",
        ServiceKind.Lidarr => "Lidarr → Settings → General → Security → API Key.",
        ServiceKind.Prowlarr => "Prowlarr → Settings → General → Security → API Key.",
        ServiceKind.Bazarr => "Bazarr → Settings → General → Security → API Key.",
        ServiceKind.QBittorrent => "Use an API key or a WebUI username and password. qBittorrent 5.2 or newer: Options → WebUI → API Key. Older versions use the WebUI username and password.",
        ServiceKind.Sabnzbd => "SABnzbd → Settings → General → Security → API Key. Sent as the apikey query parameter. SABnzbd ignores the X-Api-Key header.",
        _ => ""
    };

    public static bool IsDownloadClient(this ServiceKind kind) =>
        kind is ServiceKind.QBittorrent or ServiceKind.Sabnzbd;

    public static bool IsLibraryApp(this ServiceKind kind) =>
        kind is ServiceKind.Sonarr or ServiceKind.Radarr or ServiceKind.Lidarr;

    public static bool HasCalendar(this ServiceKind kind) =>
        kind is ServiceKind.Sonarr or ServiceKind.Radarr or ServiceKind.Lidarr;

    public static bool CanSearchMissing(this ServiceKind kind) =>
        kind is ServiceKind.Sonarr or ServiceKind.Radarr or ServiceKind.Lidarr;
}
