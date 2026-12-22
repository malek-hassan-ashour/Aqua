namespace Aqua.Browser.Services.Tests;

using global::Xunit;
using Aqua.Browser.Services.Data;
using Settings;

public class SettingsStoreTests : SqliteTestBase
{
    [Fact]
    public void DefaultsMatchProductDecisions()
    {
        using var db = NewDb(out _);
        var store = new SettingsStore(db);
        Assert.Equal("duckduckgo", store.Settings.SearchProviderId);
        Assert.Equal("light", store.Settings.Theme);
        Assert.Equal("balanced", store.Settings.ShieldLevel);
        Assert.True(store.Settings.AdBlockEnabled);
        Assert.True(store.Settings.TrackerProtectionEnabled);
        Assert.False(store.Settings.ThreatProtectionEnabled);
        Assert.Equal("https://libretranslate.com", store.Settings.TranslationEndpoint);
        Assert.False(store.Settings.RestoreSessionOnStartup);
    }

    [Fact]
    public void RoundTripPreservesEdits()
    {
        var path = NewPath();
        AppDatabase db;
        using (db = new AppDatabase(path))
        {
            var store = new SettingsStore(db);
            store.Mutate(s =>
            {
                s.Theme = "dark";
                s.ShieldLevel = "strict";
                s.SearchProviderId = "google";
                s.AdBlockEnabled = false;
            });
        }

        using var reopened = new AppDatabase(path);
        var store2 = new SettingsStore(reopened);
        Assert.Equal("dark", store2.Settings.Theme);
        Assert.Equal("strict", store2.Settings.ShieldLevel);
        Assert.Equal("google", store2.Settings.SearchProviderId);
        Assert.False(store2.Settings.AdBlockEnabled);
    }

    [Fact]
    public void CorruptSettingsFallBackToDefaults()
    {
        using var db = NewDb(out _);
        db.Execute("INSERT INTO settings (key, value) VALUES ('app-settings', 'not-json{{')");
        var store = new SettingsStore(db);
        Assert.Equal("duckduckgo", store.Settings.SearchProviderId);
    }

    [Fact]
    public void SiteExceptionsAreScoped()
    {
        using var db = NewDb(out _);
        var exceptions = new SiteExceptionService(db);
        exceptions.Add("news.example.com", "ads");
        Assert.True(exceptions.IsExcepted("news.example.com", "ads"));
        Assert.False(exceptions.IsExcepted("news.example.com", "trackers"));
        Assert.False(exceptions.IsExcepted("other.com", "ads"));

        exceptions.Add("news.example.com", SiteExceptionService.ScopeAll);
        Assert.True(exceptions.IsExcepted("news.example.com", "trackers"));
        Assert.Equal(1, exceptions.ListAll().Count);

        exceptions.Remove("news.example.com");
        Assert.False(exceptions.IsExcepted("news.example.com", "ads"));
    }
}
