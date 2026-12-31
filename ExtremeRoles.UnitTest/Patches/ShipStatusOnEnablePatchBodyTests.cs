using System;
using System.Runtime.CompilerServices;

using Moq;
using Xunit;

using ExtremeRoles.Core.Abstract;
using ExtremeRoles.GameMode.Option.ShipGlobal;
using ExtremeRoles.GameMode.Option.ShipGlobal.Sub;
using ExtremeRoles.Patches.Ship;

namespace ExtremeRoles.UnitTest.Patches;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ShipStatusOnEnablePatchBodyTests : IDisposable
{
	public ShipStatusOnEnablePatchBodyTests()
	{
		ResetState();
	}

	public void Dispose()
	{
		ResetState();
	}

	private static void ResetState()
	{
		MockSetupHelper.SetupUnityCommonMocks();
	}

	private static EmergencyTaskOption CreateUninitializedEmergencyTaskOption()
	{
		return (EmergencyTaskOption)RuntimeHelpers.GetUninitializedObject(typeof(EmergencyTaskOption));
	}

	[Fact]
	public void Postfix_WhenTryGetGameContextReturnsTrue_CallsChangeTime()
	{
		// Arrange
		var emergencyOption = CreateUninitializedEmergencyTaskOption();
		var mockGlobalOption = new Mock<IShipGlobalOption>();
		mockGlobalOption.SetupGet(g => g.Emergency).Returns(emergencyOption);

		var mockContext = new Mock<IGameContext>();
		mockContext.SetupGet(c => c.GlobalOption).Returns(mockGlobalOption.Object);

		var mockRuntime = new Mock<IGameRuntime>();
		IGameContext? ctx = mockContext.Object;
		mockRuntime.Setup(r => r.TryGetGameContext(out ctx)).Returns(true);

		var patchBody = new ShipStatusOnEnablePatchBody(mockRuntime.Object);
		var mockShipStatus = new Mock<ShipStatus>(IntPtr.Zero);
		mockShipStatus.SetupGet(s => s.Type).Returns((ShipStatus.MapType)(-1));

		// Act
		patchBody.Postfix(mockShipStatus.Object);

		// Assert
		mockShipStatus.VerifyGet(s => s.Type, Times.Once);
	}

	[Fact]
	public void Postfix_WhenTryGetGameContextReturnsFalse_DoesNotCallChangeTime()
	{
		// Arrange
		var mockRuntime = new Mock<IGameRuntime>();
		IGameContext? ctx = null;
		mockRuntime.Setup(r => r.TryGetGameContext(out ctx)).Returns(false);

		var patchBody = new ShipStatusOnEnablePatchBody(mockRuntime.Object);
		var mockShipStatus = new Mock<ShipStatus>(IntPtr.Zero);

		// Act
		patchBody.Postfix(mockShipStatus.Object);

		// Assert
		mockShipStatus.VerifyGet(s => s.Type, Times.Never);
	}
}
