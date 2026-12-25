using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Combination;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class BuddyTests : IDisposable
{
	private readonly RoleTestContext context;

	public BuddyTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeTaskGageIsZero_AwakesImmediatelyAndKeepsVision()
	{
		// Arrange
		Buddy role = createInitializedBuddy(0, true);

		// Act
		bool isAwake = role.IsAwake;

		// Assert
		Assert.True(isAwake);
		Assert.True(role.HasOtherVision);
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeTaskGagePositive_StartsAsleepAndDisablesVision()
	{
		// Arrange
		Buddy role = createInitializedBuddy(50, true);

		// Act
		bool isAwake = role.IsAwake;

		// Assert
		Assert.False(isAwake);
		Assert.False(role.HasOtherVision);
	}

	[Fact]
	public void BuddyContainer_TracksMembersAndFormatsOtherNames()
	{
		// Arrange
		var (_, other1) = RoleTestContext.CreatePlayerMock(2, "Alice", Vector3.zero, false, false);
		var (_, other2) = RoleTestContext.CreatePlayerMock(3, "Bob", Vector3.zero, false, false);
		var (_, other3) = RoleTestContext.CreatePlayerMock(4, "Carol", Vector3.zero, false, false);
		Buddy.BuddyContainer container = new();
		container.Add(this.context.LocalPlayerInfoMock.Object);
		container.Add(other1.Object);
		container.Add(other2.Object);
		container.Add(other3.Object);

		// Act
		bool containsLocal = container.Contains(this.context.LocalPlayerInfoMock.Object);
		bool containsAliceById = container.Contains((byte)2);
		bool containsUnknown = container.Contains((byte)99);
		string allNames = container.GetAllPlayerName();

		// Assert
		Assert.True(containsLocal);
		Assert.True(containsAliceById);
		Assert.False(containsUnknown);
		Assert.Contains("Alice", allNames);
		Assert.Contains("Bob", allNames);
		Assert.Contains("Carol", allNames);
		Assert.DoesNotContain("LocalPlayer", allNames);
	}

	[Fact]
	public void IntroBeginSetUp_WhenAsleepWithAnotherRole_HidesAnotherRoleUntilAwake()
	{
		// Arrange
		Buddy buddy = createInitializedBuddy(50, true);
		buddy.SetControlId(7);
		SpecialCrew hiddenRole = new();
		buddy.CanHasAnotherRole = true;
		buddy.AnotherRole = hiddenRole;
		ExtremeRoleManager.GameRole[this.context.LocalPlayerInfoMock.Object.PlayerId] = buddy;
		setupSingleTask(this.context.LocalPlayerInfoMock, false);

		// Act
		buddy.IntroBeginSetUp();

		// Assert
		Assert.Null(buddy.AnotherRole);
		Assert.False(buddy.CanHasAnotherRole);
	}

	[Fact]
	public void Update_WhenTaskGageBelowThreshold_StaysAsleep()
	{
		// Arrange
		Buddy buddy = createInitializedBuddy(50, true);
		buddy.SetControlId(7);
		ExtremeRoleManager.GameRole[this.context.LocalPlayerInfoMock.Object.PlayerId] = buddy;
		setupSingleTask(this.context.LocalPlayerInfoMock, false);
		buddy.IntroBeginSetUp();

		// Act
		buddy.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(buddy.IsAwake);
		Assert.False(buddy.HasOtherVision);
	}

	[Fact]
	public void Update_WhenTaskGageMeetsThreshold_AwakesRestoresVisionAndAnotherRole()
	{
		// Arrange
		Buddy buddy = createInitializedBuddy(50, true);
		buddy.SetControlId(7);
		SpecialCrew hiddenRole = new();
		buddy.CanHasAnotherRole = true;
		buddy.AnotherRole = hiddenRole;
		ExtremeRoleManager.GameRole[this.context.LocalPlayerInfoMock.Object.PlayerId] = buddy;
		setupSingleTask(this.context.LocalPlayerInfoMock, true);
		buddy.IntroBeginSetUp();

		// Act
		buddy.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(buddy.IsAwake);
		Assert.True(buddy.HasOtherVision);
		Assert.Same(hiddenRole, buddy.AnotherRole);
		Assert.True(buddy.CanHasAnotherRole);
	}

	[Fact]
	public void GetTargetRoleSeeColor_AndNameTag_HighlightBuddyOnlyWhenAwake()
	{
		// Arrange
		Buddy buddy = createInitializedBuddy(0, false);
		buddy.SetControlId(7);
		Buddy partner = createInitializedBuddy(0, false);
		partner.SetControlId(7);
		var (_, partnerInfo) = RoleTestContext.CreatePlayerMock(2, "Partner", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, partnerInfo.Object);
		ExtremeRoleManager.GameRole[this.context.LocalPlayerInfoMock.Object.PlayerId] = buddy;
		ExtremeRoleManager.GameRole[partnerInfo.Object.PlayerId] = partner;
		buddy.IntroBeginSetUp();

		// Act
		Color partnerColor = buddy.GetTargetRoleSeeColor(partner, 2);
		string partnerTag = buddy.GetRolePlayerNameTag(partner, 2);
		string strangerTag = buddy.GetRolePlayerNameTag(new SpecialCrew(), 99);

		// Assert
		Assert.Equal(ColorPalette.BuddyOrange, partnerColor);
		Assert.Contains("●", partnerTag);
		Assert.Equal(string.Empty, strangerTag);
	}

	[Fact]
	public void DisguiseTextAndColor_DifferByAwakeAndTruthColorFlags()
	{
		// Arrange
		Buddy buddy = createInitializedBuddy(50, false);
		buddy.SetControlId(7);
		ExtremeRoleManager.GameRole[this.context.LocalPlayerInfoMock.Object.PlayerId] = buddy;

		// Act
		Color asleepColor = buddy.GetNameColor(false);
		Color truthColor = buddy.GetNameColor(true);
		string asleepName = buddy.GetColoredRoleName(false);
		string truthName = buddy.GetColoredRoleName(true);
		string asleepImportant = buddy.GetImportantText(true);
		string asleepIntro = buddy.GetIntroDescription();
		string asleepFull = buddy.GetFullDescription();

		// Assert
		Assert.Equal(Palette.White, asleepColor);
		Assert.Equal(ColorPalette.BuddyOrange, truthColor);
		Assert.Contains("Crewmate", asleepName);
		Assert.NotEqual(asleepName, truthName);
		Assert.Contains("crewImportantText", asleepImportant);
		Assert.Contains("CrewBlurb", asleepIntro);
		Assert.Contains("CrewmateFullDescription", asleepFull);
	}

	private Buddy createInitializedBuddy(int awakePercentSelection, bool hasOtherVision)
	{
		BuddyManager manager = new();
		manager.CreateRoleAllOption();
		Buddy role = Assert.IsType<Buddy>(manager.BaseRole);
		this.context.SetOptionSelection(manager.Loader, RoleCommonOption.HasOtherVision, hasOtherVision ? 1 : 0);
		this.context.SetOptionSelection(manager.Loader, Buddy.BuddyOption.AwakeTaskGage, awakePercentSelection / 10);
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
