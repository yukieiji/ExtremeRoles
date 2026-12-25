using System;

using AmongUs.GameOptions;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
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
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Barter);

		Mock<InnerNet.MockPlayerIdop_ImplicitHelper> idToByte = new();
		idToByte.Setup(h => h.Invoke(It.IsAny<InnerNet.PlayerId>())).Returns((InnerNet.PlayerId id) => id.Value);
		InnerNet.MockPlayerIdop_ImplicitHelper.Instance = idToByte.Object;

		Mock<InnerNet.MockPlayerIdop_ImplicitHelper2> byteToId = new();
		byteToId.Setup(h => h.Invoke(It.IsAny<byte>())).Returns(createPlayerId);
		InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = byteToId.Object;
	}

	public void Dispose()
	{
		InnerNet.MockPlayerIdop_ImplicitHelper.Instance = this.previousPlayerIdToByte!;
		InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = this.previousByteToPlayerId!;
		this.context.Dispose();
	}

	[Fact]
	public void ImpostorAwakeCheck_AwakesAfterRequiredKills()
	{
		// Arrange
		ImpostorAwakeCheck check = new(2);

		// Act
		bool before = check.IsAwake;
		check.Update(this.context.LocalPlayerMock.Object);
		bool afterOne = check.IsAwake;
		check.Update(this.context.LocalPlayerMock.Object);
		bool afterTwo = check.IsAwake;

		// Assert
		Assert.False(before);
		Assert.False(afterOne);
		Assert.True(afterTwo);
	}

	[Fact]
	public void CrewmateAwakeCheck_AwakesOnlyWhenDeadAndTaskThresholdsMet()
	{
		// Arrange
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);
		setupSingleTask(this.context.LocalPlayerInfoMock, false);
		CrewmateAwakeCheck check = new(100, 1);

		// Act
		check.Update(this.context.LocalPlayerMock.Object);
		bool beforeTasks = check.IsAwake;
		setupSingleTask(this.context.LocalPlayerInfoMock, true);
		check.Update(this.context.LocalPlayerMock.Object);
		bool afterTasks = check.IsAwake;

		// Assert
		Assert.False(beforeTasks);
		Assert.True(afterTasks);
	}

	[Fact]
	public void CastlingNumInfo_TracksPerMeetingAndTotalCountsAndResetsPerMeeting()
	{
		// Arrange
		CastlingNumInfo info = new(1, 2);

		// Act
		bool initiallyUsable = info.CanUse();
		info.Use();
		bool afterFirstUse = info.CanUse();
		info.Reset();
		bool afterReset = info.CanUse();
		info.Use();
		bool afterSecondUse = info.CanUse();
		info.Reset();
		bool afterExhaustedReset = info.CanUse();

		// Assert
		Assert.True(initiallyUsable);
		Assert.False(afterFirstUse);
		Assert.True(afterReset);
		Assert.False(afterSecondUse);
		Assert.False(afterExhaustedReset);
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
	public void IsBlockMeetingButtonAbility_RespectsAwakeStateAndSelectedSource()
	{
		// Arrange
		BarterRole asleepRole = createInitializedRole(70, 1, false);
		Mock<PlayerVoteArea> pva = new(IntPtr.Zero);
		pva.SetupGet(x => x.PlayerId).Returns((byte)2);

		// Act
		bool blockedWhenAsleep = asleepRole.IsBlockMeetingButtonAbility(pva.Object);

		BarterRole awakeRole = createInitializedRole(0, 0, false);
		bool allowedWhenAwake = awakeRole.IsBlockMeetingButtonAbility(pva.Object);

		// Assert
		Assert.True(blockedWhenAsleep);
		Assert.False(allowedWhenAwake);
	}

	[Fact]
	public void DisguiseTextAndColor_ChangeBetweenAsleepAndAwake()
	{
		// Arrange
		BarterRole asleepRole = createInitializedRole(70, 1, false);
		BarterRole awakeRole = createInitializedRole(0, 0, false);

		// Act
		Color asleepColor = asleepRole.GetNameColor(false);
		Color awakeColor = awakeRole.GetNameColor(false);
		string asleepName = asleepRole.GetColoredRoleName(false);
		string awakeName = awakeRole.GetColoredRoleName(false);
		string asleepFull = asleepRole.GetFullDescription();
		string awakeFull = awakeRole.GetFullDescription();

		// Assert
		Assert.Equal(Palette.White, asleepColor);
		Assert.Equal(ColorPalette.BarterUsusuou, awakeColor);
		Assert.Contains("Crewmate", asleepName);
		Assert.NotEqual(asleepName, awakeName);
		Assert.Contains("CrewmateFullDescription", asleepFull);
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
		status.UseCastling();
		typeof(BarterRole)
			.GetField("source", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, (byte)2);

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Null(typeof(BarterRole)
			.GetField("source", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.GetValue(role));
		Assert.True(status.CanUseNoneRandomCastling());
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
	public void ImpostorBarter_TryRolePlayerKillTo_AwakesAndUpdatesDisguiseTexts()
	{
		// Arrange
		Mock<MockExtensionsToTextColorHelper> textColorHelper = new();
		textColorHelper.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
		var prevTextColor = MockExtensionsToTextColorHelper.Instance;
		MockExtensionsToTextColorHelper.Instance = textColorHelper.Object;
		try
		{
			BarterManager manager = new();
			manager.CreateRoleAllOption();
			BarterRole role = Assert.IsType<BarterRole>(manager.BaseRole);
			role.Core.Team = ExtremeRoles.Roles.API.ExtremeRoleType.Impostor;
			this.context.SetOptionSelection(manager.Loader, BarterRole.Option.AwakeKillNum, 1);
			this.context.SetOptionSelection(manager.Loader, BarterRole.Option.CanCallMeeting, 0);
			role.Initialize();
			var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

			// Act
			string asleepName = role.GetColoredRoleName(false);
			Color asleepColor = role.GetNameColor(false);
			string asleepImportant = role.GetImportantText(true);
			string asleepIntro = role.GetIntroDescription();
			string asleepFull = role.GetFullDescription();
			bool killResult = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
			string awakeName = role.GetColoredRoleName(false);
			string awakeImportant = role.GetImportantText(true);
			string awakeIntro = role.GetIntroDescription();

			// Assert
			Assert.True(killResult);
			Assert.True(role.IsAwake);
			Assert.Equal(Palette.ImpostorRed, asleepColor);
			Assert.Contains("Impostor", asleepName);
			Assert.Contains("ImpostorFullDescription", asleepFull);
			Assert.Contains("<color=#FF0000>", asleepImportant);
			Assert.Contains("CrewBlurb", asleepIntro);
			Assert.NotEqual(asleepName, awakeName);
			Assert.NotEqual(asleepImportant, awakeImportant);
			Assert.NotEqual(asleepIntro, awakeIntro);
			Assert.Equal(string.Empty, role.GetFakeOptionString());
			Assert.Contains("Barter", role.RoleName);
		}
		finally
		{
			MockExtensionsToTextColorHelper.Instance = prevTextColor!;
		}
	}

	[Fact]
	public void CreateAbilityAction_FirstClickSetsSource_SecondClickSwapsVotesAndClearsSource()
	{
		// Arrange
		BarterRole role = createInitializedRole(0, 0, false);
		Mock<GameObject> markGo = new(IntPtr.Zero);
		markGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<SpriteRenderer> markSr = new(IntPtr.Zero);
		markSr.SetupGet(s => s.gameObject).Returns(markGo.Object);
		var sourceMark = (System.Collections.Generic.Dictionary<byte, SpriteRenderer>)typeof(BarterRole)
			.GetField("sourceMark", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.GetValue(role)!;
		sourceMark[2] = markSr.Object;

		Mock<Transform> markTrans = new(IntPtr.Zero);
		markTrans.SetupProperty(t => t.localPosition);
		markTrans.SetupProperty(t => t.localScale);
		Mock<GameObject> createdMarkGo = new(IntPtr.Zero);
		createdMarkGo.SetupProperty(g => g.layer);
		createdMarkGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<SpriteRenderer> markBg = new(IntPtr.Zero);
		markBg.SetupProperty(s => s.sprite);
		markBg.SetupGet(s => s.transform).Returns(markTrans.Object);
		markBg.SetupGet(s => s.gameObject).Returns(createdMarkGo.Object);
		Mock<Transform> levelTrans = new(IntPtr.Zero);
		Mock<TMPro.TextMeshPro> levelText = new(IntPtr.Zero);
		levelText.SetupGet(t => t.transform).Returns(levelTrans.Object);
		Mock<PlayerVoteArea> pvaSource = new(IntPtr.Zero);
		pvaSource.SetupGet(p => p.PlayerId).Returns(createPlayerId(2));
		pvaSource.SetupGet(p => p.Background).Returns(markBg.Object);
		pvaSource.SetupGet(p => p.LevelNumberText).Returns(levelText.Object);
		this.context.AddCachedAssetBundle(ObjectPath.CommonTextureAsset, new Mock<Sprite>(IntPtr.Zero).Object);
		Mock<PlayerVoteArea> pvaTarget = new(IntPtr.Zero);
		pvaTarget.SetupGet(p => p.PlayerId).Returns(createPlayerId(3));

		// Act
		var prevColorHsv = MockRandomColorHSVHelper.Instance;
		Mock<MockRandomColorHSVHelper> colorHsv = new();
		colorHsv.Setup(h => h.Invoke()).Returns(Color.white);
		MockRandomColorHSVHelper.Instance = colorHsv.Object;
		try
		{
			role.CreateAbilityAction(pvaSource.Object)();
			bool sourceBlocked = role.IsBlockMeetingButtonAbility(pvaSource.Object);
			bool targetBlocked = role.IsBlockMeetingButtonAbility(pvaTarget.Object);
			role.CreateAbilityAction(pvaTarget.Object)();
			role.ResetOnMeetingEnd(null);

			// Assert
			Assert.True(sourceBlocked);
			Assert.False(targetBlocked);
			markGo.Verify(g => g.SetActive(true), Times.Once);
			markGo.Verify(g => g.SetActive(false), Times.Once);
		}
		finally
		{
			MockRandomColorHSVHelper.Instance = prevColorHsv!;
		}
	}

	[Fact]
	public void Update_WhenMeetingActiveWithText_UpdatesTextVisibility()
	{
		// Arrange
		BarterRole role = createInitializedRole(0, 0, false);
		Mock<GameObject> textGo = new(IntPtr.Zero);
		textGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<TMPro.TextMeshPro> textMock = new(IntPtr.Zero);
		textMock.SetupGet(t => t.gameObject).Returns(textGo.Object);
		textMock.SetupProperty(t => t.text);
		typeof(BarterRole)
			.GetField("meetingCastlingText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, textMock.Object);
		Mock<MeetingHud> meeting = new(IntPtr.Zero);
		this.context.SetMeetingHud(meeting.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);
		this.context.SetMeetingHud(null);
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		textGo.Verify(g => g.SetActive(true), Times.Once);
		textGo.Verify(g => g.SetActive(false), Times.Once);
		Assert.Contains("BarterCastlingInfo", textMock.Object.text);
	}

	[Fact]
	public void RandomCastling_WhenMeetingActiveWithAlivePlayers_SwapsVotesAndConsumesCount()
	{
		// Arrange
		var prevColorHsv = MockRandomColorHSVHelper.Instance;
		var prevSkip = MockPlayerVoteAreaget_SkippedVoteHelper.Instance;
		var prevDead = MockPlayerVoteAreaget_DeadVoteHelper.Instance;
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
			Mock<GameObject> imgGo = new(IntPtr.Zero);
			imgGo.SetupProperty(g => g.layer);
			imgGo.Setup(g => g.SetActive(It.IsAny<bool>()));
			Mock<Transform> imgTrans = new(IntPtr.Zero);
			imgTrans.SetupProperty(t => t.localPosition);
			imgTrans.SetupProperty(t => t.localScale);
			Mock<SpriteRenderer> bgMock = new(IntPtr.Zero);
			bgMock.SetupProperty(s => s.sprite);
			bgMock.SetupProperty(s => s.color);
			bgMock.SetupGet(s => s.gameObject).Returns(imgGo.Object);
			bgMock.SetupGet(s => s.transform).Returns(imgTrans.Object);
			Mock<Transform> lvlTrans = new(IntPtr.Zero);
			Mock<TMPro.TextMeshPro> lvlText = new(IntPtr.Zero);
			lvlText.SetupGet(t => t.transform).Returns(lvlTrans.Object);
			Mock<PlayerVoteArea> p1 = new(IntPtr.Zero);
			p1.SetupGet(p => p.PlayerId).Returns(createPlayerId(1));
			p1.SetupGet(p => p.AmDead).Returns(false);
			p1.SetupGet(p => p.Background).Returns(bgMock.Object);
			p1.SetupGet(p => p.LevelNumberText).Returns(lvlText.Object);
			Mock<PlayerVoteArea> p2 = new(IntPtr.Zero);
			p2.SetupGet(p => p.PlayerId).Returns(createPlayerId(2));
			p2.SetupGet(p => p.AmDead).Returns(false);
			p2.SetupGet(p => p.Background).Returns(bgMock.Object);
			p2.SetupGet(p => p.LevelNumberText).Returns(lvlText.Object);
			Mock<MeetingHud> meeting = new(IntPtr.Zero);
			meeting.SetupGet(m => m.playerStates).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<PlayerVoteArea>([p1.Object, p2.Object]));
			meeting.SetupGet(m => m.state).Returns(MeetingHud.MeetingStates.Discussion);
			this.context.SetMeetingHud(meeting.Object);

			var randomCastlingMethod = typeof(BarterRole)
				.GetMethod("randomCastling", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
			BarterStatus status = Assert.IsType<BarterStatus>(role.Status);

			// Act
			randomCastlingMethod.Invoke(role, null);

			// Assert
			Assert.False(status.CanUseRandomCastling());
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
		Mock<TMPro.TextMeshPro> taskText = new(IntPtr.Zero);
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
			.GetField("randomButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, btn.Object);
		Mock<Transform> meetingTrans = new(IntPtr.Zero);
		Mock<MeetingHud> meeting = new(IntPtr.Zero);
		meeting.SetupGet(m => m.transform).Returns(meetingTrans.Object);
		meeting.SetupGet(m => m.state).Returns(MeetingHud.MeetingStates.Discussion);
		this.context.SetMeetingHud(meeting.Object);
		typeof(BarterRole)
			.GetField("randomCastlingTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, 0.5f);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		btnGo.Verify(g => g.SetActive(true), Times.Once);
	}

	private static InnerNet.PlayerId createPlayerId(byte id)
	{
		object boxed = default(InnerNet.PlayerId);
		typeof(InnerNet.PlayerId)
			.GetField("Value", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)!
			.SetValue(boxed, id);
		return (InnerNet.PlayerId)boxed;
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

	private static void setupSingleTask(Mock<NetworkedPlayerInfo> infoMock, bool completed)
	{
		Mock<NetworkedPlayerInfo.TaskInfo> task = new(IntPtr.Zero);
		task.SetupGet(t => t.Complete).Returns(completed);
		Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>> taskList =
			RoleTestContext.CreateIl2CppListMock(task.Object);
		infoMock.SetupGet(i => i.Tasks).Returns(taskList.Object);
	}
}
