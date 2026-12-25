using System;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class WhisperTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockMinigameget_InstanceHelper? previousMinigameHelper;

	public WhisperTests()
	{
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		this.context.SetProgressState(GameProgressSystem.Progress.Task);

		Mock<MockMinigameget_InstanceHelper> minigameHelper = new();
		minigameHelper.Setup(h => h.Invoke()).Returns((Minigame)null!);
		MockMinigameget_InstanceHelper.Instance = minigameHelper.Object;
	}

	public void Dispose()
	{
		MockMinigameget_InstanceHelper.Instance = this.previousMinigameHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Whisper);
		Whisper role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(2.0f, role.Loader.GetValue<Whisper.WhisperOption, float>(Whisper.WhisperOption.AbilityOffTime));
		Assert.Equal(4.0f, role.Loader.GetValue<Whisper.WhisperOption, float>(Whisper.WhisperOption.AbilityOnTime));
		Assert.Equal(3.0f, role.Loader.GetValue<Whisper.WhisperOption, float>(Whisper.WhisperOption.TellTextTime));
		Assert.Equal(3, role.Loader.GetValue<Whisper.WhisperOption, int>(Whisper.WhisperOption.MaxTellText));
		Assert.False(role.Loader.GetValue<Whisper.WhisperOption, bool>(Whisper.WhisperOption.EnableAwakeAbility));
	}

	[Fact]
	public void Update_WhenStandingStillUntilTimerExpires_TogglesAbilityOnAndOff()
	{
		// Arrange
		Whisper role = createInitializedWhisper(false, 0);
		FieldInfo isAbilityOnField = typeof(Whisper).GetField("isAbilityOn", BindingFlags.NonPublic | BindingFlags.Instance)!;
		FieldInfo timerField = typeof(Whisper).GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)!;

		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(1.0f, 1.0f));
		role.Update(this.context.LocalPlayerMock.Object);
		Assert.True((bool)isAbilityOnField.GetValue(role)!);

		// Force timer to expire while ON -> toggles OFF
		timerField.SetValue(role, -0.1f);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False((bool)isAbilityOnField.GetValue(role)!);

		// Arrange (expire again while OFF -> toggles ON)
		timerField.SetValue(role, -0.1f);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True((bool)isAbilityOnField.GetValue(role)!);
	}

	[Fact]
	public void Update_WhenPlayerMoves_ResetsAbilityOff()
	{
		// Arrange
		Whisper role = createInitializedWhisper(false, 0);
		FieldInfo isAbilityOnField = typeof(Whisper).GetField("isAbilityOn", BindingFlags.NonPublic | BindingFlags.Instance)!;
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(0f, 0f));
		role.Update(this.context.LocalPlayerMock.Object);
		isAbilityOnField.SetValue(role, true);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(5.0f, 0f));

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False((bool)isAbilityOnField.GetValue(role)!);
	}

	[Fact]
	public void Update_WhenAwakeAbilityEnabledAndTaskGageReached_SetsAwakeTrue()
	{
		// Arrange
		Whisper role = createInitializedWhisper(true, 5);
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 1, 2, false, false);
		Mock<PlayerControl>.Get(rolePlayer).Setup(p => p.GetTruePosition()).Returns(Vector2.zero);

		// Act
		role.Update(rolePlayer);

		// Assert
		FieldInfo isAwakeField = typeof(Whisper).GetField("isAwake", BindingFlags.NonPublic | BindingFlags.Instance)!;
		Assert.True((bool)isAwakeField.GetValue(role)!);
	}

	[Fact]
	public void HookMurderPlayer_WhenAbilityOff_DoesNotShowPopUp()
	{
		// Arrange
		Whisper role = createInitializedWhisper(false, 0);
		this.context.PopUpBodyMock.Object.text = string.Empty;
		var (sourceMock, _) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(3, "Victim", new Vector3(3f, 0f, 0f), false, false);

		// Act
		role.HookMurderPlayer(sourceMock.Object, targetMock.Object);

		// Assert
		Assert.Equal(string.Empty, this.context.PopUpBodyMock.Object.text);
	}

	[Fact]
	public void HookMurderPlayer_WhenMeetingActive_DoesNotShowPopUp()
	{
		// Arrange
		Whisper role = createInitializedWhisper(false, 0);
		FieldInfo isAbilityOnField = typeof(Whisper).GetField("isAbilityOn", BindingFlags.NonPublic | BindingFlags.Instance)!;
		isAbilityOnField.SetValue(role, true);
		this.context.SetMeetingHud(new Mock<MeetingHud>(IntPtr.Zero).Object);
		this.context.PopUpBodyMock.Object.text = string.Empty;
		var (sourceMock, _) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(3, "Victim", new Vector3(3f, 0f, 0f), false, false);

		// Act
		role.HookMurderPlayer(sourceMock.Object, targetMock.Object);

		// Assert
		Assert.Equal(string.Empty, this.context.PopUpBodyMock.Object.text);
	}

	[Fact]
	public void ResetOnMeetingStart_ClearsPopUpAndHidesAbilityTextWithoutError()
	{
		// Arrange
		Whisper role = createInitializedWhisper(false, 0);
		role.Update(this.context.LocalPlayerMock.Object);

		// Act
		Exception? ex = Record.Exception(() => role.ResetOnMeetingStart());

		// Assert
		Assert.Null(ex);
	}

	private Whisper createInitializedWhisper(bool enableAwakeAbility, int abilityTaskGageSelection)
	{
		Whisper role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Whisper.WhisperOption.EnableAwakeAbility, enableAwakeAbility ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Whisper.WhisperOption.AbilityTaskGage, abilityTaskGageSelection);
		role.Initialize();
		return role;
	}
}
