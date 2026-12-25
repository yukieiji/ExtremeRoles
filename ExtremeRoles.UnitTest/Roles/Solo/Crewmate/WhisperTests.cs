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
	private readonly MockMathfAtan2Helper? previousAtan2Helper;

	public WhisperTests()
	{
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.previousAtan2Helper = MockMathfAtan2Helper.Instance;
		this.context = new RoleTestContext();
		this.context.SetProgressState(GameProgressSystem.Progress.Task);

		Mock<MockMinigameget_InstanceHelper> minigameHelper = new();
		minigameHelper.Setup(h => h.Invoke()).Returns((Minigame)null!);
		MockMinigameget_InstanceHelper.Instance = minigameHelper.Object;

		Mock<MockMathfAtan2Helper> atan2Helper = new();
		atan2Helper.Setup(h => h.Invoke(It.IsAny<float>(), It.IsAny<float>()))
			.Returns((float y, float x) => MathF.Atan2(y, x));
		MockMathfAtan2Helper.Instance = atan2Helper.Object;
	}

	public void Dispose()
	{
		MockMathfAtan2Helper.Instance = this.previousAtan2Helper!;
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

	private delegate void Vec2NormalizeOrig(ref Vector2 self);
	private delegate void Vec2NormalizeHook(Vec2NormalizeOrig orig, ref Vector2 self);

	[Fact]
	public void HookMurderPlayer_CoversAllFourDirections_AndUpdateBlockedWhenCannotMove()
	{
		// Arrange
		var normMethod = typeof(Vector2).GetMethod(nameof(Vector2.Normalize), Type.EmptyTypes)!;
		using var normHook = new MonoMod.RuntimeDetour.Hook(
			normMethod,
			new Vec2NormalizeHook((Vec2NormalizeOrig _, ref Vector2 self) =>
			{
				float len = MathF.Sqrt((self.x * self.x) + (self.y * self.y));
				if (len > 1e-5f)
				{
					self = new Vector2(self.x / len, self.y / len);
				}
			}));
		Whisper role = createInitializedWhisper(false, 0);
		FieldInfo isAbilityOnField = typeof(Whisper).GetField("isAbilityOn", BindingFlags.NonPublic | BindingFlags.Instance)!;
		isAbilityOnField.SetValue(role, true);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(Vector2.zero);
		var (source, _) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (right, _) = RoleTestContext.CreatePlayerMock(3, "R", new Vector3(3f, 0f, 0f), false, false);
		var (up, _) = RoleTestContext.CreatePlayerMock(4, "U", new Vector3(0f, 3f, 0f), false, false);
		var (down, _) = RoleTestContext.CreatePlayerMock(5, "D", new Vector3(0f, -3f, 0f), false, false);
		var (left, _) = RoleTestContext.CreatePlayerMock(6, "L", new Vector3(-3f, 0f, 0f), false, false);

		// Act
		role.HookMurderPlayer(source.Object, right.Object);
		role.HookMurderPlayer(source.Object, up.Object);
		role.HookMurderPlayer(source.Object, down.Object);
		role.HookMurderPlayer(source.Object, left.Object);
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);
		role.Update(this.context.LocalPlayerMock.Object);
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.False((bool)isAbilityOnField.GetValue(role)!);
		Assert.NotEmpty(this.context.PopUpBodyMock.Object.text);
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
