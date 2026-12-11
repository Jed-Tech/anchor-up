using System.Text.Json;
using EveWindowArranger.Desktop.Foundation;
using EveWindowArranger.Desktop.ViewModels;
using EveWindowArranger.Desktop.Views;

namespace EveWindowArranger.Desktop.Composition;

internal static class FoundationComposition
{
    internal static FoundationWindow Create(string[] args)
    {
        var dataRoot = Array.IndexOf(args, "--data-root");
        string? evidence = null;
        if (dataRoot >= 0)
        {
            if (dataRoot + 1 == args.Length || !Path.IsPathFullyQualified(args[dataRoot + 1]) ||
                !Directory.Exists(args[dataRoot + 1]))
                throw new ArgumentException("Pass an existing, absolute data directory to --data-root.");

            evidence = Path.Combine(args[dataRoot + 1], "foundation-state.json");
        }

        var engine = new SampleEngine();
        var model = new FoundationViewModel(engine, SampleData.Requests);
        if (evidence is not null)
        {
            void WriteEvidence()
            {
                var temporary = evidence + ".tmp";
                File.WriteAllText(temporary, JsonSerializer.Serialize(new
                {
                    model.SelectedIndex,
                    model.Status,
                    ArrangeRequests = engine.Requests,
                    NativeCalls = 0,
                    NativeProviderRegistered = false
                }));
                File.Move(temporary, evidence, overwrite: true);
            }

            model.PropertyChanged += (_, _) => WriteEvidence();
            WriteEvidence();
        }

        var view = new FoundationWindow { DataContext = model };
        view.Closed += (_, _) => model.Dispose();
        return view;
    }
}
