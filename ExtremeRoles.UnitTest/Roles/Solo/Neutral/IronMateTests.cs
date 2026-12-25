using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Neutral.IronMate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class IronMateTests : IDisposable
{
	private readonly RoleTestContext context;

	public IronMateTests()
	{
		this.context = new RoleTestContext();
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		this.context.AddCachedAudio(Sound.Type.GuardianAngleGuard);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.IronMate);
		IronMateRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1, role.Loader.GetValue<IronMateRole.Option, int>(IronMateRole.Option.BlockNum));
		Assert.False(role.IsAwake);
		Assert.Equal(AmongUs.GameOptions.RoleTypes.Crewmate, role.NoneAwakeRole);
	}

	[Fact]
	public void RoleSpecificInit_InitializesStatusSystemAndAbilityHandler()
	{
		// Arrange
		IronMateRole role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();
		role.Update(this.context.LocalPlayerMock.Object);
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.IsType<IronMateStatusModel>(role.Status);
		Assert.IsType<IronMateAbilityHandler>(role.AbilityClass);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<IronMateGurdSystem>(ExtremeSystemType.IronMateGuard, out _));
	}

	[Fact]
	public void AbilityHandler_TryKilledFrom_BlocksUntilShieldExhausted()
	{
		// Arrange
		IronMateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		IronMateAbilityHandler handler = Assert.IsType<IronMateAbilityHandler>(role.AbilityClass);
		var (target, _) = RoleTestContext.CreatePlayerMock(2, "Iron", Vector3.zero, false, false);
		this.context.LocalPlayerMock.Setup(p => p.SetKillTimer(It.IsAny<float>()));
		this.context.ResetRpcBuffers();

		// Act
		bool firstKillAllowed = handler.TryKilledFrom(target.Object, this.context.LocalPlayerMock.Object);
		ExtremeSystemTypeManager.Instance.TryGet<IronMateGurdSystem>(ExtremeSystemType.IronMateGuard, out var sys);
		Assert.NotNull(sys);
		sys.SetUp(2, 0);
		bool secondKillAllowed = handler.TryKilledFrom(target.Object, this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(firstKillAllowed);
		Assert.True(secondKillAllowed);
		this.context.LocalPlayerMock.Verify(p => p.SetKillTimer(10.0f), Times.Once);
	}

	[Theory]
	[InlineData(GameOverReason.CrewmatesByVote, true)]
	[InlineData(GameOverReason.CrewmatesByTask, true)]
	[InlineData(GameOverReason.CrewmateDisconnect, true)]
	[InlineData(GameOverReason.ImpostorsByKill, false)]
	public void ModifiedWinPlayer_AddsOnlyOnCrewmateWinReasons(GameOverReason reason, bool expected)
	{
		// Arrange
		IronMateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		WinnerContainer winners = new();

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, reason, in winners);

		// Assert
		Assert.Equal(expected, winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	[Fact]
	public void GetDisplayInfo_DisguisesAsCrewmateUnlessTruthColor()
	{
		// Arrange
		IronMateRole role = new();

		// Act
		string disguised = role.GetColoredRoleName(false);
		string truth = role.GetColoredRoleName(true);
		string desc = role.GetFullDescription();
		string important = role.GetImportantText();
		string intro = role.GetIntroDescription();
		string fakeOpt = role.GetFakeOptionString();
		Color disguisedColor = role.GetNameColor(false);
		Color truthColor = role.GetNameColor(true);

		// Assert
		Assert.Contains("Crewmate", disguised);
		Assert.Contains("IronMate", truth);
		Assert.Contains("Crewmate", desc);
		Assert.Contains("Crewmate", important);
		Assert.Contains("CrewBlurb", intro);
		Assert.Equal(string.Empty, fakeOpt);
		Assert.Equal(Palette.White, disguisedColor);
		Assert.Equal(ExtremeRoles.Module.ColorPalette.IronMateAluminium, truthColor);
	}

	[Fact]
	public void HookMurderPlayer_WhenTargetAliveOrDisconnected_ReturnsEarly()
	{
		// Arrange
		IronMateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (aliveTarget, _) = RoleTestContext.CreatePlayerMock(2, "Alive", Vector3.zero, false, false);
		var (discTarget, _) = RoleTestContext.CreatePlayerMock(3, "Disc", Vector3.zero, true, true);

		// Act
		role.HookMurderPlayer(this.context.LocalPlayerMock.Object, aliveTarget.Object);
		role.HookMurderPlayer(this.context.LocalPlayerMock.Object, discTarget.Object);

		// Assert
		Assert.IsType<IronMateStatusModel>(role.Status);
	}
}
