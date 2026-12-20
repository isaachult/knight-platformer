using System.Globalization;

namespace Game.Domain.Tests;

public class SwedishCultureTests
{
    [Fact]
    public void Tests_run_under_swedish_culture()
    {
        Assert.Equal("sv-SE", CultureInfo.CurrentCulture.Name);
        Assert.Equal("sv-SE", CultureInfo.CurrentUICulture.Name);
    }

    [Fact]
    public void Current_culture_formatting_really_differs_so_leaks_would_show()
    {
        // Proves ICU data is present: an invariant-mode runtime would format "-3:1.5".
        var current = string.Format(CultureInfo.CurrentCulture, "{0}:{1}", -3, 1.5);
        var invariant = string.Create(CultureInfo.InvariantCulture, $"{-3}:{1.5}");

        Assert.Equal("\u22123:1,5", current);
        Assert.Equal("-3:1.5", invariant);
    }
}
