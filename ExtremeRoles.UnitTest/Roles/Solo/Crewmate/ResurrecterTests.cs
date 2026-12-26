using System;
using System.Collections.Generic;
using System.Reflection;

using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ResurrecterTests : IDisposable
{
	private static readonly FieldInfo canResurrectField = typeof(Resurrecter)
		.GetField("canResurrect", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo isResurrectedField = typeof(Resurrecter)
		.GetField("isResurrected", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo isExiledField = typeof(Resurrecter)
		.GetField("isExild", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo playerReviverField = typeof(Resurrecter)
		.GetField("playerReviver", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo isActiveMeetingCountField = typeof(Resurrecter)
		.GetField("isActiveMeetingCount", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo meetingCounterField = typeof(Resurrecter)
		.GetField("meetingCounter", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly Mock<SpriteRenderer> fullScreenMock;
	private readonly Mock<ChatController> chatControllerMock;
	private readonly Mock<GameObject> chatGameObjectMock;
	private readonly List<bool> chatSetActiveCalls = [];

	public ResurrecterTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.SetProgressState(GameProgressSystem.Progress.Task);

			Mock<GameObject> fullScreenGameObject = new(IntPtr.Zero);
			fullScreenGameObject.Setup(g => g.SetActive(It.IsAny<bool>()));
			Mock<Transform> fullScreenTransform = new(IntPtr.Zero);
			fullScreenTransform.SetupProperty(t => t.localPosition);

			this.fullScreenMock = new Mock<SpriteRenderer>(IntPtr.Zero);
			this.fullScreenMock.SetupGet(s => s.gameObject).Returns(fullScreenGameObject.Object);
			this.fullScreenMock.SetupGet(s => s.transform).Returns(fullScreenTransform.Object);
			this.fullScreenMock.SetupProperty(s => s.enabled);
			this.fullScreenMock.SetupProperty(s => s.color);

			this.chatGameObjectMock = new Mock<GameObject>(IntPtr.Zero);
			this.chatGameObjectMock.Setup(g => g.SetActive(It.IsAny<bool>())).Callback((bool active) => this.chatSetActiveCalls.Add(active));
			this.chatControllerMock = new Mock<ChatController>(IntPtr.Zero);
			this.chatControllerMock.SetupGet(c => c.gameObject).Returns(this.chatGameObjectMock.Object);

			this.context.HudMock.SetupGet(h => h.FullScreen).Returns(this.fullScreenMock.Object);
			this.context.HudMock.SetupGet(h => h.Chat).Returns(this.chatControllerMock.Object);
			this.context.HudMock.Setup(h => h.StartCoroutine(It.IsAny<Il2CppSystem.Collections.IEnumerator>()));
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Resurrecter);
		Resurrecter role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(100, role.Loader.GetValue<Resurrecter.ResurrecterOption, int>(Resurrecter.ResurrecterOption.AwakeTaskGage));
		Assert.Equal(100, role.Loader.GetValue<Resurrecter.ResurrecterOption, int>(Resurrecter.ResurrecterOption.ResurrectTaskGage));
		Assert.False(role.Loader.GetValue<Resurrecter.ResurrecterOption, bool>(Resurrecter.ResurrecterOption.CanResurrectAfterDeath));
		Assert.False(role.Loader.GetValue<Resurrecter.ResurrecterOption, bool>(Resurrecter.ResurrecterOption.CanResurrectOnExil));
		Assert.True(role.Loader.GetValue<Resurrecter.ResurrecterOption, bool>(Resurrecter.ResurrecterOption.IsMeetingCoolResetOnResurrect));
		Assert.False(role.IsAssignGhostRole);
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeTaskGageIsZero_AwakesAndKeepsOtherVision()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Resurrecter role = createInitializedResurrecter(0, 0, false, false, true, 0, true);

		// Act
		bool isAwake = role.IsAwake;

		// Assert
		Assert.True(isAwake);
		Assert.True(role.HasOtherVision);
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeTaskGageIsPositive_StaysAsleepAndDisablesOtherVision()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Resurrecter role = createInitializedResurrecter(10, 0, false, false, true, 0, true);

		// Act
		bool isAwake = role.IsAwake;

		// Assert
		Assert.False(isAwake);
		Assert.False(role.HasOtherVision);
	}

	[Theory]
	[InlineData(true, true)]
	[InlineData(true, false)]
	[InlineData(false, true)]
	public void GetColoredRoleName_WhenAwakeOrTruthColor_ReturnsResurrecterName(bool isTruthColor, bool isLobby)
	{
		// Arrange
		this.context.SetLobbyMode(isLobby);
		Resurrecter role = createInitializedResurrecter(10, 0, false, false, true, 0, false);

		// Act
		string roleName = role.GetColoredRoleName(isTruthColor);

		// Assert
		Assert.Contains("Resurrecter", roleName);
		Assert.DoesNotContain("Crewmate", roleName);
	}

	[Fact]
	public void GetColoredRoleName_WhenNotAwakeAndNotTruthColor_ReturnsCrewmateName()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Resurrecter role = createInitializedResurrecter(10, 0, false, false, true, 0, false);

		// Act
		string roleName = role.GetColoredRoleName(false);

		// Assert
		Assert.Contains("Crewmate", roleName);
		Assert.DoesNotContain("Resurrecter", roleName);
	}

	[Fact]
	public void GetDisplayInfo_WhenAsleep_ReturnsCrewmateDisplay()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Resurrecter role = createInitializedResurrecter(10, 0, false, false, true, 0, false);

		// Act
		string full = role.GetFullDescription();
		string imp = role.GetImportantText(true);
		string intro = role.GetIntroDescription();
		Color color = role.GetNameColor(false);

		// Assert
		Assert.Equal("CrewmateFullDescription", full);
		Assert.Contains("crewImportantText", imp);
		Assert.Contains("CrewBlurb", intro);
		Assert.Equal(Palette.White, color);
	}

	[Fact]
	public void GetDisplayInfo_WhenAwake_ReturnsResurrecterDisplay()
	{
		// Arrange
		this.context.SetLobbyMode(true);
		Resurrecter role = createInitializedResurrecter(10, 0, false, false, true, 0, false);

		// Act
		string full = role.GetFullDescription();
		string imp = role.GetImportantText(true);
		string intro = role.GetIntroDescription();
		Color color = role.GetNameColor(false);

		// Assert
		Assert.Equal("ResurrecterFullDescription", full);
		Assert.Contains("Resurrecter", imp);
		Assert.Contains("ResurrecterIntroDescription", intro);
		Assert.Equal(ColorPalette.ResurrecterBlue, color);
	}

	[Fact]
	public void RpcAbility_UseResurrect_MarksResurrectedAndUnblocksRoleInfo()
	{
		// Arrange
		Resurrecter role = createInitializedResurrecter(0, 0, true, false, true, 0, false);
		ExtremeRoleManager.GameRole[1] = role;
		if (!role.IsBlockShowMeetingRoleInfo())
		{
			throw new InvalidOperationException("Expected role info to be blocked before UseResurrect.");
		}

		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Resurrecter.ResurrecterRpcOps.UseResurrect)
			.Returns((byte)1);
		MessageReader reader = readerMock.Object;

		// Act
		Resurrecter.RpcAbility(ref reader);

		// Assert
		Assert.False(role.IsBlockShowMeetingRoleInfo());
		Assert.False(role.IsBlockShowPlayingRoleInfo());
	}

	[Fact]
	public void RpcAbility_ResetFlash_HidesFlasher()
	{
		// Arrange
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		Resurrecter role = createInitializedResurrecter(0, 0, false, false, true, 0, false);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		this.context.LocalPlayerMock.SetupGet(p => p.PlayerId).Returns((byte)2);
		role.ReviveAction(this.context.LocalPlayerMock.Object);
		if (!this.fullScreenMock.Object.enabled)
		{
			throw new InvalidOperationException("Expected flasher to be enabled before ResetFlash.");
		}

		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Resurrecter.ResurrecterRpcOps.ResetFlash)
			.Returns((byte)1);
		MessageReader reader = readerMock.Object;

		// Act
		Resurrecter.RpcAbility(ref reader);

		// Assert
		Assert.False(this.fullScreenMock.Object.enabled);
	}

	[Fact]
	public void ReviveAction_WhenMeetingCoolResetEnabledAndLocalCanKill_UpdatesEmergencyCooldownAndFlashes()
	{
		// Arrange
		Mock<ShipStatus> shipMock = new(IntPtr.Zero);
		shipMock.SetupProperty(s => s.EmergencyCooldown);
		this.context.SetShipStatus(shipMock.Object);
		ExtremeRoleManager.GameRole[1] = new SpecialImpostor();

		Resurrecter role = createInitializedResurrecter(0, 0, false, false, true, 0, false);

		// Act
		role.ReviveAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(20.0f, shipMock.Object.EmergencyCooldown);
		Assert.True(this.fullScreenMock.Object.enabled);
	}

	[Fact]
	public void ReviveAction_WhenLocalIsCrewmate_DoesNotFlash()
	{
		// Arrange
		ExtremeRoleManager.GameRole[1] = new SpecialCrew();
		Resurrecter role = createInitializedResurrecter(0, 0, false, false, false, 0, false);

		// Act
		role.ReviveAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(this.fullScreenMock.Object.enabled);
	}

	[Fact]
	public void InfoBlock_WhenCannotResurrectAndCanResurrectAfterDeathFalse_ReturnsFalse()
	{
		// Arrange
		Resurrecter role = createInitializedResurrecter(0, 0, false, false, false, 0, false);

		// Act
		bool blocked = role.IsBlockShowMeetingRoleInfo();

		// Assert
		Assert.False(blocked);
	}

	[Fact]
	public void InfoBlock_WhenCannotResurrectAndCanResurrectAfterDeathTrue_ReturnsTrue()
	{
		// Arrange
		Resurrecter role = createInitializedResurrecter(0, 0, true, false, false, 0, false);

		// Act
		bool blocked = role.IsBlockShowMeetingRoleInfo();

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenCannotResurrectAndAfterDeathFalse_MarksAsResurrected()
	{
		// Arrange
		Resurrecter role = createInitializedResurrecter(0, 0, false, false, false, 0, false);
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 0, 2, false, false);
		PlayerControl killer = RoleTestContext.CreatePlayerWithTasks(2, 0, 0, false, false);

		// Act
		role.RolePlayerKilledAction(rolePlayer, killer);

		// Assert
		Assert.True((bool)isResurrectedField.GetValue(role)!);
		Assert.False((bool)isExiledField.GetValue(role)!);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenCanResurrectTrueAndLocalPlayer_StartsReviver()
	{
		// Arrange
		Resurrecter role = createInitializedResurrecter(0, 0, false, false, false, 0, false);
		canResurrectField.SetValue(role, true);
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 0, 2, false, false);
		PlayerControl killer = RoleTestContext.CreatePlayerWithTasks(2, 0, 0, false, false);

		// Act
		role.RolePlayerKilledAction(rolePlayer, killer);

		// Assert
		var reviver = (PlayerReviver)playerReviverField.GetValue(role)!;
		Assert.True(reviver.IsReviving);
		Assert.False((bool)isExiledField.GetValue(role)!);
	}

	[Fact]
	public void ExiledAction_WhenCanResurrectOnExilFalse_DoesNotStartReviveOrMarkResurrected()
	{
		// Arrange
		Resurrecter role = createInitializedResurrecter(0, 0, false, false, false, 0, false);
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 0, 2, false, false);

		// Act
		role.ExiledAction(rolePlayer);

		// Assert
		Assert.False((bool)isResurrectedField.GetValue(role)!);
		Assert.True((bool)isExiledField.GetValue(role)!);
	}

	[Fact]
	public void ExiledAction_WhenCanResurrectOnExilTrueAndCanResurrectTrue_StartsReviver()
	{
		// Arrange
		Resurrecter role = createInitializedResurrecter(0, 0, false, true, false, 0, false);
		canResurrectField.SetValue(role, true);
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 0, 2, false, false);

		// Act
		role.ExiledAction(rolePlayer);

		// Assert
		var reviver = (PlayerReviver)playerReviverField.GetValue(role)!;
		Assert.True(reviver.IsReviving);
		Assert.True((bool)isExiledField.GetValue(role)!);
	}

	[Fact]
	public void Update_WhenDeadAndInfoBlocked_HidesChat()
	{
		// Arrange
		Resurrecter role = createInitializedResurrecter(0, 0, true, false, false, 0, false);
		PlayerControl deadPlayer = RoleTestContext.CreatePlayerWithTasks(1, 0, 2, true, false);

		// Act
		role.Update(deadPlayer);

		// Assert
		Assert.Equal([false], this.chatSetActiveCalls);
	}

	[Fact]
	public void Update_WhenAliveAndTasksReachThresholds_AwakesAndEnablesCanResurrect()
	{
		// Arrange
		Resurrecter role = createInitializedResurrecter(5, 0, false, false, false, 0, true);
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 1, 2, false, false);
		Mock<Il2CppSystem.Collections.Generic.List<PlayerTask>> myTasksMock = RoleTestContext.CreateIl2CppListMock<PlayerTask>(
			new Mock<PlayerTask>(IntPtr.Zero).Object);
		Mock<PlayerControl>.Get(rolePlayer).SetupGet(p => p.myTasks).Returns(myTasksMock.Object);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.True(role.IsAwake);
		Assert.True(role.HasOtherVision);
		Assert.True((bool)canResurrectField.GetValue(role)!);
	}

	[Fact]
	public void ResetOnMeetingStart_SendsResetFlashRpcAndHidesFlasher()
	{
		// Arrange
		Resurrecter role = createInitializedResurrecter(0, 0, false, false, false, 0, false);
		ExtremeRoleManager.GameRole[1] = new SpecialImpostor();
		role.ReviveAction(this.context.LocalPlayerMock.Object);
		if (!this.fullScreenMock.Object.enabled)
		{
			throw new InvalidOperationException("Expected flasher to be enabled before ResetOnMeetingStart.");
		}
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.False(this.fullScreenMock.Object.enabled);
		Assert.Equal(1, this.context.StartRpcCallCount);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenMeetingCounterReachesMax_ResetsCounterAndReplacesTask()
	{
		// Arrange
		Resurrecter role = createInitializedResurrecter(0, 0, false, false, false, 0, false);
		isActiveMeetingCountField.SetValue(role, true);
		meetingCounterField.SetValue(role, 1);

		Mock<NormalPlayerTask> commonTask = new(IntPtr.Zero);
		commonTask.SetupGet(t => t.Index).Returns(7);
		Mock<ShipStatus> shipMock = new(IntPtr.Zero);
		shipMock.SetupGet(s => s.CommonTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>([commonTask.Object]));
		shipMock.SetupGet(s => s.LongTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>(IntPtr.Zero));
		shipMock.SetupGet(s => s.ShortTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>(IntPtr.Zero));
		this.context.SetShipStatus(shipMock.Object);

		Mock<NetworkedPlayerInfo.TaskInfo> taskInfo = new(IntPtr.Zero);
		taskInfo.SetupGet(t => t.Complete).Returns(true);
		taskInfo.SetupGet(t => t.TypeId).Returns((byte)7);
		Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>> taskList = RoleTestContext.CreateIl2CppListMock(taskInfo.Object);
		this.context.LocalPlayerInfoMock.SetupGet(d => d.Tasks).Returns(taskList.Object);
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.False((bool)isActiveMeetingCountField.GetValue(role)!);
		Assert.Equal(0, (int)meetingCounterField.GetValue(role)!);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Contains((byte)1, this.context.WrittenBytes);
	}

	private Resurrecter createInitializedResurrecter(
		int awakeTaskGageSelection,
		int resurrectTaskGageSelection,
		bool canResurrectAfterDeath,
		bool canResurrectOnExil,
		bool isMeetingCoolReset,
		int resetMeetingNumSelection,
		bool hasOtherVision)
	{
		Resurrecter role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Resurrecter.ResurrecterOption.AwakeTaskGage, awakeTaskGageSelection);
		this.context.SetOptionSelection(role.Loader, Resurrecter.ResurrecterOption.ResurrectTaskGage, resurrectTaskGageSelection);
		this.context.SetOptionSelection(role.Loader, Resurrecter.ResurrecterOption.CanResurrectAfterDeath, canResurrectAfterDeath ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Resurrecter.ResurrecterOption.CanResurrectOnExil, canResurrectOnExil ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Resurrecter.ResurrecterOption.IsMeetingCoolResetOnResurrect, isMeetingCoolReset ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Resurrecter.ResurrecterOption.ResurrectTaskResetMeetingNum, resetMeetingNumSelection);
		this.context.SetOptionSelection(role.Loader, RoleCommonOption.HasOtherVision, hasOtherVision ? 1 : 0);
		role.Initialize();
		return role;
	}
}
