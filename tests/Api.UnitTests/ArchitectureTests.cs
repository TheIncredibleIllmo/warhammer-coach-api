using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace Api.UnitTests;

public sealed class ArchitectureTests
{
    private const BindingFlags Declared =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    [Fact]
    public void Methods_take_at_most_three_parameters()
    {
        var offenders = typeof(Program).Assembly.GetTypes()
            .Where(t => IsHandWritten(t) && !IsRecord(t))
            .SelectMany(t => t.GetMethods(Declared).Cast<MethodBase>().Concat(t.GetConstructors(Declared)))
            .Where(m => !m.IsDefined(typeof(CompilerGeneratedAttribute)) && m.GetParameters().Length > 3)
            .Select(m => $"{m.DeclaringType!.FullName}.{m.Name}")
            .ToList();

        Assert.Empty(offenders);
    }

    /// <summary>Expected problems are results. Only a missing or broken database may still throw, and EF does that itself.</summary>
    [Fact]
    public void Our_code_never_throws()
    {
        var api = Path.GetFullPath(Path.Combine(Here(), "../../../src/Api"));
        var offenders = Directory.EnumerateFiles(api, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains("/obj/") && !f.Contains("/Migrations/"))
            .Where(f => File.ReadLines(f).Any(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal) && (l.Contains("throw ") || l.Contains(".SingleAsync(") || l.Contains(".FirstAsync("))))
            .ToList();

        Assert.Empty(offenders);
    }

    /// <summary>The owner's files live in the library. Everybody else asks it, and nobody writes them to a disk.</summary>
    [Fact]
    public void Only_the_library_touches_files()
    {
        var api = Path.GetFullPath(Path.Combine(Here(), "../../../src/Api"));
        var offenders = Directory.EnumerateFiles(api, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains("/obj/") && !f.Contains("/bin/") && Path.GetFileName(f) != "LibrarySources.cs")
            .Where(f => File.ReadLines(f).Any(l => new[] { " File.", "(File.", "Directory.", "FileStream", "StreamWriter" }.Any(l.Contains)))
            .Select(Path.GetFileName);

        Assert.Empty(offenders);
    }

    [Fact]
    public void Every_endpoint_answers_through_a_result()
    {
        var handlers = typeof(Program).Assembly.GetTypes()
            .Where(t => t.GetMethod("Map", Declared) is not null)
            .Select(t => t.GetMethod("Handle", Declared)!)
            .ToList();

        Assert.True(handlers.Count > 10);
        Assert.All(handlers, handler =>
        {
            var type = handler.ReturnType;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>)) type = type.GetGenericArguments()[0];
            Assert.Contains(typeof(ProblemHttpResult), type.GetGenericArguments());
        });
    }

    private static string Here([CallerFilePath] string file = "") => file;

    private static bool IsHandWritten(Type type) =>
        type.Namespace?.StartsWith("Api", StringComparison.Ordinal) == true
        && !type.Namespace.StartsWith("Api.Data.Migrations", StringComparison.Ordinal)
        && !type.IsDefined(typeof(CompilerGeneratedAttribute));

    // Records are data shapes; their positional constructors are not method calls with logic.
    private static bool IsRecord(Type type) => type.GetMethod("<Clone>$") is not null;
}
