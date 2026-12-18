using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Desktop.ViewModels;

public sealed partial class WorkflowViewModel
{
    private CancellationTokenSource? _editorWrite;
    internal MonitorDraft? Editor { get; private set; }
    internal bool CanSaveEditor => Editor is { Editable: true } && !_saving && !_disposed;
    internal event Action? EditorClosed;

    private void RefreshEditor()
    {
        if (Editor is not { } editor) return;
        editor.Refresh(_displayReadIssue is null ? Snapshot : null);
        if (!editor.Connected) _editorWrite?.Cancel();
    }

    internal void CancelEditor()
    {
        if (Editor is not { Saving: false }) return;
        Editor = null;
        EditorClosed?.Invoke();
    }

    // Shared by the footer and the dirty-exit workflow. The caller may exit
    // only when this returns true.
    internal async Task<bool> SaveEditorAsync()
    {
        if (!CanSaveEditor || Editor is not { } editor) return false;
        editor.SetSaving(true);
        var committed = false;
        try
        {
            await RunOverviewAsync(async () =>
            {
                if (!await RefreshDisplayEvidenceAsync()) return;
                RefreshEditor();
                if (!editor.Connected) return;

                // Merge only the edited axes/preset/count. Keep current saved slots,
                // missing dates and enabled state, including an explicit Off.
                var current = CurrentOverview();
                if (current.Problem is { } problem)
                {
                    OverviewMessage = problem;
                    return;
                }
                var records = current.DatedRecords;
                var prior = records.FirstOrDefault(m => m.Binding.Bounds == editor.Value.Binding.Bounds);
                var updated = editor.Value with
                {
                    Binding = prior?.Binding ?? editor.Value.Binding,
                    Enabled = prior?.Enabled ?? false,
                    MissingSinceUtc = null
                };
                records = prior is null ? records.Add(updated) : records.Replace(prior, updated);
                using var write = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
                _editorWrite = write;
                try
                {
                    committed = await CommitMonitorsAsync(records, write.Token);
                }
                catch (OperationCanceledException) when (write.IsCancellationRequested) { }
                finally { _editorWrite = null; }
                if (committed)
                {
                    Editor = null;
                    OverviewMessage = "Monitor layout saved.";
                }
            });
        }
        finally
        {
            if (!_disposed)
            {
                if (committed) EditorClosed?.Invoke();
                else editor.SetSaving(false, editor.Connected ? OverviewMessage : "");
            }
        }
        return committed;
    }
}
