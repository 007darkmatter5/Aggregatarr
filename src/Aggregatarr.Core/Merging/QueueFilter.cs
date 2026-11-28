using Aggregatarr.Models;

namespace Aggregatarr.Merging;

public sealed record QueueFilterSelection(IReadOnlySet<Guid> Apps, bool IncludeUnmatched, IReadOnlySet<Guid> Clients)
{
    public static QueueFilterSelection None { get; } = new(new HashSet<Guid>(), false, new HashSet<Guid>());

    public bool HasAppFilter => Apps.Count > 0 || IncludeUnmatched;

    public bool HasClientFilter => Clients.Count > 0;

    public bool IsActive => HasAppFilter || HasClientFilter;
}

public static class QueueFilter
{
    public const string UnmatchedSlug = "unmatched";

    public static IReadOnlyList<QueueItem> Apply(IReadOnlyList<QueueItem> items, QueueFilterSelection selection)
    {
        if (!selection.IsActive)
            return items;

        return items.Where(item => MatchesApp(item, selection) && MatchesClient(item, selection)).ToList();
    }

    public static bool MatchesApp(QueueItem item, QueueFilterSelection selection)
    {
        if (!selection.HasAppFilter)
            return true;

        if (selection.IncludeUnmatched && IsUnmatched(item))
            return true;

        if (item.ArrServiceId is Guid arr && selection.Apps.Contains(arr))
            return true;

        return !item.ClientKind.IsDownloadClient() && selection.Apps.Contains(item.ClientServiceId);
    }

    public static bool MatchesClient(QueueItem item, QueueFilterSelection selection)
    {
        if (!selection.HasClientFilter)
            return true;

        return item.ClientKind.IsDownloadClient() && selection.Clients.Contains(item.ClientServiceId);
    }

    public static bool IsUnmatched(QueueItem item) =>
        item.ClientKind.IsDownloadClient() && item.ArrServiceId is null;

    public static string Slug(string name)
    {
        var buffer = new char[name.Length];
        var length = 0;
        var dash = false;
        foreach (var ch in name.Trim().ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(ch))
            {
                buffer[length++] = ch;
                dash = false;
            }
            else if (!dash && length > 0)
            {
                buffer[length++] = '-';
                dash = true;
            }
        }

        if (length > 0 && buffer[length - 1] == '-')
            length--;

        return length == 0 ? "service" : new string(buffer, 0, length);
    }

    /// <summary>
    /// Stable slugs from display names. A repeated name gets -2, -3, and so on.
    /// </summary>
    public static IReadOnlyDictionary<Guid, string> Slugs(IEnumerable<(Guid Id, string Name)> services)
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var map = new Dictionary<Guid, string>();
        foreach (var service in services.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ThenBy(s => s.Id))
        {
            var root = Slug(service.Name);
            var slug = root;
            var n = 2;
            while (!used.Add(slug))
                slug = root + "-" + n++;
            map[service.Id] = slug;
        }

        return map;
    }

    public static QueueFilterSelection FromSlugs(
        IEnumerable<string>? appValues,
        IEnumerable<string>? clientValues,
        IReadOnlyDictionary<string, Guid> appSlugToId,
        IReadOnlyDictionary<string, Guid> clientSlugToId)
    {
        var apps = new HashSet<Guid>();
        var clients = new HashSet<Guid>();
        var unmatched = false;
        foreach (var token in Tokens(appValues))
        {
            if (token.Equals(UnmatchedSlug, StringComparison.OrdinalIgnoreCase))
                unmatched = true;
            else if (appSlugToId.TryGetValue(token, out var id))
                apps.Add(id);
        }

        foreach (var token in Tokens(clientValues))
        {
            if (clientSlugToId.TryGetValue(token, out var id))
                clients.Add(id);
        }

        return new QueueFilterSelection(apps, unmatched, clients);
    }

    public static string Query(IEnumerable<string> appSlugs, IEnumerable<string> clientSlugs)
    {
        var parts = new List<string>();
        foreach (var slug in appSlugs)
            parts.Add("app=" + Uri.EscapeDataString(slug));
        foreach (var slug in clientSlugs)
            parts.Add("client=" + Uri.EscapeDataString(slug));
        return parts.Count == 0 ? "" : "?" + string.Join("&", parts);
    }

    private static IEnumerable<string> Tokens(IEnumerable<string>? values)
    {
        if (values is null)
            yield break;
        foreach (var value in values)
        {
            if (string.IsNullOrWhiteSpace(value))
                continue;
            foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (part.Length > 0)
                    yield return part;
            }
        }
    }
}
