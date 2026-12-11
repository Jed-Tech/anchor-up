using System.Diagnostics;
using System.Globalization;
using EveWindowArranger.Windows.Displays;
using EveWindowArranger.Windows.WindowControl;

namespace EveWindowArranger.Desktop.Composition;

internal sealed class NativeWorkflowFixtures : IDisposable
{
    private readonly List<Process> _children;
    private readonly RunScopedFixtureApi _api;
    private readonly FixtureMeasurementObserver _observer;

    internal FixtureWindowBackend Backend { get; }
    internal FixtureMeasurementFrame Capture() => _observer.Capture();

    private NativeWorkflowFixtures(List<Process> children, RunScopedFixtureApi api, FixtureWindowBackend backend)
    {
        _children = children;
        _api = api;
        Backend = backend;
        _observer = api.CreateObserver();
    }

    internal static NativeWorkflowFixtures Start(WindowsDisplaySource displays, string root, string interpreter, string script)
    {
        if (!Path.IsPathFullyQualified(interpreter) || !Path.IsPathFullyQualified(script) ||
            !File.Exists(interpreter) || !File.Exists(script) || Path.GetFileName(script) != "Fixture.ahk")
            throw new ArgumentException("The runner must supply its fixture script and interpreter.");

        var children = new List<Process>();
        RunScopedFixtureApi? api = null;
        FixtureWindowBackend? backend = null;
        try
        {
            var launched = new FixtureLaunch[2];
            for (var index = 0; index < launched.Length; index++)
                launched[index] = Launch(root, interpreter, script, index + 1, children);
            var runId = Guid.NewGuid();
            api = RunScopedFixtureApi.AttachWindowsFixtures(runId, interpreter, launched);
            backend = new FixtureWindowBackend(api, displays, runId, api.Keys, Path.GetFileName(interpreter),
                "AutoHotkeyGUI", interpreter);
            return new(children, api, backend);
        }
        catch
        {
            try { backend?.Dispose(); }
            finally
            {
                try { api?.Dispose(); }
                finally { Stop(children); }
            }
            throw;
        }
    }

    private static FixtureLaunch Launch(string root, string interpreter, string script, int number, List<Process> children)
    {
        var ready = Path.Combine(root, $"workflow-fixture-{number}.txt");
        var start = new ProcessStartInfo(interpreter) { UseShellExecute = false };
        foreach (var argument in new[] { "/ErrorStdOut", script, ready, number.ToString(CultureInfo.InvariantCulture) })
            start.ArgumentList.Add(argument);
        var process = Process.Start(start) ?? throw new InvalidOperationException("Fixture process did not start.");
        children.Add(process);
        var watch = Stopwatch.StartNew();
        while (watch.Elapsed < TimeSpan.FromSeconds(7) && !process.HasExited)
        {
            if (File.Exists(ready) && long.TryParse(File.ReadAllText(ready), out var handle) && handle > 0)
                return new(process, number, (nint)handle);
            Thread.Sleep(50);
        }
        throw new InvalidOperationException($"The owned workflow fixture {number} did not publish a window handshake.");
    }

    public void Dispose()
    {
        try { _observer.Dispose(); }
        finally
        {
            try { Backend.Dispose(); }
            finally
            {
                try { _api.Dispose(); }
                finally { Stop(_children); }
            }
        }
    }

    private static void Stop(IEnumerable<Process> children)
    {
        var failures = new List<Exception>();
        foreach (var child in children)
        {
            try
            {
                if (!child.HasExited && (!child.CloseMainWindow() || !child.WaitForExit(1500)))
                {
                    if (!child.HasExited)
                        child.Kill();
                    if (!child.WaitForExit(2000))
                        throw new InvalidOperationException($"Owned workflow fixture {child.Id} did not exit.");
                }
            }
            catch (Exception error) { failures.Add(error); }
            finally { child.Dispose(); }
        }
        if (failures.Count != 0)
            throw new AggregateException("Workflow fixture cleanup failed.", failures);
    }
}
