using System.Globalization;
using System.Runtime.CompilerServices;
using Api.Common;
using Xunit;

namespace Api.UnitTests;

internal static class Helpers
{
    public static readonly string[] Languages = [Language.English, Language.Spanish];

    /// <summary>Tests read English, whatever the language of the computer.</summary>
    [ModuleInitializer]
    public static void StartInEnglish() =>
        CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo(Language.English);

    public static T In<T>(string language, Func<T> build)
    {
        var before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo(language);
        try
        {
            return build();
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    /// <summary>The texts of an invented library in a folder.</summary>
    public static LibraryTexts TextsIn(string root) => !Directory.Exists(root)
        ? LibraryTexts.None
        : new(Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(f => new LibraryText(Path.GetRelativePath(root, f).Replace('\\', '/'), File.ReadAllText(f))));

    /// <summary>The value, or a failed test that says why there is none.</summary>
    public static T Must<T>(this Result<T> result)
    {
        Assert.True(result.Get(out var value, out var error), error?.Message);
        return value!;
    }

    public static Error MustFail<T>(this Result<T> result)
    {
        Assert.False(result.Get(out _, out var error));
        return error!;
    }
}
