using System;
using System.Collections.Generic;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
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
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		this.context.SetupArrowTemplate();
		setMinigame(null);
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

		// Assert
		Assert.NotNull(manager.Loader);
		Assert.Equal(ExtremeRoleId.Sharer, manager.BaseRole.Core.Id);
		Assert.True(manager.Loader.GetValue<Sharer.SharerOption, bool>(Sharer.SharerOption.SharerTellKill));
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

	[Fact]
	public void SharerContainer_UpdateSetActiveAndClear_ManagePartnerArrows()
	{
		// Arrange
		Mock<ArrowBehaviour> arrowMock = this.context.SetupArrowTemplate();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "PartnerA", new Vector3(2.0f, 3.0f, 0.0f), false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		Sharer.SharerContainer container = new([2]);

		// Act
		bool containsPartner = container.Contains(2);
		bool containsOther = container.Contains(99);
		container.Update();
		container.SetActive(false);
		container.Clear();

		// Assert
		Assert.True(containsPartner);
		Assert.False(containsOther);
		Assert.Equal(new Vector3(2.0f, 3.0f, 0.0f), arrowMock.Object.target);
	}

	[Fact]
	public void Update_HookMurderPlayer_AndMeetingHooks_RunFullLifecycle()
	{
		// Arrange
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		Sharer self = createInitializedSharer(1, true);
		Sharer partner = createInitializedSharer(1, true);
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "PartnerKiller", new Vector3(3.0f, 4.0f, 0.0f), false, false);
		Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
		outfit.SetupGet(o => o.PlayerName).Returns("PartnerKiller");
		p2Info.SetupGet(i => i.DefaultOutfit).Returns(outfit.Object);
		var (victim, _) = RoleTestContext.CreatePlayerMock(5, "Victim", Vector3.zero, true, false);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoleManager.GameRole[1] = self;
		ExtremeRoleManager.GameRole[2] = partner;

		Mock<ArrowBehaviour> arrowMock = this.context.SetupArrowTemplate();
		_ = self.GetIntroDescription();

		// Act
		self.Update(this.context.LocalPlayerMock.Object);
		self.HookMurderPlayer(p2.Object, victim.Object);
		self.ResetOnMeetingStart();
		self.ResetOnMeetingEnd(null);

		// Assert
		Assert.Equal(new Vector3(3.0f, 4.0f, 0.0f), arrowMock.Object.target);
	}

	private static Sharer createInitializedSharer(int controlId, bool tellKill)
	{
		SharerManager manager = new();
		manager.CreateRoleAllOption();
		if (manager.Loader.TryGet(Sharer.SharerOption.SharerTellKill, out var opt) && opt is not null)
		{
			opt.Selection = tellKill ? 1 : 0;
		}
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
