using System.Net;
using System.Text.RegularExpressions;
using Aggregatarr.Models;
using Aggregatarr.Web.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Aggregatarr.Tests;

public sealed class QueueChipMarkupTests
{
    [Fact]
    public async Task Queue_markup_has_chip_classes_and_stylesheets_are_versioned()
    {
        await using var factory = new SlowPollFactory();
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var anonCss = await client.GetAsync("/css/app.css");
        var anonBody = await anonCss.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, anonCss.StatusCode);
        Assert.Equal("text/css", anonCss.Content.Headers.ContentType?.MediaType);
        Assert.Contains("button.queue-chip", anonBody);
        Assert.Contains("no-cache", anonCss.Headers.CacheControl?.ToString() ?? "");

        var setupPage = await client.GetAsync("/setup");
        var setupHtml = await setupPage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, setupPage.StatusCode);
        Assert.Contains("css/app.css?v=", setupHtml);
        Assert.Contains("css/lcars.css?v=", setupHtml);

        var token = Regex.Match(setupHtml, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(token));
        var created = await client.PostAsync("/setup", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Username"] = "mark",
            ["Password"] = "correct-horse",
            ["Confirm"] = "correct-horse",
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);

        var sonarrId = Guid.NewGuid();
        var sabId = Guid.NewGuid();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<DashboardStore>();
            store.Publish(new DashboardSnapshot
            {
                Services =
                [
                    new ServiceHealth { ServiceId = sonarrId, Name = "Sonarr", Kind = ServiceKind.Sonarr, Online = true },
                    new ServiceHealth { ServiceId = sabId, Name = "SABnzbd", Kind = ServiceKind.Sabnzbd, Online = true }
                ],
                Queue =
                [
                    Item("one", sonarrId),
                    Item("two", sonarrId)
                ]
            });
        }

        var queue = await client.GetAsync("/queue");
        var html = await queue.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, queue.StatusCode);
        Assert.Contains("queue-chip-name", html);
        Assert.Contains("queue-chip-count", html);
        Assert.Matches(new Regex(@"class=""queue-chip on""[^>]*>\s*<span class=""queue-chip-name"">All</span>\s*<span class=""queue-chip-count"">2</span>"), html);
        Assert.Matches(new Regex(@"class=""queue-chip tone-0""[^>]*>\s*<span class=""queue-chip-name"">Sonarr</span>\s*<span class=""queue-chip-count"">2</span>"), html);
        Assert.Matches(new Regex(@"class=""queue-chip tone-unmatched is-empty""[^>]*>\s*<span class=""queue-chip-name"">Unmatched</span>\s*<span class=""queue-chip-count"">0</span>"), html);
        Assert.Matches(new Regex(@"class=""queue-chip tone-0 is-empty""[^>]*>\s*<span class=""queue-chip-name"">SABnzbd</span>\s*<span class=""queue-chip-count"">0</span>"), html);

        var appHref = Regex.Match(html, @"href=""(css/app(?:\.[a-z0-9]+)?\.css)""").Groups[1].Value;
        var lcarsHref = Regex.Match(html, @"href=""(css/lcars(?:\.[a-z0-9]+)?\.css)""").Groups[1].Value;
        Assert.True(appHref.Length > "css/app.css".Length, "app.css link was not fingerprinted: " + appHref + "\n" + Head(html));
        Assert.True(lcarsHref.Length > "css/lcars.css".Length, "lcars.css link was not fingerprinted: " + lcarsHref);

        var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var anonHashed = await anonymous.GetAsync("/" + appHref);
        Assert.Equal(HttpStatusCode.OK, anonHashed.StatusCode);
        Assert.Equal("text/css", anonHashed.Content.Headers.ContentType?.MediaType);

        var appCss = await client.GetAsync("/" + appHref);
        var appBody = await appCss.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, appCss.StatusCode);
        Assert.Contains("button.queue-chip", appBody);
        Assert.Contains(".queue-chip-count", appBody);
        Assert.Contains("button.queue-chip.is-empty", appBody);

        var lcarsCss = await client.GetAsync("/" + lcarsHref);
        var lcarsBody = await lcarsCss.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, lcarsCss.StatusCode);
        Assert.Contains("button.queue-chip", lcarsBody);
        Assert.Contains(".queue-chip-count", lcarsBody);
    }

    private static QueueItem Item(string key, Guid sonarrId) => new()
    {
        Key = key,
        Title = key,
        ClientName = "Sonarr",
        ClientKind = ServiceKind.Sonarr,
        ClientServiceId = sonarrId,
        ArrServiceId = sonarrId,
        State = "Downloading"
    };

    private static string Head(string html)
    {
        var end = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
        return end < 0 ? html[..Math.Min(html.Length, 1500)] : html[..end];
    }

    private sealed class SlowPollFactory : AppFactory
    {
        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Aggregatarr:PollIntervalSeconds", "120");
        }
    }
}
