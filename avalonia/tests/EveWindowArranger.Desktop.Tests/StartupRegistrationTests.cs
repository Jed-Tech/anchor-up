using EveWindowArranger.Desktop.Platform;
using Xunit;

namespace EveWindowArranger.Desktop.Tests;

public class StartupRegistrationTests
{
    [Fact]
    public void InstalledCommandUsesStableStubEvenDuringUninstall()
    {
        var root = Path.Combine("Local App Data", "AnchorUp-EVE");
        var expected = $"\"{Path.Combine(root, "Anchor Up.exe")}\" --startup";
        Assert.Equal(expected, StartupRegistration.Command(root, "current/app.exe", ""));
        Assert.Equal(expected, StartupRegistration.Command(root, null, ""));
    }

    [Fact]
    public void UnpackagedCommandsPreserveApphostAndDotnetLaunches()
    {
        Assert.Equal("\"local app.exe\" --startup", StartupRegistration.Command(null, "local app.exe", ""));
        Assert.Equal("\"dotnet.exe\" \"dev app.dll\" --startup",
            StartupRegistration.Command(null, "dotnet.exe", "dev app.dll"));
        Assert.Null(StartupRegistration.Command(null, null, ""));
    }
}
