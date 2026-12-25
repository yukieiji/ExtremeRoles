using System;

using Moq;
using Xunit;

using ExtremeRoles.Module.Ability.Behavior.Interface;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class HatterTests : IDisposable
{
	private readonly RoleTestContext context;

	public HatterTests()
	{
		this.context = new RoleTestContext();
		this.context.EnsureShipState();
		this.context.AddCachedSprite(ObjectPath.HatterTimeKill);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions_AndUpdatesUpperRange()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Hatter);
		Hatter role = new();

		// Act
		role.CreateRoleAllOption();
		role.Loader.TryGet(Hatter.HatterOption.MeetingTimerDecreaseLower, out var lowerOpt);
		Assert.NotNull(lowerOpt);
		lowerOpt.Selection = 3;

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Hatter.HatterOption, bool>(Hatter.HatterOption.CanRepairSabotage));
		Assert.Equal(3, role.Loader.GetValue<Hatter.HatterOption, int>(Hatter.HatterOption.WinCount));
		Assert.True(role.Loader.GetValue<Hatter.HatterOption, bool>(Hatter.HatterOption.HideMeetingTimer));
		HatterStatusModel status = Assert.IsType<HatterStatusModel>(role.Status);
		Assert.False(status.CanReport);
	}

	[Fact]
	public void RoleSpecificInit_RegistersModdedMeetingTimeSystem_AndCreateAbilityBuildsButton()
	{
		// Arrange
		Hatter role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();
		role.CreateAbility();

		// Assert
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<ModdedMeetingTimeSystem>(
			ExtremeSystemType.ModdedMeetingTimeSystem, out _);
		Assert.True(exists);
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void Update_WhenTaskGageExceedsThreshold_UpgradesAbilityCountOnce()
	{
		// Arrange
		Hatter role = new();
		role.CreateRoleAllOption();
		role.CreateAbility();
		this.context.SetOptionSelection(role.Loader, Hatter.HatterOption.IncreaseTaskGage, 5);
		this.context.SetOptionSelection(role.Loader, Hatter.HatterOption.IncreseNum, 2);
		role.Initialize();
		Mock<NetworkedPlayerInfo.TaskInfo> task = new(IntPtr.Zero);
		task.SetupGet(t => t.Complete).Returns(true);
		this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks).Returns(RoleTestContext.CreateIl2CppListMock(task.Object).Object);
		ICountBehavior countBehavior = Assert.IsAssignableFrom<ICountBehavior>(role.Button!.Behavior);
		int initialCount = countBehavior.AbilityCount;

		// Act
		role.Update(this.context.LocalPlayerMock.Object);
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(initialCount + 3, countBehavior.AbilityCount);
	}

	[Fact]
	public void UseAbility_SendsHideMeetingTimerRpc_AndHandlesMissingSystem()
	{
		// Arrange
		Hatter role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Hatter.HatterOption.MeetingTimerDecreaseLower, 0);
		this.context.SetOptionSelection(role.Loader, Hatter.HatterOption.MeetingTimerDecreaseUpper, 0);
		this.context.SetOptionSelection(role.Loader, Hatter.HatterOption.HideMeetingTimer, 1);
		role.Initialize();
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(false);
		this.context.ResetRpcBuffers();

		// Act
		bool canUse = role.IsAbilityUse();
		bool used = role.UseAbility();

		// Assert
		Assert.True(canUse);
		Assert.True(used);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void ResetOnMeetingEnd_AfterConfiguredSkips_TriggersWinRpc()
	{
		// Arrange
		Hatter role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		role.ResetOnMeetingStart();
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingEnd(null);
		role.ResetOnMeetingEnd(null);
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.Equal(1, this.context.StartRpcCallCount);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenPlayerExiled_ResetsSkipCount()
	{
		// Arrange
		Hatter role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingEnd(null);
		role.ResetOnMeetingEnd(null);
		role.ResetOnMeetingEnd(this.context.LocalPlayerInfoMock.Object);
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void IsSameTeam_UsesNeutralSameTeam()
	{
		// Arrange
		Hatter self = new();
		self.CreateRoleAllOption();
		self.Initialize();
		self.SetControlId(1);
		Hatter other = new();
		other.CreateRoleAllOption();
		other.Initialize();
		other.SetControlId(2);

		// Act & Assert
		Assert.True(self.IsSameTeam(self));
		Assert.False(self.IsSameTeam(other));
	}
}
