using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class UmbrerTests : IDisposable
{
	private readonly RoleTestContext context;

	public UmbrerTests()
	{
		ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
		this.context.EnsureShipState();
		this.context.AddCachedSprite(ObjectPath.UmbrerFeatVirus);
		this.context.AddCachedSprite(ObjectPath.UmbrerUpgradeVirus);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Umbrer);
		Umbrer role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1.0f, role.Loader.GetValue<Umbrer.UmbrerOption, float>(Umbrer.UmbrerOption.Range), 2);
		Assert.Equal(3.0f, role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityActiveTime), 1);
		Assert.Equal(3.5f, role.Loader.GetValue<Umbrer.UmbrerOption, float>(Umbrer.UmbrerOption.UpgradeVirusTime), 1);
		Assert.Equal(1.4f, role.Loader.GetValue<Umbrer.UmbrerOption, float>(Umbrer.UmbrerOption.InfectRange), 2);
		Assert.Equal(10.0f, role.Loader.GetValue<Umbrer.UmbrerOption, float>(Umbrer.UmbrerOption.KeepUpgradedVirus), 1);
	}

	[Fact]
	public void InfectAndUpgradeFlow_WinsWhenAllPlayersInfected()
	{
		// Arrange
		Umbrer role = createInitializedUmbrer();
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		this.context.ResetRpcBuffers();

		// Act - first stage infection
		bool canFeat = role.IsAbilityUse();
		bool usedFeat = role.UseAbility();
		bool checkFeat = role.IsAbilityCheck();
		role.CleanUp();

		// Act - upgrade to final stage
		bool canUpgrade = role.IsAbilityUse();
		bool usedUpgrade = role.UseAbility();
		role.CleanUp();

		// Act - already final stage cannot target again
		bool canRepeat = role.IsAbilityUse();
		role.ForceCleanUp();

		// Act - update fetches self (id 1) and wins since both 1 and 2 are in FirstStage
		role.Update(this.context.LocalPlayerMock.Object);
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);
		role.IntroBeginSetUp();

		// Assert
		Assert.True(canFeat);
		Assert.True(usedFeat);
		Assert.True(checkFeat);
		Assert.True(canUpgrade);
		Assert.True(usedUpgrade);
		Assert.False(canRepeat);
		Assert.True(role.IsWin);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void Update_WhenFinalStagePlayerNearUninfected_SpreadsFirstStage()
	{
		// Arrange
		Umbrer role = createInitializedUmbrer();
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Carrier", new Vector3(0.2f, 0f, 0f), false, false);
		var (p3, p3Info) = RoleTestContext.CreatePlayerMock(3, "Victim", new Vector3(0.4f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p3.Object);
		this.context.SetupGameData(p3Info.Object, p2Info.Object, this.context.LocalPlayerInfoMock.Object);

		// First stage -> final stage on p2
		role.IsAbilityUse();
		role.UseAbility();
		role.CleanUp();
		role.IsAbilityUse();
		role.UseAbility();
		role.CleanUp();

		// Act - first update infects p3 via p2; second update sees all infected and wins
		role.Update(this.context.LocalPlayerMock.Object);
		bool winAfterSpread = role.IsWin;
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(winAfterSpread);
		Assert.True(role.IsWin);
	}

	[Fact]
	public void IsSameTeam_ChecksControlId()
	{
		// Arrange
		Umbrer role1 = new();
		role1.SetControlId(1);
		Umbrer role2 = new();
		role2.SetControlId(2);
		Umbrer role1b = new();
		role1b.SetControlId(1);

		// Act & Assert
		Assert.False(role1.IsSameTeam(role2));
		Assert.True(role1.IsSameTeam(role1b));
		Assert.False(role1.IsSameTeam(new SpecialCrew()));
	}

	[Fact]
	public void Update_UpdatesPlayerIconsAndHandlesDeadPlayerRemoval()
	{
		// Arrange
		Umbrer role = createInitializedUmbrer();
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		var (p3, p3Info) = RoleTestContext.CreatePlayerMock(3, "Alive", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object, p3Info.Object);
		Mock<GameObject> deadGo = new(IntPtr.Zero);
		Mock<GameObject> aliveGo = new(IntPtr.Zero);
		Mock<PoolablePlayer> deadIcon = new(IntPtr.Zero);
		deadIcon.SetupGet(p => p.gameObject).Returns(deadGo.Object);
		Mock<PoolablePlayer> aliveIcon = new(IntPtr.Zero);
		aliveIcon.SetupGet(p => p.gameObject).Returns(aliveGo.Object);
		Mock<GridArrange> grid = new(IntPtr.Zero);
		typeof(Umbrer).GetField("grid", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(role, grid.Object);
		var icons = (System.Collections.Generic.Dictionary<byte, PoolablePlayer>)typeof(Umbrer)
			.GetField("playerIcon", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.GetValue(role)!;
		icons[2] = deadIcon.Object;
		icons[3] = aliveIcon.Object;

		// Act
		role.Update(this.context.LocalPlayerMock.Object);
		role.ResetOnMeetingStart();

		// Assert
		deadGo.Verify(g => g.SetActive(false), Times.AtLeastOnce);
		aliveGo.Verify(g => g.SetActive(true), Times.Once);
		grid.Verify(g => g.ArrangeChilds(), Times.Once);
	}

	private static Umbrer createInitializedUmbrer()
	{
		Umbrer role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		role.CreateAbility();
		return role;
	}
}
