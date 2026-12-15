using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Windows.Displays;

[Flags]
public enum MonitorEvidenceMatch
{
    None = 0,
    DevicePath = 1,
    Model = 2,
    Serial = 4,
    LegacyDeviceName = 8,
    Connector = 16
}

public sealed record MonitorEvidenceCandidate(DisplayId DisplayId, MonitorEvidenceMatch Matches);

/// <summary>
/// Resolves saved monitor bindings by exact desktop bounds for automatic restoration
/// (<see cref="ResolveSaved"/>), and inspects identity evidence for review. The evidence
/// path never resolves a singleton usable candidate; restoration must use
/// <see cref="ResolveSaved"/>.
/// </summary>
public sealed class WindowsMonitorBindingResolver : IMonitorBindingResolver
{
    public ImmutableArray<MonitorMatchResult> ResolveSaved(ImmutableArray<MonitorBinding> bindings, DisplaySnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (bindings.IsDefault)
            throw new ArgumentException("Monitor bindings are required.", nameof(bindings));
        MonitorBinding.ValidateCollection(bindings);

        var results = ImmutableArray.CreateBuilder<MonitorMatchResult>(bindings.Length);
        foreach (var binding in bindings)
        {
            var candidates = snapshot.Displays.Where(display => display.Bounds == binding.Bounds).ToArray();
            MonitorMatchResult result = candidates.Length switch
            {
                0 => new MonitorMatchResult(binding.Id, MonitorMatchStatus.Missing, []),
                1 when candidates[0].UnavailableReason is { } reason =>
                    new MonitorMatchResult(binding.Id, MonitorMatchStatus.Unavailable, [candidates[0].Id], reason),
                1 => new MonitorMatchResult(binding.Id, MonitorMatchStatus.Resolved, [candidates[0].Id]),
                _ => new MonitorMatchResult(binding.Id, MonitorMatchStatus.Ambiguous,
                    [.. candidates.Select(candidate => candidate.Id)])
            };
            result.ValidateFor(binding, snapshot);
            results.Add(result);
        }

        return results.ToImmutable();
    }

    public ImmutableArray<MonitorMatchResult> Resolve(ImmutableArray<EvidenceBinding> bindings, DisplaySnapshot snapshot) =>
        bindings.Select(binding =>
        {
            var candidates = InspectEvidence(binding, snapshot);
            if (candidates.Length == 1 && snapshot.RequireDisplay(candidates[0].DisplayId).UnavailableReason is { } reason)
                return new MonitorMatchResult(binding.Id, MonitorMatchStatus.Unavailable, [candidates[0].DisplayId], reason);
            // Revision 1 represents a singleton only as resolved. Keep review candidates in InspectEvidence.
            return candidates.Length >= 2
                ? new MonitorMatchResult(binding.Id, MonitorMatchStatus.Ambiguous,
                    [.. candidates.Select(candidate => candidate.DisplayId)])
                : new MonitorMatchResult(binding.Id, MonitorMatchStatus.Missing, []);
        }).ToImmutableArray();

    public ImmutableArray<MonitorEvidenceCandidate> InspectEvidence(EvidenceBinding binding, DisplaySnapshot snapshot)
    {
        var candidates = ImmutableArray.CreateBuilder<MonitorEvidenceCandidate>();
        foreach (var display in snapshot.Displays.OrderBy(display => display.Id.Value, StringComparer.Ordinal))
        {
            var matches = CompareEvidence(binding.Evidence, display.Identity);
            if (matches != MonitorEvidenceMatch.None)
                candidates.Add(new MonitorEvidenceCandidate(display.Id, matches));
        }

        return candidates.ToImmutable();
    }

    private static MonitorEvidenceMatch CompareEvidence(MonitorIdentityEvidence saved, MonitorIdentityEvidence observed)
    {
        if (Conflicts(saved.Manufacturer, observed.Manufacturer) || Conflicts(saved.Product, observed.Product) ||
            Conflicts(saved.Serial, observed.Serial))
            return MonitorEvidenceMatch.None;

        var matches = MonitorEvidenceMatch.None;
        if (Matches(saved.DevicePath, observed.DevicePath))
            matches |= MonitorEvidenceMatch.DevicePath;
        if (Matches(saved.Manufacturer, observed.Manufacturer) && Matches(saved.Product, observed.Product))
            matches |= MonitorEvidenceMatch.Model;
        if (Matches(saved.Serial, observed.Serial))
            matches |= MonitorEvidenceMatch.Serial;
        if (Matches(saved.LegacyDeviceName, observed.LegacyDeviceName))
            matches |= MonitorEvidenceMatch.LegacyDeviceName;
        if (matches != MonitorEvidenceMatch.None && Matches(saved.Connector, observed.Connector))
            matches |= MonitorEvidenceMatch.Connector;

        return matches;
    }

    private static bool Matches(string? saved, string? observed) =>
        BothPresent(saved, observed) && string.Equals(saved?.Trim(), observed?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static bool Conflicts(string? saved, string? observed) =>
        BothPresent(saved, observed) && !string.Equals(saved?.Trim(), observed?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static bool BothPresent(string? saved, string? observed) =>
        !string.IsNullOrWhiteSpace(saved) && !string.IsNullOrWhiteSpace(observed);
}
