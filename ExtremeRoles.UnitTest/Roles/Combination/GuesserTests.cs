using System;

using Moq;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.CustomMonoBehaviour;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination.Guesser;
using ExtremeRoles.Roles.Solo;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral;

using GuesserRole = ExtremeRoles.Roles.Combination.Guesser.Guesser;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class GuesserTests : IDisposable
{
	private readonly RoleTestContext context;

	public GuesserTests()
	{
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Guesser);
		this.context.AddCachedAudio(Sound.Type.Kill);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void GuesserManager_CreateOption_RegistersGuesserRole()
	{
		// Arrange
		GuesserManager manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.NotNull(manager.Loader);
		Assert.Equal(ExtremeRoleId.Guesser, manager.BaseRole.Core.Id);
	}

	[Fact]
	public void AbilityImage_LoadsFromRoleAssetBundle()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(2, 1);

		// Act
		UnityEngine.Sprite sprite = role.AbilityImage;

		// Assert
		Assert.NotNull(sprite);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_RespectsBulletAndPerMeetingLimit()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(2, 1);
		Mock<PlayerVoteArea> pva = new(IntPtr.Zero);
		pva.SetupGet(p => p.PlayerId).Returns((byte)2);

		// Act
		bool initialBlock = role.IsBlockMeetingButtonAbility(pva.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		role.GuessAction(new GuessBehaviour.RoleInfo { Id = ExtremeRoleId.Sheriff, AnothorId = ExtremeRoleId.Null, Team = ExtremeRoles.Roles.API.ExtremeRoleType.Crewmate }, 2);
		bool afterOneGuess = role.IsBlockMeetingButtonAbility(pva.Object);
		role.ResetOnMeetingStart();
		bool afterMeetingReset = role.IsBlockMeetingButtonAbility(pva.Object);
		role.GuessAction(new GuessBehaviour.RoleInfo { Id = ExtremeRoleId.Sheriff, AnothorId = ExtremeRoleId.Null, Team = ExtremeRoles.Roles.API.ExtremeRoleType.Crewmate }, 2);
		role.ResetOnMeetingStart();
		bool afterExhausted = role.IsBlockMeetingButtonAbility(pva.Object);

		// Assert
		Assert.False(initialBlock);
		Assert.True(afterOneGuess);
		Assert.False(afterMeetingReset);
		Assert.True(afterExhausted);
	}

	[Fact]
	public void GuessAction_WhenGuessMatchesTargetRole_KillsTarget()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(1, 1);
		ExtremeRoleManager.GameRole[2] = new Heretic();
		this.context.ResetRpcBuffers();
		GuessBehaviour.RoleInfo guess = new()
		{
			Id = ExtremeRoleId.Heretic,
			AnothorId = ExtremeRoleId.Null,
			Team = ExtremeRoles.Roles.API.ExtremeRoleType.Neutral,
		};

		// Act
		role.GuessAction(guess, 2);

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.Contains((byte)2, this.context.WrittenBytes);
	}

	[Fact]
	public void GuessAction_WhenTargetIsAlwaysMissRole_KillsLocalGuesserInstead()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(1, 1);
		ExtremeRoleManager.GameRole[2] = new ExtremeRoles.Roles.Combination.Avalon.Assassin();
		this.context.ResetRpcBuffers();
		GuessBehaviour.RoleInfo guess = new()
		{
			Id = ExtremeRoleId.Assassin,
			AnothorId = ExtremeRoleId.Null,
			Team = ExtremeRoles.Roles.API.ExtremeRoleType.Impostor,
		};

		// Act
		role.GuessAction(guess, 2);

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.DoesNotContain((byte)2, this.context.WrittenBytes);
		Assert.Contains(this.context.LocalPlayerMock.Object.PlayerId, this.context.WrittenBytes);
	}

	[Fact]
	public void GuessAction_WhenTargetIsVanillaOrMultiAssignOrWrongGuess_EvaluatesBothIds()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(3, 3);
		ExtremeRoleManager.GameRole[2] = new VanillaRoleWrapper(AmongUs.GameOptions.RoleTypes.Crewmate);
		this.context.ResetRpcBuffers();

		// Act (correct vanilla role guess)
		role.GuessAction(new GuessBehaviour.RoleInfo
		{
			Id = (ExtremeRoleId)AmongUs.GameOptions.RoleTypes.Crewmate,
			AnothorId = ExtremeRoleId.Null,
			Team = ExtremeRoles.Roles.API.ExtremeRoleType.Crewmate,
		}, 2);
		bool killedVanillaTarget = this.context.WrittenBytes.Contains((byte)2);

		// Arrange (multi-assign role)
		ExtremeRoles.Roles.Combination.Supporter multi = new();
		multi.AnotherRole = new VanillaRoleWrapper(AmongUs.GameOptions.RoleTypes.Impostor);
		ExtremeRoleManager.GameRole[3] = multi;
		this.context.ResetRpcBuffers();

		// Act (correct multi-assign guess)
		role.GuessAction(new GuessBehaviour.RoleInfo
		{
			Id = ExtremeRoleId.Supporter,
			AnothorId = (ExtremeRoleId)AmongUs.GameOptions.RoleTypes.Impostor,
			Team = ExtremeRoles.Roles.API.ExtremeRoleType.Crewmate,
		}, 3);
		bool killedMultiTarget = this.context.WrittenBytes.Contains((byte)3);

		// Act (wrong guess)
		this.context.ResetRpcBuffers();
		role.GuessAction(new GuessBehaviour.RoleInfo
		{
			Id = ExtremeRoleId.Sheriff,
			AnothorId = ExtremeRoleId.Null,
			Team = ExtremeRoles.Roles.API.ExtremeRoleType.Crewmate,
		}, 3);
		bool suicideOnWrongGuess = this.context.WrittenBytes.Contains(this.context.LocalPlayerMock.Object.PlayerId);

		// Assert
		Assert.True(killedVanillaTarget);
		Assert.True(killedMultiTarget);
		Assert.True(suicideOnWrongGuess);
	}

	[Fact]
	public void GuessAction_WhenTargetRoleMissing_ConsumesBulletWithoutSendingRpc()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(1, 1);
		this.context.ResetRpcBuffers();

		// Act
		role.GuessAction(new GuessBehaviour.RoleInfo
		{
			Id = ExtremeRoleId.Sheriff,
			AnothorId = ExtremeRoleId.Null,
			Team = ExtremeRoles.Roles.API.ExtremeRoleType.Crewmate,
		}, 99);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
		Mock<PlayerVoteArea> pva = new(IntPtr.Zero);
		pva.SetupGet(p => p.PlayerId).Returns((byte)99);
		Assert.True(role.IsBlockMeetingButtonAbility(pva.Object));
	}

	[Fact]
	public void Update_AndResetOnMeetingEnd_ToggleMeetingGuessTextVisibility()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(2, 1);
		Mock<TMPro.TextMeshPro> textMock = new(IntPtr.Zero);
		Mock<UnityEngine.GameObject> textGo = new(IntPtr.Zero);
		textGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<UnityEngine.Transform> textTrans = new(IntPtr.Zero);
		textTrans.SetupProperty(t => t.position);
		textTrans.SetupProperty(t => t.localPosition);
		textTrans.SetupProperty(t => t.localScale);
		textMock.SetupGet(t => t.gameObject).Returns(textGo.Object);
		textMock.SetupGet(t => t.transform).Returns(textTrans.Object);
		textMock.SetupProperty(t => t.alignment);
		textMock.SetupProperty(t => t.color);
		textMock.SetupProperty(t => t.text);
		typeof(GuesserRole)
			.GetField("meetingGuessText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, textMock.Object);

		Mock<MeetingHud> meeting = new(IntPtr.Zero);
		this.context.SetMeetingHud(meeting.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);
		this.context.SetMeetingHud(null);
		role.Update(this.context.LocalPlayerMock.Object);
		role.ResetOnMeetingEnd(null);
		role.ButtonMod(new Mock<PlayerVoteArea>(IntPtr.Zero).Object, new Mock<UiElement>(IntPtr.Zero).Object);

		// Assert
		textGo.Verify(g => g.SetActive(true), Times.Once);
		textGo.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void RoleSpecificInit_EvaluatesDefaultGuessModesAndFlags()
	{
		// Arrange
		GuesserManager manager = new();
		manager.CreateRoleAllOption();
		GuesserRole role = Assert.IsType<GuesserRole>(manager.BaseRole);
		this.context.SetOptionSelection(manager.Loader, GuesserRole.GuesserOption.GuessDefaultRoleMode, (int)GuesserRole.GuessMode.BothGuesser);
		this.context.SetOptionSelection(manager.Loader, GuesserRole.GuesserOption.CanCrewmate, 1);
		this.context.SetOptionSelection(manager.Loader, GuesserRole.GuesserOption.CanImpostor, 1);
		this.context.SetOptionSelection(manager.Loader, GuesserRole.GuesserOption.CanDove, 1);
		this.context.SetOptionSelection(manager.Loader, GuesserRole.GuesserOption.CanMilitant, 1);

		// Act
		role.Initialize();

		// Assert
		bool canGuessNone = (bool)typeof(GuesserRole)
			.GetField("canGuessNoneRole", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.GetValue(role)!;
		GuesserRole.DefaultGuessRole flags = (GuesserRole.DefaultGuessRole)typeof(GuesserRole)
			.GetField("defaultGuessRole", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.GetValue(role)!;
		Assert.True(canGuessNone);
		Assert.True(flags.HasFlag(GuesserRole.DefaultGuessRole.Crewmate));
		Assert.True(flags.HasFlag(GuesserRole.DefaultGuessRole.Impostor));
		Assert.True(flags.HasFlag(GuesserRole.DefaultGuessRole.Dove));
		Assert.True(flags.HasFlag(GuesserRole.DefaultGuessRole.Militant));
	}

	[Fact]
	public void Update_WhenMeetingHudActiveAndNoText_InstantiatesMeetingGuessText()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(2, 1);
		Mock<TMPro.TextMeshPro> taskText = new(IntPtr.Zero);
		Mock<UnityEngine.GameObject> taskGo = new(IntPtr.Zero);
		taskGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<UnityEngine.Transform> taskTrans = new(IntPtr.Zero);
		taskTrans.SetupProperty(t => t.position);
		taskTrans.SetupProperty(t => t.localPosition);
		taskTrans.SetupProperty(t => t.localScale);
		taskText.SetupGet(t => t.gameObject).Returns(taskGo.Object);
		taskText.SetupGet(t => t.transform).Returns(taskTrans.Object);
		taskText.SetupProperty(t => t.alignment);
		taskText.SetupProperty(t => t.color);
		taskText.SetupProperty(t => t.text);
		Mock<TaskPanelBehaviour> taskPanel = new(IntPtr.Zero);
		taskPanel.SetupGet(p => p.taskText).Returns(taskText.Object);
		this.context.HudMock.SetupGet(h => h.TaskPanel).Returns(taskPanel.Object);
		Mock<UnityEngine.Transform> meetingTrans = new(IntPtr.Zero);
		Mock<MeetingHud> meeting = new(IntPtr.Zero);
		meeting.SetupGet(m => m.transform).Returns(meetingTrans.Object);
		this.context.SetMeetingHud(meeting.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		taskGo.Verify(g => g.SetActive(true), Times.Once);
		Assert.Contains("guesserUiInfo", taskText.Object.text);
	}

	[Fact]
	public void GuessAction_WhenTargetProtectedByBodyGuard_KillsLocalGuesserInstead()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(1, 1);
		ExtremeRoleManager.GameRole[2] = new Heretic();
		var blockField = typeof(BodyGuard)
			.GetField("<IsBlockMeetingKill>k__BackingField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
		bool prevBlockMeetingKill = (bool)blockField.GetValue(null)!;
		blockField.SetValue(null, true);
		Mock<Hazel.MessageReader> readerMock = new(IntPtr.Zero);
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)BodyGuard.BodyGuardRpcOps.FeatShield)
			.Returns((byte)5)
			.Returns((byte)2);
		Hazel.MessageReader reader = readerMock.Object;
		BodyGuard.Ability(ref reader);
		this.context.ResetRpcBuffers();

		try
		{
			// Act
			role.GuessAction(new GuessBehaviour.RoleInfo
			{
				Id = ExtremeRoleId.Heretic,
				AnothorId = ExtremeRoleId.Null,
				Team = ExtremeRoles.Roles.API.ExtremeRoleType.Neutral,
			}, 2);

			// Assert
			Assert.True(this.context.StartRpcCallCount >= 1);
			Assert.DoesNotContain((byte)2, this.context.WrittenBytes);
			Assert.Contains(this.context.LocalPlayerMock.Object.PlayerId, this.context.WrittenBytes);
		}
		finally
		{
			blockField.SetValue(null, prevBlockMeetingKill);
			ExtremeRoles.Roles.Solo.Crewmate.BodyGuard.ResetAllShild();
		}
	}

	[Fact]
	public void CreateAbilityAction_WhenPlayerDataMissing_DoesNotOpenUi()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(1, 1);
		Mock<PlayerVoteArea> pva = new(IntPtr.Zero);
		pva.SetupGet(p => p.PlayerId).Returns((byte)99);
		this.context.SetupGameData();

		// Act
		Action openAction = role.CreateAbilityAction(pva.Object);
		openAction();

		// Assert
		Assert.False(role.IsBlockMeetingButtonAbility(pva.Object));
	}

	private GuesserRole createInitializedGuesser(int totalBullets, int maxPerMeeting)
	{
		GuesserManager manager = new();
		manager.CreateRoleAllOption();
		GuesserRole role = Assert.IsType<GuesserRole>(manager.BaseRole);
		this.context.SetOptionSelection(manager.Loader, GuesserRole.GuesserOption.GuessNum, totalBullets - 1);
		this.context.SetOptionSelection(manager.Loader, GuesserRole.GuesserOption.MaxGuessNumWhenMeeting, maxPerMeeting - 1);
		role.Initialize();
		return role;
	}
}
