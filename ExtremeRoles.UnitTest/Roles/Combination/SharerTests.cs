using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SharerTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockMinigameget_InstanceHelper? previousMinigameHelper;

	public SharerTests()
	{
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.SetupArrowTemplate();
			setMinigame(null);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockMinigameget_InstanceHelper.Instance = this.previousMinigameHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void SharerManager_CreateOption_RegistersExpectedRoleAndOption()
	{
		// Arrange
		SharerManager manager = new();

		// Act
		manager.CreateRoleAllOption();
		ExtremeRoleId roleId = manager.BaseRole.Core.Id;
		bool tellKill = manager.Loader.GetValue<Sharer.SharerOption, bool>(Sharer.SharerOption.SharerTellKill);

		// Assert
		Assert.NotNull(manager.Loader);
		Assert.Equal(ExtremeRoleId.Sharer, roleId);
		Assert.True(tellKill);
	}

	[Fact]
	public void TeamTagAndColor_MatchOnlySameControlIdSharer()
	{
		// Arrange
		Sharer self = createInitializedSharer(1, false);
		Sharer partner = createInitializedSharer(1, false);
		Sharer otherGroup = createInitializedSharer(2, false);
		SpecialCrew crew = new();

		// Act
		bool sameTeamPartner = self.IsSameTeam(partner);
		bool sameTeamOtherGroup = self.IsSameTeam(otherGroup);
		bool sameTeamCrew = self.IsSameTeam(crew);
		Color partnerColor = self.GetTargetRoleSeeColor(partner, 2);
		string partnerTag = self.GetRolePlayerNameTag(partner, 2);
		string otherGroupTag = self.GetRolePlayerNameTag(otherGroup, 4);
		string otherTag = self.GetRolePlayerNameTag(crew, 3);

		// Assert
		Assert.True(sameTeamPartner);
		Assert.True(sameTeamOtherGroup);
		Assert.False(sameTeamCrew);
		Assert.Equal(Palette.ImpostorRed, partnerColor);
		Assert.Contains("▽", partnerTag);
		Assert.Equal(string.Empty, otherGroupTag);
		Assert.Equal(string.Empty, otherTag);
	}

	[Fact]
	public void GetFullDescription_ListsAllPlayersWithSameControlId()
	{
		// Arrange
		Sharer self = createInitializedSharer(1, false);
		Sharer partner = createInitializedSharer(1, false);
		Sharer otherGroup = createInitializedSharer(2, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "PartnerSharer", Vector3.zero, false, false);
		var (p3, _) = RoleTestContext.CreatePlayerMock(3, "OtherSharer", Vector3.zero, false, false);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object, p3.Object);
		ExtremeRoleManager.GameRole[1] = self;
		ExtremeRoleManager.GameRole[2] = partner;
		ExtremeRoleManager.GameRole[3] = otherGroup;

		// Act
		string desc = self.GetFullDescription();

		// Assert
		Assert.Contains("LocalPlayer", desc);
		Assert.Contains("PartnerSharer", desc);
		Assert.DoesNotContain("OtherSharer", desc);
	}

	[Fact]
	public void GetIntroDescription_WithMultiplePartners_InitializesContainerAndFormatsNames()
	{
		// Arrange
		Sharer self = createInitializedSharer(1, true);
		Sharer partner1 = createInitializedSharer(1, true);
		Sharer partner2 = createInitializedSharer(1, true);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "PartnerA", new Vector3(1.0f, 2.0f, 0.0f), false, false);
		var (p3, _) = RoleTestContext.CreatePlayerMock(3, "PartnerB", new Vector3(3.0f, 4.0f, 0.0f), false, false);
		var (p4, _) = RoleTestContext.CreatePlayerMock(4, "PartnerC", new Vector3(5.0f, 6.0f, 0.0f), false, false);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object, p3.Object, p4.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		PlayerCache.AddPlayerControl(p3.Object);
		PlayerCache.AddPlayerControl(p4.Object);
		ExtremeRoleManager.GameRole[1] = self;
		ExtremeRoleManager.GameRole[2] = partner1;
		ExtremeRoleManager.GameRole[3] = partner2;
		ExtremeRoleManager.GameRole[4] = createInitializedSharer(1, true);

		// Act
		string intro = self.GetIntroDescription();

		// Assert
		Assert.Contains("PartnerA", intro);
		Assert.Contains("PartnerB", intro);
		Assert.Contains("PartnerC", intro);
		Assert.Contains("andFirst", intro);
		Assert.Contains("and", intro);
	}

	[Theory]
	[InlineData(2, true)]
	[InlineData(99, false)]
	public void SharerContainer_Contains_ReturnsExpectedResult(byte queryId, bool expected)
	{
		// Arrange
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "PartnerA", new Vector3(2.0f, 3.0f, 0.0f), false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		Sharer.SharerContainer container = new([2]);

		// Act
		bool result = container.Contains(queryId);

		// Assert
		Assert.Equal(expected, result);
	}

	[Fact]
	public void SharerContainer_Update_UpdatesArrowTargetToPartnerPosition()
	{
		// Arrange
		Mock<ArrowBehaviour> arrowMock = this.context.SetupArrowTemplate();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "PartnerA", new Vector3(2.0f, 3.0f, 0.0f), false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		Sharer.SharerContainer container = new([2]);

		// Act
		container.Update();

		// Assert
		Assert.Equal(new Vector3(2.0f, 3.0f, 0.0f), arrowMock.Object.target);
	}

	[Fact]
	public void SharerContainer_SetActive_UpdatesArrowGameObject()
	{
		// Arrange
		Mock<ArrowBehaviour> arrowMock = this.context.SetupArrowTemplate();
		Mock<GameObject> goMock = Mock.Get(arrowMock.Object.gameObject);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "PartnerA", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		Sharer.SharerContainer container = new([2]);

		// Act
		container.SetActive(false);

		// Assert
		goMock.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void SharerContainer_Clear_RemovesRegisteredPartners()
	{
		// Arrange
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "PartnerA", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		Sharer.SharerContainer container = new([2]);

		// Act
		container.Clear();
		bool containsAfterClear = container.Contains(2);

		// Assert
		Assert.False(containsAfterClear);
	}

	[Fact]
	public void Update_WhenTaskPhase_UpdatesPartnerArrowTarget()
	{
		// Arrange
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		Sharer self = createInitializedSharer(1, true);
		Sharer partner = createInitializedSharer(1, true);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "PartnerKiller", new Vector3(3.0f, 4.0f, 0.0f), false, false);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoleManager.GameRole[1] = self;
		ExtremeRoleManager.GameRole[2] = partner;
		Mock<ArrowBehaviour> arrowMock = this.context.SetupArrowTemplate();
		_ = self.GetIntroDescription();

		// Act
		self.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(new Vector3(3.0f, 4.0f, 0.0f), arrowMock.Object.target);
	}

	[Fact]
	public void HookMurderPlayer_WhenTellKillEnabledAndPartnerKilled_DisplaysPopUpText()
	{
		// Arrange
		Sharer self = createInitializedSharer(1, true);
		Sharer partner = createInitializedSharer(1, true);
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "PartnerKiller", Vector3.zero, false, false);
		Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
		outfit.SetupGet(o => o.PlayerName).Returns("PartnerKiller");
		p2Info.SetupGet(i => i.DefaultOutfit).Returns(outfit.Object);
		var (victim, _) = RoleTestContext.CreatePlayerMock(5, "Victim", Vector3.zero, true, false);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoleManager.GameRole[1] = self;
		ExtremeRoleManager.GameRole[2] = partner;
		_ = self.GetIntroDescription();

		// Act
		self.HookMurderPlayer(p2.Object, victim.Object);

		// Assert
		Assert.Equal("sharerKill", this.context.PopUpBodyMock.Object.text);
	}

	[Fact]
	public void ResetOnMeetingStart_HidesPartnerArrows()
	{
		// Arrange
		Sharer self = createInitializedSharer(1, true);
		Sharer partner = createInitializedSharer(1, true);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Partner", Vector3.zero, false, false);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoleManager.GameRole[1] = self;
		ExtremeRoleManager.GameRole[2] = partner;
		Mock<ArrowBehaviour> arrowMock = this.context.SetupArrowTemplate();
		Mock<GameObject> goMock = Mock.Get(arrowMock.Object.gameObject);
		_ = self.GetIntroDescription();

		// Act
		self.ResetOnMeetingStart();

		// Assert
		goMock.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void ResetOnMeetingEnd_ShowsPartnerArrows()
	{
		// Arrange
		Sharer self = createInitializedSharer(1, true);
		Sharer partner = createInitializedSharer(1, true);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Partner", Vector3.zero, false, false);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoleManager.GameRole[1] = self;
		ExtremeRoleManager.GameRole[2] = partner;
		Mock<ArrowBehaviour> arrowMock = this.context.SetupArrowTemplate();
		Mock<GameObject> goMock = Mock.Get(arrowMock.Object.gameObject);
		_ = self.GetIntroDescription();
		goMock.Invocations.Clear();

		// Act
		self.ResetOnMeetingEnd(null);

		// Assert
		goMock.Verify(g => g.SetActive(true), Times.Once);
	}

	private Sharer createInitializedSharer(int controlId, bool tellKill)
	{
		SharerManager manager = new();
		manager.CreateRoleAllOption();
		this.context.SetOptionSelection(manager.Loader, Sharer.SharerOption.SharerTellKill, tellKill ? 1 : 0);
		Sharer role = Assert.IsType<Sharer>(manager.BaseRole);
		role.SetControlId(controlId);
		role.Initialize();
		return role;
	}

	private static void setMinigame(Minigame? minigame)
	{
		Mock<MockMinigameget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(minigame!);
		MockMinigameget_InstanceHelper.Instance = helper.Object;
	}
}
