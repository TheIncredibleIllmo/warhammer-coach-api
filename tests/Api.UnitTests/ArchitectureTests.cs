using System.Reflection;
using System.Runtime.CompilerServices;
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

    private static bool IsHandWritten(Type type) =>
        type.Namespace?.StartsWith("Api", StringComparison.Ordinal) == true
        && !type.Namespace.StartsWith("Api.Data.Migrations", StringComparison.Ordinal)
        && !type.IsDefined(typeof(CompilerGeneratedAttribute));

    // Records are data shapes; their positional constructors are not method calls with logic.
    private static bool IsRecord(Type type) => type.GetMethod("<Clone>$") is not null;
}
