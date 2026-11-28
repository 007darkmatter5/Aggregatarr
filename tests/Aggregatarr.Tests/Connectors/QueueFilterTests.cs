using Aggregatarr.Merging;
using Aggregatarr.Models;

namespace Aggregatarr.Tests.Connectors;

public sealed class QueueFilterTests
{
    private static readonly Guid SonarrA = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid SonarrB = Guid.Parse("10000000-0000-0000-0000-000000000011");
    private static readonly Guid Radarr = Guid.Parse("10000000-0000-0000-0000-000000000002");
    private static readonly Guid Qbit = Guid.Parse("10000000-0000-0000-0000-000000000006");
    private static readonly Guid Sab = Guid.Parse("10000000-0000-0000-0000-000000000007");

    [Fact]
    public void No_selection_returns_every_item()
    {
        var items = Sample();
        Assert.Equal(items.Count, QueueFilter.Apply(items, QueueFilterSelection.None).Count);
    }

    [Fact]
    public void App_chips_are_or_and_keep_two_sonarrs_apart()
    {
        var items = Sample();
        var onlyA = QueueFilter.Apply(items, new QueueFilterSelection(new HashSet<Guid> { SonarrA }, false, new HashSet<Guid>()));
        Assert.Equal(new[] { "A on qBit", "A import" }, onlyA.Select(i => i.Title));

        var both = QueueFilter.Apply(items, new QueueFilterSelection(new HashSet<Guid> { SonarrA, SonarrB }, false, new HashSet<Guid>()));
        Assert.Equal(3, both.Count);
        Assert.Contains(both, i => i.Title == "B on SAB");
        Assert.DoesNotContain(both, i => i.Title == "Movie on qBit");
    }

    [Fact]
    public void Client_and_app_combine_with_and()
    {
        var items = Sample();
        var selection = new QueueFilterSelection(new HashSet<Guid> { SonarrA }, false, new HashSet<Guid> { Qbit });
        var filtered = QueueFilter.Apply(items, selection);
        var only = Assert.Single(filtered);
        Assert.Equal("A on qBit", only.Title);
    }

    [Fact]
    public void Unmatched_is_separate_from_a_named_app()
    {
        var items = Sample();
        var sonarr = QueueFilter.Apply(items, new QueueFilterSelection(new HashSet<Guid> { SonarrA }, false, new HashSet<Guid>()));
        Assert.DoesNotContain(sonarr, i => i.Title == "Manual iso");

        var unmatched = QueueFilter.Apply(items, new QueueFilterSelection(new HashSet<Guid>(), true, new HashSet<Guid>()));
        var only = Assert.Single(unmatched);
        Assert.Equal("Manual iso", only.Title);

        var either = QueueFilter.Apply(items, new QueueFilterSelection(new HashSet<Guid> { Radarr }, true, new HashSet<Guid> { Qbit }));
        Assert.Equal(new[] { "Movie on qBit", "Manual iso" }, either.Select(i => i.Title));
    }

    [Fact]
    public void Client_filter_hides_arr_only_imports()
    {
        var items = Sample();
        var qbit = QueueFilter.Apply(items, new QueueFilterSelection(new HashSet<Guid>(), false, new HashSet<Guid> { Qbit }));
        Assert.DoesNotContain(qbit, i => i.Title == "A import");
        Assert.Contains(qbit, i => i.Title == "Manual iso");
        Assert.Contains(qbit, i => i.Title == "A on qBit");
    }

    [Fact]
    public void Slugs_follow_the_display_name_and_stay_unique()
    {
        Assert.Equal("sonarr-4k", QueueFilter.Slug("Sonarr 4K"));
        Assert.Equal("qbittorrent", QueueFilter.Slug("qBittorrent"));

        var slugs = QueueFilter.Slugs(
        [
            (SonarrB, "Sonarr"),
            (SonarrA, "Sonarr"),
            (Qbit, "qBittorrent")
        ]);

        Assert.Equal("qbittorrent", slugs[Qbit]);
        Assert.Equal(2, slugs.Values.Count(s => s.StartsWith("sonarr", StringComparison.Ordinal)));
        Assert.NotEqual(slugs[SonarrA], slugs[SonarrB]);
    }

    [Fact]
    public void Query_round_trips_slugs_including_unmatched()
    {
        var slugToId = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase)
        {
            ["sonarr-4k"] = SonarrA,
            ["qbittorrent"] = Qbit
        };

        var selection = QueueFilter.FromSlugs(["sonarr-4k", "unmatched"], ["qbittorrent"], slugToId, slugToId);
        Assert.Contains(SonarrA, selection.Apps);
        Assert.True(selection.IncludeUnmatched);
        Assert.Contains(Qbit, selection.Clients);

        var query = QueueFilter.Query(["sonarr-4k", QueueFilter.UnmatchedSlug], ["qbittorrent"]);
        Assert.Equal("?app=sonarr-4k&app=unmatched&client=qbittorrent", query);

        var comma = QueueFilter.FromSlugs(["sonarr-4k,unmatched"], ["qbittorrent"], slugToId, slugToId);
        Assert.True(comma.IncludeUnmatched);
        Assert.Contains(SonarrA, comma.Apps);
    }

    private static List<QueueItem> Sample() =>
    [
        Item("A on qBit", Qbit, ServiceKind.QBittorrent, SonarrA),
        Item("B on SAB", Sab, ServiceKind.Sabnzbd, SonarrB),
        Item("Movie on qBit", Qbit, ServiceKind.QBittorrent, Radarr),
        Item("Manual iso", Qbit, ServiceKind.QBittorrent, null),
        Item("A import", SonarrA, ServiceKind.Sonarr, SonarrA)
    ];

    private static QueueItem Item(string title, Guid clientId, ServiceKind clientKind, Guid? arr) => new()
    {
        Key = title,
        Title = title,
        ClientName = clientKind.DisplayName(),
        ClientKind = clientKind,
        ClientServiceId = clientId,
        ArrServiceId = arr,
        State = "Downloading",
        CanPause = clientKind.IsDownloadClient()
    };
}
