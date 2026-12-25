using System;
using System.Reflection;

using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Neutral.Yoko;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class YokoTests : IDisposable
{
	private static readonly FieldInfo shipStateField = typeof(ExtremeRolesPlugin)
		.GetField("<ShipState>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static)!;

	private readonly RoleTestContext context;
	private readonly object? previousShipState;

	public YokoTests()
	{
		this.previousShipState = shipStateField.GetValue(null);
		shipStateField.SetValue(null, new ExtremeShipStatus());
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		shipStateField.SetValue(null, this.previousShipState);
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Yoko);
		YokoRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(ExtremeRoleId.Yoko, role.Core.Id);
	}

	[Fact]
	public void ModifiedWinPlayer_WhenAliveAndCrewmateVoteWin_ReplacesAllWinnersWithYoko()
	{
		// Arrange
		YokoRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", UnityEngine.Vector3.zero, false, false);
		WinnerContainer winners = new();
		winners.AddPlusWinner(otherInfo.Object);
		Moq.Mock<CachedPlayerData> cachedMock = new(System.IntPtr.Zero);
		cachedMock.SetupGet(c => c.PlayerName).Returns(this.context.LocalPlayerInfoMock.Object.PlayerName);
		FieldInfo poolField = typeof(WinnerContainer).GetField("allWinnerPool", BindingFlags.NonPublic | BindingFlags.Instance)!;
		var pool = (System.Collections.Generic.Dictionary<byte, CachedPlayerData>)poolField.GetValue(winners)!;
		pool[this.context.LocalPlayerInfoMock.Object.PlayerId] = cachedMock.Object;

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByVote, in winners);

		// Assert
		Assert.False(winners.Contains(otherInfo.Object.PlayerName));
		Assert.True(winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
		Assert.Equal((GameOverReason)RoleGameOverReason.YokoAllDeceive, ExtremeRolesPlugin.ShipState.EndReason);
	}

	[Fact]
	public void ModifiedWinPlayer_WhenAliveAndCrewmateTaskWin_DoesNotHijackWin()
	{
		// Arrange
		YokoRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", UnityEngine.Vector3.zero, false, false);
		WinnerContainer winners = new();
		winners.AddPlusWinner(otherInfo.Object);

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByTask, in winners);

		// Assert
		Assert.True(winners.Contains(otherInfo.Object.PlayerName));
		Assert.False(winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}
}
