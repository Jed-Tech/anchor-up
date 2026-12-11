using EveWindowArranger.Core.Contracts;
using Xunit;

namespace EveWindowArranger.Windows.Tests;

public sealed class NativeAvailabilityTests
{
    [Fact]
    public void FoundationAdvertisesUnavailableNativeOperations() =>
        Assert.Equal(OperationStatus.Unavailable, NativeAvailability.Status);

    [Fact(Skip = "Native discovery and placement providers are deferred to phases 2 and 3.")]
    public void NativeDesktopCoverage() { }
}
