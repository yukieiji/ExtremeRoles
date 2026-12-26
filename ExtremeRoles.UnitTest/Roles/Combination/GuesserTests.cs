using System;
using System.Reflection;

using AmongUs.GameOptions;
using Hazel;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.CustomMonoBehaviour;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Combination;
using ExtremeRoles.Roles.Combination.Avalon;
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
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Guesser);
			this.context.AddCachedAudio(Sound.Type.Kill);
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
		Sprite sprite = role.AbilityImage;

		// Assert
		Assert.NotNull(sprite);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_Initially_ReturnsFalse()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(2, 1);
		Mock<PlayerVoteArea> pva = new(IntPtr.Zero);
		pva.SetupGet(p => p.PlayerId).Returns((byte)2);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(pva.Object);

		// Assert
		Assert.False(blocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_AfterPerMeetingLimit_ReturnsTrue()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(2, 1);
		Mock<PlayerVoteArea> pva = new(IntPtr.Zero);
		pva.SetupGet(p => p.PlayerId).Returns((byte)2);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		role.GuessAction(new GuessBehaviour.RoleInfo
		{
			Id = ExtremeRoleId.Sheriff,
			AnothorId = ExtremeRoleId.Null,
			Team = ExtremeRoleType.Crewmate,
		}, 2);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(pva.Object);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_AfterMeetingResetWithRemainingBullets_ReturnsFalse()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(2, 1);
		Mock<PlayerVoteArea> pva = new(IntPtr.Zero);
		pva.SetupGet(p => p.PlayerId).Returns((byte)2);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		role.GuessAction(new GuessBehaviour.RoleInfo
		{
			Id = ExtremeRoleId.Sheriff,
			AnothorId = ExtremeRoleId.Null,
			Team = ExtremeRoleType.Crewmate,
		}, 2);

		// Act
		role.ResetOnMeetingStart();
		bool blocked = role.IsBlockMeetingButtonAbility(pva.Object);

		// Assert
		Assert.False(blocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_AfterAllBulletsExhaustedAndMeetingReset_ReturnsTrue()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(2, 1);
		Mock<PlayerVoteArea> pva = new(IntPtr.Zero);
		pva.SetupGet(p => p.PlayerId).Returns((byte)2);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		GuessBehaviour.RoleInfo guess = new()
		{
			Id = ExtremeRoleId.Sheriff,
			AnothorId = ExtremeRoleId.Null,
			Team = ExtremeRoleType.Crewmate,
		};
		role.GuessAction(guess, 2);
		role.ResetOnMeetingStart();
		role.GuessAction(guess, 2);

		// Act
		role.ResetOnMeetingStart();
		bool blocked = role.IsBlockMeetingButtonAbility(pva.Object);

		// Assert
		Assert.True(blocked);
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
			Team = ExtremeRoleType.Neutral,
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
		ExtremeRoleManager.GameRole[2] = new Assassin();
		this.context.ResetRpcBuffers();
		GuessBehaviour.RoleInfo guess = new()
		{
			Id = ExtremeRoleId.Assassin,
			AnothorId = ExtremeRoleId.Null,
			Team = ExtremeRoleType.Impostor,
		};

		// Act
		role.GuessAction(guess, 2);

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.DoesNotContain((byte)2, this.context.WrittenBytes);
		Assert.Contains(this.context.LocalPlayerMock.Object.PlayerId, this.context.WrittenBytes);
	}

	[Fact]
	public void GuessAction_WhenTargetIsVanillaRoleAndGuessMatches_KillsTarget()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(1, 1);
		ExtremeRoleManager.GameRole[2] = new VanillaRoleWrapper(RoleTypes.Crewmate);
		this.context.ResetRpcBuffers();
		GuessBehaviour.RoleInfo guess = new()
		{
			Id = (ExtremeRoleId)RoleTypes.Crewmate,
			AnothorId = ExtremeRoleId.Null,
			Team = ExtremeRoleType.Crewmate,
		};

		// Act
		role.GuessAction(guess, 2);

		// Assert
		Assert.Contains((byte)2, this.context.WrittenBytes);
	}

	[Fact]
	public void GuessAction_WhenTargetIsMultiAssignRoleAndBothIdsMatch_KillsTarget()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(1, 1);
		Supporter multi = new();
		multi.AnotherRole = new VanillaRoleWrapper(RoleTypes.Impostor);
		ExtremeRoleManager.GameRole[3] = multi;
		this.context.ResetRpcBuffers();
		GuessBehaviour.RoleInfo guess = new()
		{
			Id = ExtremeRoleId.Supporter,
			AnothorId = (ExtremeRoleId)RoleTypes.Impostor,
			Team = ExtremeRoleType.Crewmate,
		};

		// Act
		role.GuessAction(guess, 3);

		// Assert
		Assert.Contains((byte)3, this.context.WrittenBytes);
	}

	[Fact]
	public void GuessAction_WhenGuessIsWrong_KillsLocalGuesserInstead()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(1, 1);
		Supporter multi = new();
		multi.AnotherRole = new VanillaRoleWrapper(RoleTypes.Impostor);
		ExtremeRoleManager.GameRole[3] = multi;
		this.context.ResetRpcBuffers();
		GuessBehaviour.RoleInfo guess = new()
		{
			Id = ExtremeRoleId.Sheriff,
			AnothorId = ExtremeRoleId.Null,
			Team = ExtremeRoleType.Crewmate,
		};

		// Act
		role.GuessAction(guess, 3);

		// Assert
		Assert.Contains(this.context.LocalPlayerMock.Object.PlayerId, this.context.WrittenBytes);
		Assert.DoesNotContain((byte)3, this.context.WrittenBytes);
	}

	[Fact]
	public void GuessAction_WhenTargetRoleMissing_ConsumesBulletWithoutSendingRpc()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(1, 1);
		Mock<PlayerVoteArea> pva = new(IntPtr.Zero);
		pva.SetupGet(p => p.PlayerId).Returns((byte)99);
		this.context.ResetRpcBuffers();

		// Act
		role.GuessAction(new GuessBehaviour.RoleInfo
		{
			Id = ExtremeRoleId.Sheriff,
			AnothorId = ExtremeRoleId.Null,
			Team = ExtremeRoleType.Crewmate,
		}, 99);
		bool blockedAfter = role.IsBlockMeetingButtonAbility(pva.Object);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
		Assert.True(blockedAfter);
	}

	[Fact]
	public void Update_WhenMeetingActiveWithExistingText_ShowsText()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(2, 1);
		Mock<GameObject> textGo = createMeetingTextMock(role);
		Mock<MeetingHud> meeting = new(IntPtr.Zero);
		this.context.SetMeetingHud(meeting.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		textGo.Verify(g => g.SetActive(true), Times.Once);
	}

	[Fact]
	public void Update_WhenMeetingInactiveWithExistingText_HidesText()
	{
		// Arrange
		GuesserRole role = createInitializedGuesser(2, 1);
		Mock<GameObject> textGo = createMeetingTextMock(role);
		this.context.SetMeetingHud(null);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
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
		bool canGuessNone = (bool)typeof(GuesserRole)
			.GetField("canGuessNoneRole", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(role)!;
		GuesserRole.DefaultGuessRole flags = (GuesserRole.DefaultGuessRole)typeof(GuesserRole)
			.GetField("defaultGuessRole", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(role)!;

		// Assert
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
		Mock<TextMeshPro> taskText = new(IntPtr.Zero);
		Mock<GameObject> taskGo = new(IntPtr.Zero);
		taskGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<Transform> taskTrans = new(IntPtr.Zero);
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
		Mock<Transform> meetingTrans = new(IntPtr.Zero);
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
		FieldInfo blockField = typeof(BodyGuard)
			.GetField("<IsBlockMeetingKill>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static)!;
		bool prevBlockMeetingKill = (bool)blockField.GetValue(null)!;

		try
		{
			blockField.SetValue(null, true);
			Mock<MessageReader> readerMock = new(IntPtr.Zero);
			readerMock.SetupSequence(r => r.ReadByte())
				.Returns((byte)BodyGuard.BodyGuardRpcOps.FeatShield)
				.Returns((byte)5)
				.Returns((byte)2);
			MessageReader reader = readerMock.Object;
			BodyGuard.Ability(ref reader);
			this.context.ResetRpcBuffers();

			// Act
			role.GuessAction(new GuessBehaviour.RoleInfo
			{
				Id = ExtremeRoleId.Heretic,
				AnothorId = ExtremeRoleId.Null,
				Team = ExtremeRoleType.Neutral,
			}, 2);

			// Assert
			Assert.True(this.context.StartRpcCallCount >= 1);
			Assert.DoesNotContain((byte)2, this.context.WrittenBytes);
			Assert.Contains(this.context.LocalPlayerMock.Object.PlayerId, this.context.WrittenBytes);
		}
		finally
		{
			blockField.SetValue(null, prevBlockMeetingKill);
			BodyGuard.ResetAllShild();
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
		Action openAction = role.CreateAbilityAction(pva.Object);

		// Act
		openAction();
		bool blocked = role.IsBlockMeetingButtonAbility(pva.Object);
		object? uiPrefab = typeof(GuesserRole)
			.GetField("uiPrefab", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(role);

		// Assert
		Assert.False(blocked);
		Assert.Null(uiPrefab);
	}

	private static Mock<GameObject> createMeetingTextMock(GuesserRole role)
	{
		Mock<TextMeshPro> textMock = new(IntPtr.Zero);
		Mock<GameObject> textGo = new(IntPtr.Zero);
		textGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<Transform> textTrans = new(IntPtr.Zero);
		textTrans.SetupProperty(t => t.position);
		textTrans.SetupProperty(t => t.localPosition);
		textTrans.SetupProperty(t => t.localScale);
		textMock.SetupGet(t => t.gameObject).Returns(textGo.Object);
		textMock.SetupGet(t => t.transform).Returns(textTrans.Object);
		textMock.SetupProperty(t => t.alignment);
		textMock.SetupProperty(t => t.color);
		textMock.SetupProperty(t => t.text);
		typeof(GuesserRole)
			.GetField("meetingGuessText", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, textMock.Object);
		return textGo;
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
