using EveWindowArranger.Core.Contracts;
using Xunit;

namespace EveWindowArranger.Windows.Tests;

public sealed class NativeAvailabilityTests
{
    [Fact]
    public void FoundationAdvertisesUnavailableNativeOperations() =>
        Assert.Equal(OperationStatus.Unavailable, NativeAvailability.Status);
}
