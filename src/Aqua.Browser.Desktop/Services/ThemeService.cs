namespace Aqua.Browser.Desktop.Services;

using System.Windows;
using System.Globalization;
using Aqua.Browser.Services.Settings;
using Microsoft.Extensions.Logging;

/// <summary>Light/Dark themes over the token dictionary set; persists the choice.</summary>
public sealed class ThemeService(SettingsStore settings, ILogger<ThemeService> logger)
{
    private const string LightSource = "Themes/Light.xaml";
    private const string DarkSource = "Themes/Dark.xaml";
    private const string EnglishSource = "Resources/Localization/Strings.en.xaml";
    private const string ArabicSource = "Resources/Localization/Strings.ar.xaml";

    public string Current { get; private set; } = settings.Settings.Theme;

    public event Action<string>? ThemeChanged;

    public void ApplyInitial()
    {
        if (Current == "dark")
        {
            SwapTo("dark");
        }

        if (!settings.Settings.UiLanguageExplicit)
        {
            var detected = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" ? "ar" : "en";
            settings.Mutate(s =>
            {
                s.UiLanguage = detected;
            });
        }

        ApplyUiLanguage(settings.Settings.UiLanguage);
    }

    public void Toggle()
    {
        var next = Current == "light" ? "dark" : "light";
        SwapTo(next);
        settings.Mutate(s => s.Theme = next);
        Current = next;
        ThemeChanged?.Invoke(next);
        logger.LogInformation("Theme switched to {Theme}", next);
    }

    private static void SwapTo(string theme)
    {
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        var remove = theme == "dark" ? LightSource : DarkSource;
        var add = theme == "dark" ? DarkSource : LightSource;

        for (var i = dictionaries.Count - 1; i >= 0; i--)
        {
            if (dictionaries[i].Source?.OriginalString.EndsWith(remove, StringComparison.OrdinalIgnoreCase) == true)
            {
                dictionaries.RemoveAt(i);
            }
        }

        dictionaries.Add(new ResourceDictionary
        {
            Source = new Uri(add, UriKind.Relative)
        });
    }

    public void SetUiLanguage(string language)
    {
        settings.Mutate(s =>
        {
            s.UiLanguage = language;
            s.UiLanguageExplicit = true;
        });
        ApplyUiLanguage(language);
        logger.LogInformation("UI language changed to {Language}", language);
    }

    public string GetString(string key)
    {
        if (Application.Current.TryFindResource(key) is string value)
        {
            return value;
        }
        return key;
    }

    private void ApplyUiLanguage(string language)
    {
        var normalized = language == "ar" ? "ar" : "en";
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        for (var i = dictionaries.Count - 1; i >= 0; i--)
        {
            var source = dictionaries[i].Source?.OriginalString;
            if (source?.EndsWith(EnglishSource, StringComparison.OrdinalIgnoreCase) == true ||
                source?.EndsWith(ArabicSource, StringComparison.OrdinalIgnoreCase) == true)
            {
                dictionaries.RemoveAt(i);
            }
        }
        dictionaries.Add(new ResourceDictionary
        {
            Source = new Uri(normalized == "ar" ? ArabicSource : EnglishSource, UriKind.Relative)
        });

        var window = Application.Current?.MainWindow;
        if (window is not null)
        {
            window.FlowDirection = normalized == "ar"
                ? FlowDirection.RightToLeft
                : FlowDirection.LeftToRight;
        }
    }
}
