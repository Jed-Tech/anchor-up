using EveWindowArranger.Core.Contracts;
using EveWindowArranger.TestSupport;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Core.Tests.Contracts;

public sealed class ConsumerTests
{
    [Fact]
    public async Task DisplayReadLimitCountsRejectedReadsButNotPublications()
    {
        var token = TestContext.Current.CancellationToken;
        var provider = new ScriptedDisplays(S01, []) { ReadLimit = 1 };
        Assert.Equal(S01, await provider.GetSnapshotAsync(token));
        provider.Publish(S06);
        Assert.Equal(1, provider.Reads);
        await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetSnapshotAsync(token));
        Assert.Equal(2, provider.Reads);
        provider.ReadLimit = provider.Reads + 1;
        Assert.Equal(S06, await provider.GetSnapshotAsync(token));
    }

    [Fact]
    public async Task A_ReadsDisplaysAndGetsAmbiguousBindingAndChangedRevision()
    {
        var provider = new ScriptedDisplays(S01, [S05]);
        IDisplaySource source = provider;
        IMonitorBindingResolver resolver = provider;
        var revision = 0L;
        using (source.Subscribe(change => revision = change.Revision))
        {
            var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
            var match = Assert.Single(resolver.Resolve([SameModel], snapshot));
            Assert.Equal(MonitorMatchStatus.Ambiguous, match.Status);
            Assert.Null(match.ResolvedDisplay);
            Assert.Equal([Left, Right], match.Candidates);
            provider.Publish(S06);
            Assert.Equal(2, revision);
        }

        Assert.Equal(1, provider.Reads);
        Assert.Equal(1, provider.Resolutions);
    }

    [Fact]
    public async Task B_ObservesIdentityAndGetsExplicitWindowAndBatchResults()
    {
        var token = TestContext.Current.CancellationToken;
        var provider = new ScriptedWindows(S01, S08Window, S07Unknown) { EffectStatus = OperationStatus.Failed };
        IWindowBackend backend = provider;
        var context = new WindowOperationContext(Left, Pixels, 1);
        var observation = await backend.ObserveAsync(Client, context, token);
        Assert.Equal(Client, observation.Value!.Window.Identity);
        Assert.Equal(EvidenceKind.Simulated, observation.Evidence);
        Assert.Null((await backend.GetConstraintsAsync(Client, context, token)).Value!.Minimum);

        var failure = await backend.MoveAsync(Client, S02Expected.Targets[0], token);
        Assert.Equal(OperationStatus.Failed, failure.Status);
        Assert.Equal(EvidenceKind.Simulated, failure.Evidence);
        var stale = await backend.ActivateAsync(Client, context with { SnapshotRevision = 2 }, token);
        Assert.Equal(OperationStatus.Stale, stale.Status);
        Assert.Equal(2, provider.Operations);
        Assert.Equal((nameof(IWindowBackend.MoveAsync), Client, context), provider.Effects[0]);
        Assert.Equal((nameof(IWindowBackend.ActivateAsync), Client, context with { SnapshotRevision = 2 }), provider.Effects[1]);

        foreach (var scripted in new[] { S08Failed, S08Released, S08Completed })
        {
            IArrangementEngine engine = new ScriptedEngine(scripted);
            var result = await engine.StartAsync(new(ArrangeMode.All, S02.ExplicitIntent()), token);
            Assert.Equal(scripted.Status, result.Status);
            Assert.Equal(EvidenceKind.Simulated, result.Evidence);
        }
    }

    [Fact]
    public void C_ConsumesLayoutFactsWithoutSelectingAnUnboundDisplay()
    {
        var fake = new ScriptedLayout(request => request.Constraints[0].State == ConstraintState.Unknown
            ? S07NeedsInformation : S02Expected);
        ILayoutResolver resolver = fake;
        var ready = resolver.Resolve(S02);
        Assert.Equal(LayoutStatus.Ready, ready.Status);
        Assert.Equal(Left, Assert.Single(ready.Targets).Display);
        Assert.DoesNotContain(ready.Targets, target => target.Display == Right);
        var unknown = new LayoutRequest(S02.Definition, S01, S02.Matches, [S07Unknown]);
        Assert.Equal(LayoutStatus.NeedsInformation, resolver.Resolve(unknown).Status);
        Assert.Equal(2, fake.Calls);
    }

    [Fact]
    public async Task D_LoadsSuppliedSettingsAndStartsAndCancelsExplicitly()
    {
        var token = TestContext.Current.CancellationToken;
        const string root = "fixture-d";
        var store = new ScriptedSettings(root, SettingsJson.Write(AppSettingsV2.Default));
        Assert.Equal(SettingsStatus.Valid, (await ((ISettingsStore)store).LoadAsync(root, token)).Status);

        var fake = new ScriptedEngine(S08Completed, waitForCancel: true);
        IArrangementEngine engine = fake;
        Assert.Null(engine.ReadState().ActiveBatch);
        Assert.Equal(0, fake.Starts);
        BatchProgress? progress = null;
        using var listening = engine.Subscribe(value => progress = value, _ => { });
        var pending = engine.StartAsync(new(ArrangeMode.New, S02.ExplicitIntent()), token);
        Assert.Equal(BatchStatus.Busy, progress!.Status);
        Assert.Equal(OperationStatus.Succeeded, (await engine.CancelAsync(progress.BatchId, token)).Status);
        Assert.Equal(BatchStatus.Cancelled, (await pending).Status);
        Assert.Equal(ArrangeMode.New, fake.LastRequest!.Mode);
        Assert.Null(engine.ReadState().ActiveBatch);
    }
}
