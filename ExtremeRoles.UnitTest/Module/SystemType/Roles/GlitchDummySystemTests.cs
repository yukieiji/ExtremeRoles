using System;

using Moq;
using Xunit;

using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;

#nullable enable

namespace ExtremeRoles.UnitTest.Module.SystemType.Roles;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class GlitchDummySystemTests : IDisposable
{
	private readonly MockShipStatusget_InstanceHelper? previousShipStatusHelper;

	public GlitchDummySystemTests()
	{
		this.previousShipStatusHelper = MockShipStatusget_InstanceHelper.Instance;
		MockSetupHelper.SetupExtremeSystemTypeManagerMock();
		Mock<ShipStatus> shipStatusMock = new(IntPtr.Zero);
		Mock<MockShipStatusget_InstanceHelper> shipHelper = new();
		shipHelper.Setup(h => h.Invoke()).Returns(shipStatusMock.Object);
		MockShipStatusget_InstanceHelper.Instance = shipHelper.Object;
	}

	public void Dispose()
	{
		MockShipStatusget_InstanceHelper.Instance = this.previousShipStatusHelper!;
	}

	[Fact]
	public void Deteriorate_MarkClean_Reset_DoNotThrow()
	{
		var system = new GlitchDummySystem(false, false, 5.0f);
		Assert.False(system.IsDirty);

		system.MarkClean();
		system.Deteriorate(1.0f);
		system.Reset(ResetTiming.MeetingStart, null);
		system.Deserialize(null!, false);
		system.Serialize(null!, false);
	}
}
