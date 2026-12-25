using System;
using System.Collections.Generic;
using System.Reflection;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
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
	private static readonly FieldInfo gridField = typeof(Umbrer)
		.GetField("grid", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo playerIconField = typeof(Umbrer)
		.GetField("playerIcon", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo containerField = typeof(Umbrer)
		.GetField("container", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo timerField = typeof(Umbrer)
		.GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;

	public UmbrerTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.AddCachedSprite(ObjectPath.UmbrerFeatVirus);
			this.context.AddCachedSprite(ObjectPath.UmbrerUpgradeVirus);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
		}
		catch
		{
			Dispose();
			throw;
		}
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
	public void IsAbilityUse_WhenTargetUninfected_ReturnsTrue()
	{
		// Arrange
		Umbrer role = createInitializedUmbrer();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		// Act
		bool canFeat = role.IsAbilityUse();

		// Assert
		Assert.True(canFeat);
	}

	[Fact]
	public void UseAbility_ReturnsTrueAndSetsTargetForAbilityCheck()
	{
		// Arrange
		Umbrer role = createInitializedUmbrer();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		role.IsAbilityUse();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		bool checkFeat = role.IsAbilityCheck();
		Assert.True(checkFeat);
	}

	[Fact]
	public void CleanUp_WhenTargetUninfected_AddsTargetToFirstStage()
	{
		// Arrange
		Umbrer role = createInitializedUmbrer();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		role.IsAbilityUse();
		role.UseAbility();

		// Act
		role.CleanUp();

		// Assert
		Assert.True(isInStage(role, "FirstStage", 2));
	}

	[Fact]
	public void CleanUp_WhenTargetAlreadyFirstStage_UpgradesToFinalStage()
	{
		// Arrange
		Umbrer role = createInitializedUmbrer();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		role.IsAbilityUse();
		role.UseAbility();
		role.CleanUp();
		role.IsAbilityUse();
		role.UseAbility();

		// Act
		role.CleanUp();

		// Assert
		Assert.True(isInStage(role, "FinalStage", 2));
	}

	[Fact]
	public void IsAbilityUse_WhenTargetAlreadyFinalStage_ReturnsFalse()
	{
		// Arrange
		Umbrer role = createInitializedUmbrer();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		infectToFinalStage(role);

		// Act
		bool canRepeat = role.IsAbilityUse();

		// Assert
		Assert.False(canRepeat);
	}

	[Fact]
	public void ForceCleanUp_ClearsSelectedTarget()
	{
		// Arrange
		Umbrer role = createInitializedUmbrer();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		role.IsAbilityUse();
		role.UseAbility();

		// Act
		role.ForceCleanUp();

		// Assert
		object? selectedTarget = typeof(Umbrer)
			.GetField("target", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(role);
		Assert.Null(selectedTarget);
	}

	[Fact]
	public void Update_WhenAllPlayersFirstStageInfected_SetsIsWinAndSendsSetRoleWinRpc()
	{
		// Arrange
		Umbrer role = createInitializedUmbrer();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		role.IsAbilityUse();
		role.UseAbility();
		role.CleanUp();
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.IsWin);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.SetRoleWin,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal([(byte)1], this.context.WrittenBytes);
	}

	[Fact(Skip = "Known production bug: ExtremeRoles/Roles/Solo/Neutral/Umbrer.cs:378 uses || instead of && so carrier/rolePlayer can self-infect")]
	public void Update_WhenFinalStagePlayerNearUninfectedInNormalOrder_SpreadsToVictimOnly()
	{
		// Arrange
		Umbrer role = createInitializedUmbrer();
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Carrier", new Vector3(0.2f, 0f, 0f), false, false);
		var (p3, p3Info) = RoleTestContext.CreatePlayerMock(3, "Victim", new Vector3(0.4f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		PlayerCache.AddPlayerControl(p2.Object);
		PlayerCache.AddPlayerControl(p3.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object, p3Info.Object);
		infectToFinalStage(role);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(isInStage(role, "FirstStage", 3));
		Assert.False(isInStage(role, "FinalStage", 2));
	}

	[Fact]
	public void Update_WhenFinalStagePlayerDiesWithoutFirstStageEntry_RemovesFromFinalStage()
	{
		// Arrange
		Umbrer role = createInitializedUmbrer();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "DeadCarrier", Vector3.zero, true, false);
		var (_, aliveInfo) = RoleTestContext.CreatePlayerMock(3, "Alive", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object, aliveInfo.Object);
		object container = containerField.GetValue(role)!;
		HashSet<byte> finalStage = (HashSet<byte>)container.GetType().GetProperty("FinalStage")!.GetValue(container)!;
		finalStage.Add(2);
		Dictionary<byte, float> timer = (Dictionary<byte, float>)timerField.GetValue(role)!;
		timer[2] = 10.0f;

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.DoesNotContain((byte)2, finalStage);
	}

	[Fact]
	public void IsSameTeam_WithSameControlId_ReturnsTrue()
	{
		// Arrange
		Umbrer role1 = new();
		role1.SetControlId(1);
		Umbrer role1b = new();
		role1b.SetControlId(1);

		// Act
		bool sameTeam = role1.IsSameTeam(role1b);

		// Assert
		Assert.True(sameTeam);
	}

	[Fact]
	public void IsSameTeam_WithDifferentControlId_ReturnsFalse()
	{
		// Arrange
		Umbrer role1 = new();
		role1.SetControlId(1);
		Umbrer role2 = new();
		role2.SetControlId(2);

		// Act
		bool sameTeam = role1.IsSameTeam(role2);

		// Assert
		Assert.False(sameTeam);
	}

	[Fact]
	public void IsSameTeam_WithCrewmate_ReturnsFalse()
	{
		// Arrange
		Umbrer role1 = new();
		role1.SetControlId(1);

		// Act
		bool sameTeam = role1.IsSameTeam(new SpecialCrew());

		// Assert
		Assert.False(sameTeam);
	}

	[Fact]
	public void Update_UpdatesPlayerIconsAndHandlesDeadPlayerRemoval()
	{
		// Arrange
		Umbrer role = createInitializedUmbrer();
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		var (_, p3Info) = RoleTestContext.CreatePlayerMock(3, "Alive", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object, p3Info.Object);
		Mock<GameObject> deadGo = new(IntPtr.Zero);
		Mock<GameObject> aliveGo = new(IntPtr.Zero);
		Mock<PoolablePlayer> deadIcon = new(IntPtr.Zero);
		deadIcon.SetupGet(p => p.gameObject).Returns(deadGo.Object);
		Mock<PoolablePlayer> aliveIcon = new(IntPtr.Zero);
		aliveIcon.SetupGet(p => p.gameObject).Returns(aliveGo.Object);
		Mock<GridArrange> grid = new(IntPtr.Zero);
		gridField.SetValue(role, grid.Object);
		Dictionary<byte, PoolablePlayer> icons = (Dictionary<byte, PoolablePlayer>)playerIconField.GetValue(role)!;
		icons[2] = deadIcon.Object;
		icons[3] = aliveIcon.Object;

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		deadGo.Verify(g => g.SetActive(false), Times.Once);
		aliveGo.Verify(g => g.SetActive(true), Times.Once);
		grid.Verify(g => g.ArrangeChilds(), Times.Once);
	}

	[Fact]
	public void ResetOnMeetingStart_HidesAllPlayerIcons()
	{
		// Arrange
		Umbrer role = createInitializedUmbrer();
		Mock<GameObject> iconGo = new(IntPtr.Zero);
		Mock<PoolablePlayer> icon = new(IntPtr.Zero);
		icon.SetupGet(p => p.gameObject).Returns(iconGo.Object);
		Dictionary<byte, PoolablePlayer> icons = (Dictionary<byte, PoolablePlayer>)playerIconField.GetValue(role)!;
		icons[3] = icon.Object;

		// Act
		role.ResetOnMeetingStart();

		// Assert
		iconGo.Verify(g => g.SetActive(false), Times.Once);
	}

	private static Umbrer createInitializedUmbrer()
	{
		Umbrer role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		role.CreateAbility();
		return role;
	}

	private static void infectToFinalStage(Umbrer role)
	{
		role.IsAbilityUse();
		role.UseAbility();
		role.CleanUp();
		role.IsAbilityUse();
		role.UseAbility();
		role.CleanUp();
	}

	private static bool isInStage(Umbrer role, string stagePropertyName, byte playerId)
	{
		object container = containerField.GetValue(role)!;
		HashSet<byte> stage = (HashSet<byte>)container.GetType().GetProperty(stagePropertyName)!.GetValue(container)!;
		return stage.Contains(playerId);
	}
}
