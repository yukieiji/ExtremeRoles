using System;

using AmongUs.GameOptions;
using Moq;
using UnityEngine;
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
		try
		{
			this.context.EnsureShipState();
			this.context.AddCachedSprite(ObjectPath.HatterTimeKill);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		}
		catch
		{
			this.context.Dispose();
			throw;
		}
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
		role.CreateRoleAllOption();

		// Act
		this.context.SetOptionSelection(role.Loader, Hatter.HatterOption.MeetingTimerDecreaseLower, 3);
		int lowerVal = role.Loader.GetValue<Hatter.HatterOption, int>(Hatter.HatterOption.MeetingTimerDecreaseLower);
		role.Loader.TryGet(Hatter.HatterOption.MeetingTimerDecreaseUpper, out var upperOpt);

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Hatter.HatterOption, bool>(Hatter.HatterOption.CanRepairSabotage));
		Assert.Equal(3, role.Loader.GetValue<Hatter.HatterOption, int>(Hatter.HatterOption.WinCount));
		Assert.True(role.Loader.GetValue<Hatter.HatterOption, bool>(Hatter.HatterOption.HideMeetingTimer));
		Assert.Equal(3, lowerVal);
		Assert.NotNull(upperOpt);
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
	public void UseAbility_WhenModdedMeetingTimeSystemMissing_ReturnsFalse()
	{
		// Arrange
		Hatter role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeSystemTypeManager.Instance.RemoveSystem();
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.False(used);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void UseAbility_WhenHideMeetingTimerEnabled_SendsHideTimerSystemRpc()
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
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal((byte)ExtremeSystemType.ModdedMeetingTimeSystem, this.context.LastSentSystemBytes[0]);
		Assert.Equal((byte)ModdedMeetingTimeSystem.Ops.ChangeMeetingTimerShower, this.context.LastSentSystemBytes[1]);
		Assert.Contains(false, this.context.WrittenBools);
	}

	[Fact]
	public void UseAbility_WhenDecreaseNonZero_SendsChangeMeetingHudTempOffsetRpc()
	{
		// Arrange
		Hatter role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Hatter.HatterOption.MeetingTimerDecreaseLower, 1);
		this.context.SetOptionSelection(role.Loader, Hatter.HatterOption.MeetingTimerDecreaseUpper, 4);
		this.context.SetOptionSelection(role.Loader, Hatter.HatterOption.HideMeetingTimer, 0);
		role.Initialize();
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(false);

		var prevGm = MockGameManagerget_InstanceHelper.Instance;
		var prevRandom = MockRandomget_valueHelper.Instance;
		Mock<LogicOptionsNormal> logicOpts = new(IntPtr.Zero);
		logicOpts.Setup(l => l.GetDiscussionTime()).Returns(30);
		logicOpts.Setup(l => l.GetVotingTime()).Returns(70);
		Mock<GameManager> gm = new(IntPtr.Zero);
		gm.SetupGet(g => g.LogicOptions).Returns(logicOpts.Object);
		Mock<MockGameManagerget_InstanceHelper> gmHelper = new();
		gmHelper.Setup(h => h.Invoke()).Returns(gm.Object);
		MockGameManagerget_InstanceHelper.Instance = gmHelper.Object;

		this.context.ResetRpcBuffers();
		try
		{
			// Act
			bool used = role.UseAbility();

			// Assert
			Assert.True(used);
			Assert.Equal(1, this.context.StartRpcCallCount);
			Assert.NotEmpty(this.context.LastSentSystemBytes);
			Assert.Equal((byte)ExtremeSystemType.ModdedMeetingTimeSystem, this.context.LastSentSystemBytes[0]);
			Assert.Equal((byte)ModdedMeetingTimeSystem.Ops.ChangeMeetingHudTempOffset, this.context.LastSentSystemBytes[1]);
			Assert.Single(this.context.LastSentSystemPackedInts);
			Assert.True(this.context.LastSentSystemPackedInts[0] < 0);
		}
		finally
		{
			MockGameManagerget_InstanceHelper.Instance = prevGm!;
			MockRandomget_valueHelper.Instance = prevRandom!;
		}
	}

	[Fact]
	public void IsAbilityUse_WhenCanMove_ReturnsTrue()
	{
		// Arrange
		Hatter role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(true);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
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
	public void IsSameTeam_WhenSameControlId_ReturnsTrue()
	{
		// Arrange
		Hatter self = new();
		self.CreateRoleAllOption();
		self.Initialize();
		self.SetControlId(1);

		// Act
		bool same = self.IsSameTeam(self);

		// Assert
		Assert.True(same);
	}

	[Fact]
	public void IsSameTeam_WhenDifferentControlId_ReturnsFalse()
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

		// Act
		bool diff = self.IsSameTeam(other);

		// Assert
		Assert.False(diff);
	}
}
