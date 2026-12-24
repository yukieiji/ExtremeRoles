using System;
using System.Collections.Generic;
using ExtremeRoles.Patches.MapOverlay;
using ExtremeRoles.Roles.Solo.Impostor.Tracer;
using Moq;
using Xunit;

#nullable enable

namespace ExtremeRoles.UnitTest.Patches.MapOverlay;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public class TracerPlayerColorContainerTests
{
	public TracerPlayerColorContainerTests()
	{
		MockSetupHelper.SetupUnityCommonMocks();
	}

	private static TracerStatus CreateStatus(bool effectOnAdmin)
		=> new TracerStatus(0.7f, true, 2.0f, effectOnAdmin);

	private static Mock<PlayerControl> CreatePlayerMock(byte playerId, int colorId)
	{
		var mockOutfit = new Mock<NetworkedPlayerInfo.PlayerOutfit>(IntPtr.Zero);
		mockOutfit.SetupGet(o => o.ColorId).Returns(colorId);

		var mockInfo = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
		mockInfo.SetupGet(i => i.DefaultOutfit).Returns(mockOutfit.Object);

		var mockPlayer = new Mock<PlayerControl>(IntPtr.Zero);
		mockPlayer.SetupGet(p => p.PlayerId).Returns(playerId);
		mockPlayer.SetupGet(p => p.Data).Returns(mockInfo.Object);
		return mockPlayer;
	}

	[Fact]
	public void Add_WhenAdminTargetPlayer_StoresColorIdOnFlash()
	{
		var status = CreateStatus(effectOnAdmin: true);
		var colors = new Dictionary<SystemTypes, int[]>();
		var container = new TracerPlayerColorContainer(status, colors);
		var mockPlayer = CreatePlayerMock(2, 7);
		status.AddTargetPlayer(mockPlayer.Object);

		// Act
		container.Add(mockPlayer.Object);
		container.Flash(SystemTypes.Cafeteria);

		// Assert
		Assert.True(colors.ContainsKey(SystemTypes.Cafeteria));
		Assert.Equal(new int[] { 7 }, colors[SystemTypes.Cafeteria]);
	}

	[Fact]
	public void Add_WhenNotTargetedPlayer_DoesNotStoreColors()
	{
		var status = CreateStatus(effectOnAdmin: true);
		var colors = new Dictionary<SystemTypes, int[]>();
		var container = new TracerPlayerColorContainer(status, colors);
		var mockPlayer = CreatePlayerMock(2, 7);

		// Act
		container.Add(mockPlayer.Object);
		container.Flash(SystemTypes.Cafeteria);

		// Assert
		Assert.False(colors.ContainsKey(SystemTypes.Cafeteria));
	}

	[Fact]
	public void Add_WhenEffectOnAdminDisabled_DoesNotStoreColors()
	{
		var status = CreateStatus(effectOnAdmin: false);
		var colors = new Dictionary<SystemTypes, int[]>();
		var container = new TracerPlayerColorContainer(status, colors);
		var mockPlayer = CreatePlayerMock(2, 7);
		status.AddTargetPlayer(mockPlayer.Object);

		// Act
		container.Add(mockPlayer.Object);
		container.Flash(SystemTypes.Cafeteria);

		// Assert
		Assert.False(colors.ContainsKey(SystemTypes.Cafeteria));
	}

	[Fact]
	public void Flash_WhenNoStoredColors_DoesNotCreateRoomEntry()
	{
		var status = CreateStatus(effectOnAdmin: true);
		var colors = new Dictionary<SystemTypes, int[]>();
		var container = new TracerPlayerColorContainer(status, colors);

		// Act
		container.Flash(SystemTypes.Cafeteria);

		// Assert
		Assert.Empty(colors);
	}

	[Fact]
	public void AddDeadBody_AddColorIds_And_FlashWithColorIds_DoNotStoreColors()
	{
		var status = CreateStatus(effectOnAdmin: true);
		var colors = new Dictionary<SystemTypes, int[]>();
		var container = new TracerPlayerColorContainer(status, colors);
		var mockDeadBody = new Mock<DeadBody>(IntPtr.Zero);

		// Act
		container.Add(mockDeadBody.Object);
		container.Add((IReadOnlyList<int>)[3, 4]);
		container.Flash(SystemTypes.Cafeteria, (IReadOnlyList<int>)[3, 4]);

		// Assert
		Assert.Empty(colors);
	}
}
