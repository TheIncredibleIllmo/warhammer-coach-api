using System.Globalization;

namespace Api.Common;

/// <summary>
/// The two languages of the app: English (USA) and Spanish (Latin America). The request's <c>Accept-Language</c> picks
/// one, and every text is written as a pair, side by side, so neither can be forgotten.
/// </summary>
public static class Language
{
    public const string English = "en-US";
    public const string Spanish = "es-419";

    public static bool IsSpanish => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es";

    /// <summary>The text in the language of this request.</summary>
    public static string T(string english, string spanish) => IsSpanish ? spanish : english;

    /// <summary>
    /// Only texts change with the language. Numbers are always written the same way, because they are also answers.
    /// Any Spanish works, such as es-MX or es-ES. Everything else gets English.
    /// </summary>
    public static IApplicationBuilder UseLanguages(this IApplicationBuilder app) =>
        app.UseRequestLocalization(options =>
        {
            options.SetDefaultCulture(English).AddSupportedCultures(English).AddSupportedUICultures(English, Spanish, "es");
            options.ApplyCurrentCultureToResponseHeaders = true;
        });
}

/// <summary>Something built once for each language, the first time it is needed.</summary>
public sealed class PerLanguage<T>(Func<T> build)
{
    private readonly Lazy<T> _english = new(build);
    private readonly Lazy<T> _spanish = new(build);

    public T Value => Language.IsSpanish ? _spanish.Value : _english.Value;
}
