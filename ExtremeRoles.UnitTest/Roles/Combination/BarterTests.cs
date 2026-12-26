using System;
using System.Collections.Generic;
using System.Reflection;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Combination.Barter;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class BarterTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly InnerNet.MockPlayerIdop_ImplicitHelper? previousPlayerIdToByte;
	private readonly InnerNet.MockPlayerIdop_ImplicitHelper2? previousByteToPlayerId;

	public BarterTests()
	{
		this.previousPlayerIdToByte = InnerNet.MockPlayerIdop_ImplicitHelper.Instance;
		this.previousByteToPlayerId = InnerNet.MockPlayerIdop_ImplicitHelper2.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Barter);

			Mock<InnerNet.MockPlayerIdop_ImplicitHelper> idToByte = new();
			idToByte.Setup(h => h.Invoke(It.IsAny<InnerNet.PlayerId>())).Returns((InnerNet.PlayerId id) => id.Value);
			InnerNet.MockPlayerIdop_ImplicitHelper.Instance = idToByte.Object;

			Mock<InnerNet.MockPlayerIdop_ImplicitHelper2> byteToId = new();
			byteToId.Setup(h => h.Invoke(It.IsAny<byte>())).Returns(createPlayerId);
			InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = byteToId.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		InnerNet.MockPlayerIdop_ImplicitHelper.Instance = this.previousPlayerIdToByte!;
		InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = this.previousByteToPlayerId!;
		this.context.Dispose();
	}

	[Fact]
	public void ImpostorAwakeCheck_AfterOneKillWhenTwoRequired_RemainsAsleep()
	{
		// Arrange
		ImpostorAwakeCheck check = new(2);

		// Act
		check.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(check.IsAwake);
	}

	[Fact]
	public void ImpostorAwakeCheck_AfterRequiredKills_Awakes()
	{
		// Arrange
		ImpostorAwakeCheck check = new(2);
		check.Update(this.context.LocalPlayerMock.Object);

		// Act
		check.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(check.IsAwake);
	}

	[Fact]
	public void CrewmateAwakeCheck_WhenTasksIncomplete_RemainsAsleep()
	{
		// Arrange
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);
		setupSingleTask(this.context.LocalPlayerInfoMock, false);
		CrewmateAwakeCheck check = new(100, 1);

		// Act
		check.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(check.IsAwake);
	}

	[Fact]
	public void CrewmateAwakeCheck_WhenDeadAndTaskThresholdsMet_Awakes()
	{
		// Arrange
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);
		setupSingleTask(this.context.LocalPlayerInfoMock, true);
		CrewmateAwakeCheck check = new(100, 1);

		// Act
		check.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(check.IsAwake);
	}

	[Fact]
	public void CastlingNumInfo_Initially_IsUsable()
	{
		// Arrange
		CastlingNumInfo info = new(1, 2);

		// Act
		bool canUse = info.CanUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void CastlingNumInfo_AfterReachingMeetingLimit_BlocksUse()
	{
		// Arrange
		CastlingNumInfo info = new(1, 2);
		info.Use();

		// Act
		bool canUse = info.CanUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void CastlingNumInfo_AfterResetWithRemainingTotal_AllowsUse()
	{
		// Arrange
		CastlingNumInfo info = new(1, 2);
		info.Use();

		// Act
		info.Reset();
		bool canUse = info.CanUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void CastlingNumInfo_AfterTotalExhaustedAndReset_BlocksUse()
	{
		// Arrange
		CastlingNumInfo info = new(1, 2);
		info.Use();
		info.Reset();
		info.Use();

		// Act
		info.Reset();
		bool canUse = info.CanUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void BarterStatus_DistinguishesRandomAndNoneRandomCastling()
	{
		// Arrange
		BarterManager manager = new();
		manager.CreateRoleAllOption();
		this.context.SetOptionSelection(manager.Loader, BarterRole.Option.RandomCastling, 1);
		this.context.SetOptionSelection(manager.Loader, BarterRole.Option.CastlingNum, 1);
		this.context.SetOptionSelection(manager.Loader, BarterRole.Option.MaxCastlingNumWhenMeeting, 2);
		BarterStatus status = new(manager.Loader, false);

		// Act
		bool randomAllowed = status.CanUseRandomCastling();
		bool nonRandomAllowed = status.CanUseNoneRandomCastling();
		string statusText = status.CastlingStatus();

		// Assert
		Assert.True(status.IsRandomCastling);
		Assert.True(randomAllowed);
		Assert.False(nonRandomAllowed);
		Assert.Contains("BarterCastlingInfo", statusText);
	}

	[Fact]
	public void RoleSpecificInit_WhenAsleep_DisablesOtherVisionAndRegistersVoteSwapSystem()
	{
		// Arrange
		BarterRole role = createInitializedRole(70, 1, false);

		// Act
		bool isAwake = role.IsAwake;
		bool systemExists = VoteSwapSystem.TryGet(out _);

		// Assert
		Assert.False(isAwake);
		Assert.False(role.HasOtherVision);
		Assert.True(role.CanCallMeeting);
		Assert.True(systemExists);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenAsleep_ReturnsTrue()
	{
		// Arrange
		BarterRole asleepRole = createInitializedRole(70, 1, false);
		Mock<PlayerVoteArea> pva = new(IntPtr.Zero);
		pva.SetupGet(x => x.PlayerId).Returns(createPlayerId(2));

		// Act
		bool blocked = asleepRole.IsBlockMeetingButtonAbility(pva.Object);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenAwake_ReturnsFalse()
	{
		// Arrange
		BarterRole awakeRole = createInitializedRole(0, 0, false);
		Mock<PlayerVoteArea> pva = new(IntPtr.Zero);
		pva.SetupGet(x => x.PlayerId).Returns(createPlayerId(2));

		// Act
		bool blocked = awakeRole.IsBlockMeetingButtonAbility(pva.Object);

		// Assert
		Assert.False(blocked);
	}

	[Fact]
	public void DisguiseTextAndColor_WhenAsleepCrewmate_ReturnsCrewmateDisguise()
	{
		// Arrange
		BarterRole asleepRole = createInitializedRole(70, 1, false);

		// Act
		Color asleepColor = asleepRole.GetNameColor(false);
		string asleepName = asleepRole.GetColoredRoleName(false);
		string asleepFull = asleepRole.GetFullDescription();

		// Assert
		Assert.Equal(Palette.White, asleepColor);
		Assert.Contains("Crewmate", asleepName);
		Assert.Contains("CrewmateFullDescription", asleepFull);
	}

	[Fact]
	public void DisguiseTextAndColor_WhenAwakeCrewmate_ReturnsBarterInfo()
	{
		// Arrange
		BarterRole awakeRole = createInitializedRole(0, 0, false);

		// Act
		Color awakeColor = awakeRole.GetNameColor(false);
		string awakeName = awakeRole.GetColoredRoleName(false);
		string awakeFull = awakeRole.GetFullDescription();

		// Assert
		Assert.Equal(ColorPalette.BarterUsusuou, awakeColor);
		Assert.Contains("Barter", awakeName);
		Assert.Contains("BarterFullDescription", awakeFull);
	}

	[Fact]
	public void Update_WhenAwakeTasksAndDeadCountMet_AwakesAndAppliesCanCallMeetingOption()
	{
		// Arrange
		BarterRole role = createInitializedRole(100, 1, false);
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);
		setupSingleTask(this.context.LocalPlayerInfoMock, true);
		this.context.LocalPlayerMock.SetupGet(p => p.Data).Returns(this.context.LocalPlayerInfoMock.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.IsAwake);
		Assert.False(role.CanCallMeeting);
	}

	[Fact]
	public void ResetOnMeetingStart_ClearsSelectedSourceAndResetsPerMeetingCount()
	{
		// Arrange
		BarterManager manager = new();
		manager.CreateRoleAllOption();
		BarterRole role = Assert.IsType<BarterRole>(manager.BaseRole);
		this.context.SetOptionSelection(manager.Loader, BarterRole.Option.AwakeTaskRate, 0);
		this.context.SetOptionSelection(manager.Loader, BarterRole.Option.AwakeDeadPlayerNum, 0);
		this.context.SetOptionSelection(manager.Loader, BarterRole.Option.CastlingNum, 0);
		this.context.SetOptionSelection(manager.Loader, BarterRole.Option.MaxCastlingNumWhenMeeting, 1);
		role.Initialize();
		BarterStatus status = Assert.IsType<BarterStatus>(role.Status);
		Mock<PlayerVoteArea> pvaSource = createVoteAreaWithMarkMock(2, out _);
		this.context.AddCachedAssetBundle(ObjectPath.CommonTextureAsset, new Mock<Sprite>(IntPtr.Zero).Object);
		role.CreateAbilityAction(pvaSource.Object)();
		status.UseCastling();

		// Act
		role.ResetOnMeetingStart();
		bool sourceBlockedAfterReset = role.IsBlockMeetingButtonAbility(pvaSource.Object);
		bool canUseAfterReset = status.CanUseNoneRandomCastling();

		// Assert
		Assert.False(sourceBlockedAfterReset);
		Assert.True(canUseAfterReset);
	}

	[Fact]
	public void AbilityImage_LoadsFromRoleAssetBundle()
	{
		// Arrange
		BarterRole role = createInitializedRole(0, 0, false);

		// Act
		Sprite image = role.AbilityImage;

		// Assert
		Assert.NotNull(image);
	}

	[Fact]
	public void ImpostorBarter_WhenAsleep_ReturnsImpostorDisguise()
	{
		// Arrange
		Mock<MockExtensionsToTextColorHelper> textColorHelper = new();
		textColorHelper.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
		MockExtensionsToTextColorHelper? prevTextColor = MockExtensionsToTextColorHelper.Instance;
		MockExtensionsToTextColorHelper.Instance = textColorHelper.Object;
		try
		{
			BarterRole role = createImpostorBarter(1, false);

			// Act
			string asleepName = role.GetColoredRoleName(false);
			Color asleepColor = role.GetNameColor(false);
			string asleepImportant = role.GetImportantText(true);
			string asleepIntro = role.GetIntroDescription();
			string asleepFull = role.GetFullDescription();
			string fakeOption = role.GetFakeOptionString();
			string roleName = role.RoleName;

			// Assert
			Assert.Equal(Palette.ImpostorRed, asleepColor);
			Assert.Contains("Impostor", asleepName);
			Assert.Contains("ImpostorFullDescription", asleepFull);
			Assert.Contains("<color=#FF0000>", asleepImportant);
			Assert.Contains("CrewBlurb", asleepIntro);
			Assert.Equal(string.Empty, fakeOption);
			Assert.Contains("Barter", roleName);
		}
		finally
		{
			MockExtensionsToTextColorHelper.Instance = prevTextColor!;
		}
	}

	[Fact]
	public void ImpostorBarter_TryRolePlayerKillTo_AwakesAndUpdatesDisguiseTexts()
	{
		// Arrange
		Mock<MockExtensionsToTextColorHelper> textColorHelper = new();
		textColorHelper.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
		MockExtensionsToTextColorHelper? prevTextColor = MockExtensionsToTextColorHelper.Instance;
		MockExtensionsToTextColorHelper.Instance = textColorHelper.Object;
		try
		{
			BarterRole role = createImpostorBarter(1, false);
			string asleepName = role.GetColoredRoleName(false);
			string asleepImportant = role.GetImportantText(true);
			string asleepIntro = role.GetIntroDescription();
			var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

			// Act
			bool killResult = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
			string awakeName = role.GetColoredRoleName(false);
			string awakeImportant = role.GetImportantText(true);
			string awakeIntro = role.GetIntroDescription();

			// Assert
			Assert.True(killResult);
			Assert.True(role.IsAwake);
			Assert.NotEqual(asleepName, awakeName);
			Assert.NotEqual(asleepImportant, awakeImportant);
			Assert.NotEqual(asleepIntro, awakeIntro);
		}
		finally
		{
			MockExtensionsToTextColorHelper.Instance = prevTextColor!;
		}
	}

	[Fact]
	public void CreateAbilityAction_FirstClick_SetsSourceAndShowsMark()
	{
		// Arrange
		BarterRole role = createInitializedRole(0, 0, false);
		Mock<PlayerVoteArea> pvaSource = createVoteAreaWithMarkMock(2, out Mock<GameObject> markGo);
		Mock<PlayerVoteArea> pvaTarget = createVoteAreaWithMarkMock(3, out _);
		this.context.AddCachedAssetBundle(ObjectPath.CommonTextureAsset, new Mock<Sprite>(IntPtr.Zero).Object);
		Action sourceAction = role.CreateAbilityAction(pvaSource.Object);

		// Act
		sourceAction();
		bool sourceBlocked = role.IsBlockMeetingButtonAbility(pvaSource.Object);
		bool targetBlocked = role.IsBlockMeetingButtonAbility(pvaTarget.Object);

		// Assert
		Assert.True(sourceBlocked);
		Assert.False(targetBlocked);
		markGo.Verify(g => g.SetActive(true), Times.Once);
	}

	[Fact]
	public void CreateAbilityAction_SecondClick_SwapsVotesHidesMarkAndClearsSource()
	{
		// Arrange
		BarterRole role = createInitializedRole(0, 0, false);
		Mock<PlayerVoteArea> pvaSource = createVoteAreaWithMarkMock(2, out Mock<GameObject> markGo);
		Mock<PlayerVoteArea> pvaTarget = createVoteAreaWithMarkMock(3, out _);
		this.context.AddCachedAssetBundle(ObjectPath.CommonTextureAsset, new Mock<Sprite>(IntPtr.Zero).Object);
		role.CreateAbilityAction(pvaSource.Object)();
		Action targetAction = role.CreateAbilityAction(pvaTarget.Object);
		MockRandomColorHSVHelper? prevColorHsv = MockRandomColorHSVHelper.Instance;
		Mock<MockRandomColorHSVHelper> colorHsv = new();
		colorHsv.Setup(h => h.Invoke()).Returns(Color.white);
		MockRandomColorHSVHelper.Instance = colorHsv.Object;
		try
		{
			// Act
			targetAction();

			// Assert
			markGo.Verify(g => g.SetActive(false), Times.Once);
			Assert.Equal(4, this.context.LastSentSystemBytes.Count);
			Assert.Equal((byte)ExtremeSystemType.VoteSwapSystem, this.context.LastSentSystemBytes[0]);
			Assert.Equal((byte)2, this.context.LastSentSystemBytes[1]);
			Assert.Equal((byte)3, this.context.LastSentSystemBytes[2]);
			Assert.Equal((byte)VoteSwapSystem.ShowOps.ShowOnlyCaller, this.context.LastSentSystemBytes[3]);
		}
		finally
		{
			MockRandomColorHSVHelper.Instance = prevColorHsv!;
		}
	}

	[Fact]
	public void Update_WhenMeetingActiveWithText_ShowsCastlingText()
	{
		// Arrange
		BarterRole role = createInitializedRole(0, 0, false);
		Mock<GameObject> textGo = new(IntPtr.Zero);
		textGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<TextMeshPro> textMock = new(IntPtr.Zero);
		textMock.SetupGet(t => t.gameObject).Returns(textGo.Object);
		textMock.SetupProperty(t => t.text);
		typeof(BarterRole)
			.GetField("meetingCastlingText", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, textMock.Object);
		Mock<MeetingHud> meeting = new(IntPtr.Zero);
		this.context.SetMeetingHud(meeting.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		textGo.Verify(g => g.SetActive(true), Times.Once);
		Assert.Contains("BarterCastlingInfo", textMock.Object.text);
	}

	[Fact]
	public void Update_WhenMeetingInactiveWithText_HidesCastlingText()
	{
		// Arrange
		BarterRole role = createInitializedRole(0, 0, false);
		Mock<GameObject> textGo = new(IntPtr.Zero);
		textGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<TextMeshPro> textMock = new(IntPtr.Zero);
		textMock.SetupGet(t => t.gameObject).Returns(textGo.Object);
		textMock.SetupProperty(t => t.text);
		typeof(BarterRole)
			.GetField("meetingCastlingText", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, textMock.Object);
		this.context.SetMeetingHud(null);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		textGo.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void RandomCastling_WhenMeetingActiveWithAlivePlayers_SwapsVotesAndConsumesCount()
	{
		// Arrange
		MockRandomColorHSVHelper? prevColorHsv = MockRandomColorHSVHelper.Instance;
		MockPlayerVoteAreaget_SkippedVoteHelper? prevSkip = MockPlayerVoteAreaget_SkippedVoteHelper.Instance;
		MockPlayerVoteAreaget_DeadVoteHelper? prevDead = MockPlayerVoteAreaget_DeadVoteHelper.Instance;
		Mock<MockRandomColorHSVHelper> colorHsv = new();
		colorHsv.Setup(h => h.Invoke()).Returns(Color.white);
		MockRandomColorHSVHelper.Instance = colorHsv.Object;
		Mock<MockPlayerVoteAreaget_SkippedVoteHelper> skipHelper = new();
		skipHelper.Setup(h => h.Invoke()).Returns((byte)253);
		MockPlayerVoteAreaget_SkippedVoteHelper.Instance = skipHelper.Object;
		Mock<MockPlayerVoteAreaget_DeadVoteHelper> deadHelper = new();
		deadHelper.Setup(h => h.Invoke()).Returns((byte)254);
		MockPlayerVoteAreaget_DeadVoteHelper.Instance = deadHelper.Object;
		try
		{
			BarterManager manager = new();
			manager.CreateRoleAllOption();
			BarterRole role = Assert.IsType<BarterRole>(manager.BaseRole);
			this.context.SetOptionSelection(manager.Loader, BarterRole.Option.AwakeTaskRate, 0);
			this.context.SetOptionSelection(manager.Loader, BarterRole.Option.AwakeDeadPlayerNum, 0);
			this.context.SetOptionSelection(manager.Loader, BarterRole.Option.RandomCastling, 1);
			this.context.SetOptionSelection(manager.Loader, BarterRole.Option.CastlingNum, 0);
			this.context.SetOptionSelection(manager.Loader, BarterRole.Option.MaxCastlingNumWhenMeeting, 1);
			role.Initialize();

			this.context.AddCachedAssetBundle(ObjectPath.CommonTextureAsset, new Mock<Sprite>(IntPtr.Zero).Object);
			Mock<PlayerVoteArea> p1 = createVoteAreaWithMarkMock(1, out _);
			p1.SetupGet(p => p.AmDead).Returns(false);
			Mock<PlayerVoteArea> p2 = createVoteAreaWithMarkMock(2, out _);
			p2.SetupGet(p => p.AmDead).Returns(false);
			Mock<MeetingHud> meeting = new(IntPtr.Zero);
			meeting.SetupGet(m => m.playerStates).Returns(new Il2CppReferenceArray<PlayerVoteArea>([p1.Object, p2.Object]));
			meeting.SetupGet(m => m.state).Returns(MeetingHud.MeetingStates.Discussion);
			this.context.SetMeetingHud(meeting.Object);

			MethodInfo randomCastlingMethod = typeof(BarterRole)
				.GetMethod("randomCastling", BindingFlags.NonPublic | BindingFlags.Instance)!;
			BarterStatus status = Assert.IsType<BarterStatus>(role.Status);

			// Act
			randomCastlingMethod.Invoke(role, null);
			bool canUseAfter = status.CanUseRandomCastling();

			// Assert
			Assert.False(canUseAfter);
		}
		finally
		{
			MockRandomColorHSVHelper.Instance = prevColorHsv!;
			MockPlayerVoteAreaget_SkippedVoteHelper.Instance = prevSkip!;
			MockPlayerVoteAreaget_DeadVoteHelper.Instance = prevDead!;
		}
	}

	[Fact]
	public void Update_WithRandomButtonAndDiscussionState_ShowsRandomButton()
	{
		// Arrange
		BarterRole role = createInitializedRole(0, 0, false);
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
		Mock<GameObject> btnGo = new(IntPtr.Zero);
		btnGo.SetupGet(g => g.activeSelf).Returns(false);
		btnGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<Transform> btnTrans = new(IntPtr.Zero);
		btnTrans.SetupProperty(t => t.localPosition);
		Mock<AbilityButton> btn = new(IntPtr.Zero);
		btn.SetupGet(b => b.gameObject).Returns(btnGo.Object);
		btn.SetupGet(b => b.transform).Returns(btnTrans.Object);
		typeof(BarterRole)
			.GetField("randomButton", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, btn.Object);
		Mock<Transform> meetingTrans = new(IntPtr.Zero);
		Mock<MeetingHud> meeting = new(IntPtr.Zero);
		meeting.SetupGet(m => m.transform).Returns(meetingTrans.Object);
		meeting.SetupGet(m => m.state).Returns(MeetingHud.MeetingStates.Discussion);
		this.context.SetMeetingHud(meeting.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		btnGo.Verify(g => g.SetActive(true), Times.Once);
	}

	private static InnerNet.PlayerId createPlayerId(byte id)
	{
		object boxed = default(InnerNet.PlayerId);
		typeof(InnerNet.PlayerId)
			.GetField("Value", BindingFlags.Public | BindingFlags.Instance)!
			.SetValue(boxed, id);
		return (InnerNet.PlayerId)boxed;
	}

	private static Mock<PlayerVoteArea> createVoteAreaWithMarkMock(byte playerId, out Mock<GameObject> markGo)
	{
		Mock<Transform> markTrans = new(IntPtr.Zero);
		markTrans.SetupProperty(t => t.localPosition);
		markTrans.SetupProperty(t => t.localScale);
		markGo = new Mock<GameObject>(IntPtr.Zero);
		markGo.SetupProperty(g => g.layer);
		markGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<SpriteRenderer> bgMock = new(IntPtr.Zero);
		bgMock.SetupProperty(s => s.sprite);
		bgMock.SetupProperty(s => s.color);
		bgMock.SetupGet(s => s.transform).Returns(markTrans.Object);
		bgMock.SetupGet(s => s.gameObject).Returns(markGo.Object);
		Mock<Transform> levelTrans = new(IntPtr.Zero);
		Mock<TextMeshPro> levelText = new(IntPtr.Zero);
		levelText.SetupGet(t => t.transform).Returns(levelTrans.Object);
		Mock<PlayerVoteArea> pva = new(IntPtr.Zero);
		pva.SetupGet(p => p.PlayerId).Returns(createPlayerId(playerId));
		pva.SetupGet(p => p.Background).Returns(bgMock.Object);
		pva.SetupGet(p => p.LevelNumberText).Returns(levelText.Object);
		return pva;
	}

	private BarterRole createInitializedRole(int awakeTaskRate, int awakeDeadNum, bool canCallMeeting)
	{
		BarterManager manager = new();
		manager.CreateRoleAllOption();
		BarterRole role = Assert.IsType<BarterRole>(manager.BaseRole);
		this.context.SetOptionSelection(manager.Loader, BarterRole.Option.AwakeTaskRate, awakeTaskRate / 10);
		this.context.SetOptionSelection(manager.Loader, BarterRole.Option.AwakeDeadPlayerNum, awakeDeadNum);
		this.context.SetOptionSelection(manager.Loader, BarterRole.Option.CanCallMeeting, canCallMeeting ? 1 : 0);
		role.Initialize();
		return role;
	}

	private BarterRole createImpostorBarter(int awakeKillNum, bool canCallMeeting)
	{
		BarterManager manager = new();
		manager.CreateRoleAllOption();
		BarterRole role = Assert.IsType<BarterRole>(manager.BaseRole);
		role.Core.Team = ExtremeRoleType.Impostor;
		this.context.SetOptionSelection(manager.Loader, BarterRole.Option.AwakeKillNum, awakeKillNum);
		this.context.SetOptionSelection(manager.Loader, BarterRole.Option.CanCallMeeting, canCallMeeting ? 1 : 0);
		role.Initialize();
		return role;
	}

	private static void setupSingleTask(Mock<NetworkedPlayerInfo> infoMock, bool completed)
	{
		Mock<NetworkedPlayerInfo.TaskInfo> task = new(IntPtr.Zero);
		task.SetupGet(t => t.Complete).Returns(completed);
		Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>> taskList =
			RoleTestContext.CreateIl2CppListMock(task.Object);
		infoMock.SetupGet(i => i.Tasks).Returns(taskList.Object);
	}
}
