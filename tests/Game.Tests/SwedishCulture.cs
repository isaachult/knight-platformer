using System.Globalization;
using System.Runtime.CompilerServices;

namespace Game.Tests;

/// <summary>
/// Runs every test under sv-SE (comma decimals, U+2212 minus), the locale the owner may play on,
/// so any culture-dependent formatting or parsing in the linked Godot-side code shows up as a test failure.
/// </summary>
internal static class SwedishCulture
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("sv-SE");

    [ModuleInitializer]
    internal static void Apply()
    {
        CultureInfo.DefaultThreadCurrentCulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;
        CultureInfo.CurrentCulture = Culture;
        CultureInfo.CurrentUICulture = Culture;
    }
}
