using QuickBite.Application;
using QuickBite.Domain.Orders;

namespace QuickBite.UnitTests;

/// <summary>Fails the build pipeline if a dependency ever points the wrong way.</summary>
public class ArchitectureTests
{
    private static string[] ReferencesOf(Type type) =>
        type.Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

    [Fact]
    public void Domain_depends_only_on_dotnet() =>
        Assert.All(ReferencesOf(typeof(Order)), name => Assert.StartsWith("System", name));

    [Fact]
    public void Application_does_not_depend_on_the_database_or_web() =>
        Assert.DoesNotContain(ReferencesOf(typeof(DeliveryFeeOptions)), name =>
            name.StartsWith("Microsoft.EntityFrameworkCore") || name.StartsWith("Npgsql")
            || name.StartsWith("Microsoft.AspNetCore") || name == "QuickBite.Infrastructure");
}
