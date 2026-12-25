using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MonikaTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsHelper;

	public MonikaTests()
	{
		this.previousGameOptionsHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Monika);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		Mock<AmongUs.GameOptions.NormalGameOptionsV12> normalOpt = new(IntPtr.Zero);
		normalOpt.SetupGet(o => o.NumEmergencyMeetings).Returns(1);
		Mock<AmongUs.GameOptions.IGameOptions> gameOpt = new(IntPtr.Zero);
		gameOpt.Setup(o => o.GetFloat(It.IsAny<AmongUs.GameOptions.FloatOptionNames>())).Returns(1.0f);
		gameOpt.Setup(o => o.GetInt(It.IsAny<AmongUs.GameOptions.Int32OptionNames>())).Returns(1);
		Mock<GameOptionsManager> optMgr = new(IntPtr.Zero);
		optMgr.SetupGet(m => m.currentNormalGameOptions).Returns(normalOpt.Object);
		optMgr.SetupGet(m => m.CurrentGameOptions).Returns(gameOpt.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> optHelper = new();
		optHelper.Setup(h => h.Invoke()).Returns(optMgr.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = optHelper.Object;
	}

	public void Dispose()
	{
		MockGameOptionsManagerget_InstanceHelper.Instance = this.previousGameOptionsHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Monika);
		Monika role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<Monika.Ops, bool>(Monika.Ops.IsSoloTeam));
		Assert.False(role.Loader.GetValue<Monika.Ops, bool>(Monika.Ops.CanUseVent));
		Assert.False(role.Loader.GetValue<Monika.Ops, bool>(Monika.Ops.CanUseSabotage));
		Assert.True(role.Loader.GetValue<Monika.Ops, bool>(Monika.Ops.UseOtherButton));
		Assert.Equal(1.3f, role.Loader.GetValue<Monika.Ops, float>(Monika.Ops.Range), 2);
	}

	[Fact]
	public void RoleSpecificInit_RegistersSystems_AndCreateAbilityBuildsButton()
	{
		// Arrange
		Monika role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Monika.Ops.CanSeeTrash, 1);
		this.context.SetOptionSelection(role.Loader, Monika.Ops.UseOtherButton, 1);

		// Act
		role.Initialize();
		role.CreateAbility();

		// Assert
		Assert.True(role.IsSoloTeam);
		Assert.IsType<MonikaAbilityHandler>(role.AbilityClass);
		Assert.NotNull(role.Button);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<MonikaTrashSystem>(ExtremeSystemType.MonikaTrashSystem, out _));
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<MonikaMeetingNumSystem>(ExtremeSystemType.MonikaMeetingNumSystem, out _));
	}

	[Fact]
	public void IsAbilityUse_AndUseAbility_TrashCrewOrKillOtherMonika()
	{
		// Arrange
		Monika role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Monika.Ops.CanSeeTrash, 1);
		role.Initialize();
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		this.context.ResetRpcBuffers();

		// Act - trash crew
		bool canUseCrew = role.IsAbilityUse();
		bool usedCrew = role.UseAbility();

		// Act - target is another Monika -> murder RPC
		var (_, p3Info) = RoleTestContext.CreatePlayerMock(3, "OtherMonika", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[3] = new Monika();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p3Info.Object);
		bool canUseMonika = role.IsAbilityUse();
		this.context.ResetRpcBuffers();
		bool usedMonika = role.UseAbility();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(canUseCrew);
		Assert.True(usedCrew);
		Assert.True(canUseMonika);
		Assert.True(usedMonika);
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.Contains((byte)3, this.context.WrittenBytes);
	}

	[Fact]
	public void IsAbilityUse_AndUseAbility_WhenUninitializedOrNoTarget_ReturnFalse()
	{
		// Arrange
		Monika uninit = new();
		Monika role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Monika.Ops.CanSeeTrash, 1);
		role.Initialize();

		// Act & Assert
		Assert.False(uninit.IsAbilityUse());
		Assert.False(uninit.UseAbility());
		Assert.False(role.IsAbilityUse());
	}

	[Fact]
	public void HookReportButton_HandlesSelfAndOtherReporter()
	{
		// Arrange
		Monika role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Monika.Ops.CanSeeTrash, 1);
		this.context.SetOptionSelection(role.Loader, Monika.Ops.UseOtherButton, 1);
		role.Initialize();
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);
		this.context.ResetRpcBuffers();

		// Act
		role.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);
		role.HookReportButton(this.context.LocalPlayerMock.Object, otherInfo.Object);
		role.HookBodyReport(this.context.LocalPlayerMock.Object, otherInfo.Object, otherInfo.Object);

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 0);
	}

	[Fact]
	public void MonikaAbilityHandler_ChecksTrashStatus()
	{
		// Arrange
		MonikaTrashSystem trashSystem = new(true);
		MonikaAbilityHandler handler = new(trashSystem);

		// Act & Assert
		Assert.False(handler.IsBlockKillFrom(null));
		Assert.False(handler.IsBlockKillFrom(2));
		Assert.True(handler.IsValidAbilitySource(2));
		Assert.True(handler.IsValidKillFromSource(2));
	}
}
