using Aggregatarr.Models;
using Aggregatarr.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Aggregatarr.Tests;

public sealed class QBittorrentCredentialTests
{
    [Fact]
    public async Task Api_key_is_stored_encrypted_and_a_blank_edit_keeps_it()
    {
        await using var factory = new AppFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var admin = scope.ServiceProvider.GetRequiredService<ServiceAdmin>();
        const string key = "qbt_examplekeyexamplekeyexampl";

        var draft = new ServiceDraft
        {
            Kind = ServiceKind.QBittorrent,
            Name = "Gluetun qBit",
            BaseUrl = "http://gluetun.example:8080/",
            ApiKey = key,
            Enabled = true
        };
        var (created, createError) = await admin.SaveAsync(draft);
        Assert.True(created, createError);

        var stored = await admin.GetConnectionAsync(draft.Id!.Value);
        Assert.NotNull(stored);
        Assert.Equal(key, stored.ApiKey);
        Assert.Null(stored.Password);

        var listed = await admin.ListAsync();
        var row = Assert.Single(listed, item => item.Id == draft.Id);
        Assert.True(row.HasApiKey);
        Assert.False(row.HasPassword);

        var (updated, updateError) = await admin.SaveAsync(new ServiceDraft
        {
            Id = draft.Id,
            Kind = ServiceKind.QBittorrent,
            Name = "Gluetun qBit",
            BaseUrl = "http://gluetun.example:8080/",
            ApiKey = "   ",
            Enabled = true
        });
        Assert.True(updated, updateError);

        var kept = await admin.GetConnectionAsync(draft.Id.Value);
        Assert.Equal(key, kept!.ApiKey);
    }

    [Fact]
    public async Task Username_and_password_still_save_when_no_api_key_is_set()
    {
        await using var factory = new AppFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var admin = scope.ServiceProvider.GetRequiredService<ServiceAdmin>();

        var draft = new ServiceDraft
        {
            Kind = ServiceKind.QBittorrent,
            Name = "qBit",
            BaseUrl = "http://gluetun.example:8080/",
            Username = "demo-user",
            Password = "demo-password-not-real",
            Enabled = true
        };
        var (ok, error) = await admin.SaveAsync(draft);
        Assert.True(ok, error);

        var stored = await admin.GetConnectionAsync(draft.Id!.Value);
        Assert.Equal("demo-user", stored!.Username);
        Assert.Equal("demo-password-not-real", stored.Password);
        Assert.Null(stored.ApiKey);
    }

    [Fact]
    public async Task Neither_credential_is_rejected()
    {
        await using var factory = new AppFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var admin = scope.ServiceProvider.GetRequiredService<ServiceAdmin>();

        var (ok, error) = await admin.SaveAsync(new ServiceDraft
        {
            Kind = ServiceKind.QBittorrent,
            Name = "qBit",
            BaseUrl = "http://gluetun.example:8080/",
            Enabled = true
        });
        Assert.False(ok);
        Assert.Equal("Enter an API key, or a WebUI username and password.", error);
    }
}
