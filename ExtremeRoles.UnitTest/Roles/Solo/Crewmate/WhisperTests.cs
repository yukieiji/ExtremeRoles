using System;
using System.Collections.Generic;
using System.Reflection;

using MonoMod.RuntimeDetour;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class WhisperTests : IDisposable
{
	private delegate void Vec2NormalizeOrig(ref Vector2 self);
	private delegate void Vec2NormalizeHook(Vec2NormalizeOrig orig, ref Vector2 self);
	private delegate bool TryGetPlayerRoomOrig(PlayerControl player, out SystemTypes? roomId);
	private delegate bool TryGetPlayerRoomHook(TryGetPlayerRoomOrig orig, PlayerControl player, out SystemTypes? roomId);

	private static readonly FieldInfo isAbilityOnField = typeof(Whisper)
		.GetField("isAbilityOn", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo timerField = typeof(Whisper)
		.GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo isAwakeField = typeof(Whisper)
		.GetField("isAwake", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo abilityTextField = typeof(Whisper)
		.GetField("abilityText", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly MethodInfo tryGetPlayerRoomMethod = typeof(Player)
		.GetMethod(nameof(Player.TryGetPlayerRoom), BindingFlags.Public | BindingFlags.Static)!;

	private readonly RoleTestContext context;
	private readonly MockMinigameget_InstanceHelper? previousMinigameHelper;
	private readonly MockMathfAtan2Helper? previousAtan2Helper;
	private readonly MockObjectDestroyHelper2? previousDestroyHelper;
	private readonly Mock<MockObjectDestroyHelper2> destroyHelperMock;

	public WhisperTests()
	{
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.previousAtan2Helper = MockMathfAtan2Helper.Instance;
		this.previousDestroyHelper = MockObjectDestroyHelper2.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.SetProgressState(GameProgressSystem.Progress.Task);

			Mock<MockMinigameget_InstanceHelper> minigameHelper = new();
			minigameHelper.Setup(h => h.Invoke()).Returns((Minigame)null!);
			MockMinigameget_InstanceHelper.Instance = minigameHelper.Object;

			Mock<MockMathfAtan2Helper> atan2Helper = new();
			atan2Helper.Setup(h => h.Invoke(It.IsAny<float>(), It.IsAny<float>()))
				.Returns((float y, float x) => MathF.Atan2(y, x));
			MockMathfAtan2Helper.Instance = atan2Helper.Object;

			this.destroyHelperMock = new Mock<MockObjectDestroyHelper2>();
			this.destroyHelperMock.Setup(d => d.Invoke(It.IsAny<UnityEngine.Object>()));
			MockObjectDestroyHelper2.Instance = this.destroyHelperMock.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockObjectDestroyHelper2.Instance = this.previousDestroyHelper!;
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
	public void Update_WhenAbilityOnAndTimerExpires_TogglesAbilityOff()
	{
		// Arrange
		Whisper role = createInitializedWhisper(false, 0);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(1.0f, 1.0f));
		role.Update(this.context.LocalPlayerMock.Object);
		isAbilityOnField.SetValue(role, true);
		timerField.SetValue(role, -0.1f);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False((bool)isAbilityOnField.GetValue(role)!);
	}

	[Fact]
	public void Update_WhenAbilityOffAndTimerExpires_TogglesAbilityOn()
	{
		// Arrange
		Whisper role = createInitializedWhisper(false, 0);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(1.0f, 1.0f));
		role.Update(this.context.LocalPlayerMock.Object);
		isAbilityOnField.SetValue(role, false);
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
	public void Update_WhenPlayerCannotMove_ResetsAbilityOffAndHidesText()
	{
		// Arrange
		Whisper role = createInitializedWhisper(false, 0);
		List<bool> activeCalls = [];
		setupTrackedAbilityText(role, activeCalls);
		isAbilityOnField.SetValue(role, true);
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False((bool)isAbilityOnField.GetValue(role)!);
		Assert.Contains(false, activeCalls);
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

	[Theory]
	[InlineData(3f, 0f, "right")]
	[InlineData(0f, 3f, "up")]
	[InlineData(0f, -3f, "down")]
	[InlineData(-3f, 0f, "left")]
	public void HookMurderPlayer_FormatsExpectedDirection(float targetX, float targetY, string expectedDirection)
	{
		// Arrange
		using Hook normHook = createNormalizeHook();
		this.context.TranslationMock
			.Setup(t => t.GetString("killedText", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("{0}:{1}");
		Whisper role = createInitializedWhisper(false, 0);
		isAbilityOnField.SetValue(role, true);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(Vector2.zero);
		var (source, _) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (target, _) = RoleTestContext.CreatePlayerMock(3, "Victim", new Vector3(targetX, targetY, 0f), false, false);

		// Act
		role.HookMurderPlayer(source.Object, target.Object);

		// Assert
		Assert.StartsWith($"{expectedDirection}:", this.context.PopUpBodyMock.Object.text);
	}

	[Fact]
	public void HookMurderPlayer_WhenAwakeAbilityEnabledAndInRoom_IncludesRoomName()
	{
		// Arrange
		using Hook normHook = createNormalizeHook();
		using Hook roomHook = new(
			tryGetPlayerRoomMethod,
			new TryGetPlayerRoomHook((_, _, out roomId) =>
			{
				roomId = SystemTypes.Electrical;
				return true;
			}));
		this.context.TranslationMock
			.Setup(t => t.GetString("killedTextWithRoom", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("{0}|{1}|{2}");
		Whisper role = createInitializedWhisper(true, 0);
		isAbilityOnField.SetValue(role, true);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(Vector2.zero);
		var (source, _) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (target, _) = RoleTestContext.CreatePlayerMock(3, "Victim", new Vector3(3f, 0f, 0f), false, false);

		// Act
		role.HookMurderPlayer(source.Object, target.Object);

		// Assert
		Assert.StartsWith("right|Electrical|", this.context.PopUpBodyMock.Object.text);
	}

	[Fact]
	public void ResetOnMeetingStart_ClearsPopUpAndHidesAbilityText()
	{
		// Arrange
		using Hook normHook = createNormalizeHook();
		Whisper role = createInitializedWhisper(false, 0);
		List<bool> activeCalls = [];
		setupTrackedAbilityText(role, activeCalls);
		isAbilityOnField.SetValue(role, true);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(Vector2.zero);
		var (source, _) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (target, _) = RoleTestContext.CreatePlayerMock(3, "Victim", new Vector3(3f, 0f, 0f), false, false);
		role.HookMurderPlayer(source.Object, target.Object);
		this.destroyHelperMock.Invocations.Clear();
		activeCalls.Clear();

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Equal([false], activeCalls);
		this.destroyHelperMock.Verify(d => d.Invoke(It.IsAny<UnityEngine.Object>()), Times.Once);
	}

	private static Hook createNormalizeHook()
	{
		MethodInfo normMethod = typeof(Vector2).GetMethod(nameof(Vector2.Normalize), Type.EmptyTypes)!;
		return new Hook(
			normMethod,
			new Vec2NormalizeHook((Vec2NormalizeOrig _, ref Vector2 self) =>
			{
				float len = MathF.Sqrt((self.x * self.x) + (self.y * self.y));
				if (len > 1e-5f)
				{
					self = new Vector2(self.x / len, self.y / len);
				}
			}));
	}

	private static TextMeshPro setupTrackedAbilityText(Whisper role, List<bool> activeCalls)
	{
		Mock<GameObject> goMock = new(IntPtr.Zero);
		goMock.Setup(g => g.SetActive(It.IsAny<bool>())).Callback((bool active) => activeCalls.Add(active));
		Mock<TextMeshPro> textMock = new(IntPtr.Zero);
		textMock.SetupGet(t => t.gameObject).Returns(goMock.Object);
		textMock.SetupProperty(t => t.text);
		textMock.SetupProperty(t => t.color);
		abilityTextField.SetValue(role, textMock.Object);
		return textMock.Object;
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
