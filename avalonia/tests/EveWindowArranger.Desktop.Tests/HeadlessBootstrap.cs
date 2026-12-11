using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using EveWindowArranger.Desktop;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(EveWindowArranger.Desktop.Tests.HeadlessBootstrap))]

namespace EveWindowArranger.Desktop.Tests;

public sealed class HeadlessBootstrap
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());

    [AvaloniaFact]
    public void CanShowAFluentWindow()
    {
        var window = new Window();
        window.Show();

        try
        {
            Assert.True(window.IsVisible);
            Assert.Single(Application.Current!.Styles);
        }
        finally
        {
            window.Close();
        }
    }
}
