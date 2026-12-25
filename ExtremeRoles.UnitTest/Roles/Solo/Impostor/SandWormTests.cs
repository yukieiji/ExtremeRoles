using System;
using System.Collections.Generic;

using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SandWormTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockVentget_currentVentHelper? previousCurrentVentHelper;
	private readonly List<byte> rpcCommands = [];
	private readonly List<byte> rpcBytes = [];
	private readonly List<int> rpcPackedInts = [];

	public SandWormTests()
	{
		this.previousCurrentVentHelper = MockVentget_currentVentHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			this.context.LocalPlayerMock.SetupGet(p => p.myTasks)
				.Returns(RoleTestContext.CreateIl2CppListMock<PlayerTask>().Object);
			Mock<MessageWriter> rpcWriter = new(IntPtr.Zero);
			rpcWriter.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) => this.rpcBytes.Add(b));
			rpcWriter.Setup(w => w.WritePacked(It.IsAny<int>())).Callback((int v) => this.rpcPackedInts.Add(v));
			this.context.ClientMock
				.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
				.Callback((uint _, byte cmd, SendOption _, int _) => this.rpcCommands.Add(cmd))
				.Returns(rpcWriter.Object);
			setCurrentVent(null);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockVentget_currentVentHelper.Instance = this.previousCurrentVentHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.SandWorm);
		SandWorm role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(5.0f, role.Loader.GetValue<SandWorm.SandWormOption, float>(SandWorm.SandWormOption.KillCoolPenalty), 1);
		Assert.Equal(3.0f, role.Loader.GetValue<SandWorm.SandWormOption, float>(SandWorm.SandWormOption.AssaultKillCoolReduce), 1);
		Assert.Equal(2.0f, role.Loader.GetValue<SandWorm.SandWormOption, float>(SandWorm.SandWormOption.AssaultRange), 1);
	}

	[Fact]
	public void CreateAbility_InitializesButtonAndEnablesOtherKillCool()
	{
		// Arrange
		SandWorm role = createInitializedSandWorm();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		Assert.True(role.HasOtherKillCool);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenLightsOn_AppliesPenalty()
	{
		// Arrange
		SandWorm role = createInitializedSandWorm();
		role.KillCoolTime = 15.0f;
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		float initCool = role.KillCoolTime;

		// Act
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);

		// Assert
		Assert.Equal(initCool + 5.0f, role.KillCoolTime, 2);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenLightsOff_AppliesBonus()
	{
		// Arrange
		SandWorm role = createInitializedSandWorm();
		role.KillCoolTime = 15.0f;
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		float initCool = role.KillCoolTime;
		setLightsOff();

		// Act
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);

		// Assert
		Assert.Equal(initCool - 3.0f, role.KillCoolTime, 2);
	}

	[Fact]
	public void AssaultButtonAutoActivator_WhenKillTimerEnabled_ReturnsTrue()
	{
		// Arrange
		this.context.LocalPlayerMock.SetupGet(p => p.IsKillTimerEnabled).Returns(true);
		SandWorm.AssaultButtonAutoActivator activator = new();

		// Act
		bool isActive = activator.IsActive();

		// Assert
		Assert.True(isActive);
	}

	[Fact]
	public void AssaultButtonAutoActivator_WhenOutsideVentAndKillTimerDisabled_ReturnsFalse()
	{
		// Arrange
		this.context.LocalPlayerMock.SetupGet(p => p.IsKillTimerEnabled).Returns(false);
		SandWorm.AssaultButtonAutoActivator activator = new();

		// Act
		bool isActive = activator.IsActive();

		// Assert
		Assert.False(isActive);
	}

	[Fact]
	public void Behavior_Update_WhenOutsideVentAndLightsOn_ReturnsStop()
	{
		// Arrange
		SandWorm.SandWormAbilityBehavior behavior = new(
			"assault",
			new Mock<Sprite>(IntPtr.Zero).Object,
			() => true,
			() => true);

		// Act
		AbilityState nextState = behavior.Update(AbilityState.Ready);

		// Assert
		Assert.Equal(AbilityState.Stop, nextState);
	}

	[Fact]
	public void Behavior_Update_WhenLightsOffAfterStop_RestoresPreviousState()
	{
		// Arrange
		SandWorm.SandWormAbilityBehavior behavior = new(
			"assault",
			new Mock<Sprite>(IntPtr.Zero).Object,
			() => true,
			() => true);
		behavior.Update(AbilityState.Ready);
		setLightsOff();

		// Act
		AbilityState restoredState = behavior.Update(AbilityState.Stop);

		// Assert
		Assert.Equal(AbilityState.Ready, restoredState);
	}

	[Fact]
	public void Behavior_TryUseAbility_WhenTimerPositive_ReturnsFalseAndKeepsState()
	{
		// Arrange
		SandWorm.SandWormAbilityBehavior behavior = new(
			"assault",
			new Mock<Sprite>(IntPtr.Zero).Object,
			() => true,
			() => true);

		// Act
		bool result = behavior.TryUseAbility(5.0f, AbilityState.Ready, out AbilityState nextState);

		// Assert
		Assert.False(result);
		Assert.Equal(AbilityState.Ready, nextState);
	}

	[Fact]
	public void Behavior_TryUseAbility_WhenNotReady_ReturnsFalseAndKeepsState()
	{
		// Arrange
		SandWorm.SandWormAbilityBehavior behavior = new(
			"assault",
			new Mock<Sprite>(IntPtr.Zero).Object,
			() => true,
			() => true);

		// Act
		bool result = behavior.TryUseAbility(0.0f, AbilityState.CoolDown, out AbilityState nextState);

		// Assert
		Assert.False(result);
		Assert.Equal(AbilityState.CoolDown, nextState);
	}

	[Fact]
	public void Behavior_TryUseAbility_WhenAbilityReturnsFalse_KeepsReadyState()
	{
		// Arrange
		SandWorm.SandWormAbilityBehavior behavior = new(
			"fail",
			new Mock<Sprite>(IntPtr.Zero).Object,
			() => false,
			() => false);

		// Act
		bool result = behavior.TryUseAbility(0.0f, AbilityState.Ready, out AbilityState nextState);

		// Assert
		Assert.False(result);
		Assert.Equal(AbilityState.Ready, nextState);
		Assert.False(behavior.IsUse());
	}

	[Fact]
	public void Behavior_TryUseAbility_WhenReadyAndAbilitySucceeds_TransitionsToCoolDown()
	{
		// Arrange
		bool used = false;
		SandWorm.SandWormAbilityBehavior behavior = new(
			"assault",
			new Mock<Sprite>(IntPtr.Zero).Object,
			() => true,
			() =>
			{
				used = true;
				return true;
			});

		// Act
		bool result = behavior.TryUseAbility(0.0f, AbilityState.Ready, out AbilityState nextState);

		// Assert
		Assert.True(result);
		Assert.True(used);
		Assert.Equal(AbilityState.CoolDown, nextState);
		Assert.True(behavior.IsUse());
	}

	[Fact]
	public void IsAbilityUse_WhenOutsideVent_ReturnsFalse()
	{
		// Arrange
		SandWorm role = createInitializedSandWorm();
		this.context.LocalPlayerMock.SetupGet(p => p.inVent).Returns(false);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenInVentWithNearbyTarget_ReturnsTrue()
	{
		// Arrange
		SandWorm role = createInitializedSandWorm();
		setupVentWithTarget(role, 2);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_WhenInVentWithNearbyTarget_SendsVentAndMurderRpcsAndReducesKillCool()
	{
		// Arrange
		SandWorm role = createInitializedSandWorm();
		setupVentWithTarget(role, 2);
		role.KillCoolTime = 15.0f;
		this.context.LocalPlayerMock.SetupGet(p => p.killTimer).Returns(12.0f);
		role.IsAbilityUse();
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.rpcPackedInts.Clear();
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal(12.0f, role.KillCoolTime, 2);
		Assert.Equal(
			[(byte)RPCOperator.Command.StartVentAnimation, (byte)RPCOperator.Command.UncheckedMurderPlayer],
			this.rpcCommands);
		Assert.Equal([7], this.rpcPackedInts);
		Assert.Equal([(byte)1, (byte)2, byte.MinValue], this.rpcBytes);
		this.context.LocalPlayerMock.Verify(p => p.SetKillTimer(12.0f), Times.Once);
	}

	private void setupVentWithTarget(SandWorm role, byte targetId)
	{
		Mock<Transform> ventTf = new(IntPtr.Zero);
		ventTf.SetupGet(t => t.position).Returns(Vector3.zero);
		Mock<Vent> ventMock = new(IntPtr.Zero);
		ventMock.SetupGet(v => v.Id).Returns(7);
		ventMock.SetupGet(v => v.name).Returns("NormalVent");
		ventMock.SetupGet(v => v.transform).Returns(ventTf.Object);
		setCurrentVent(ventMock.Object);

		this.context.LocalPlayerMock.SetupGet(p => p.inVent).Returns(true);
		Mock<ShipStatus> shipMock = new(IntPtr.Zero);
		shipMock.SetupGet(s => s.AllVents).Returns(new Il2CppReferenceArray<Vent>([ventMock.Object]));
		this.context.SetShipStatus(shipMock.Object);

		var (victimMock, victimInfoMock) = RoleTestContext.CreatePlayerMock(targetId, "Victim", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[targetId] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, victimInfoMock.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, victimMock.Object);
	}

	private void setLightsOff()
	{
		Mock<PlayerTask> lightTask = new(IntPtr.Zero);
		lightTask.SetupGet(t => t.TaskType).Returns(TaskTypes.FixLights);
		this.context.LocalPlayerMock.SetupGet(p => p.myTasks)
			.Returns(RoleTestContext.CreateIl2CppListMock(lightTask.Object).Object);
	}

	private static void setCurrentVent(Vent? vent)
	{
		Mock<MockVentget_currentVentHelper> ventHelper = new();
		ventHelper.Setup(h => h.Invoke()).Returns(vent!);
		MockVentget_currentVentHelper.Instance = ventHelper.Object;
	}

	private static SandWorm createInitializedSandWorm()
	{
		SandWorm role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
