using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MayorTests : IDisposable
{
	private readonly RoleTestContext context;

	public MayorTests()
	{
		this.context = new RoleTestContext();
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Mayor);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndCreateAbility_ConfigureDefaultsAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Mayor);
		Mayor mayor = new();
		mayor.CreateRoleAllOption();

		// Act
		mayor.Initialize();
		mayor.CreateAbility();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(ExtremeRoleId.Mayor, mayor.Core.Id);
		Assert.NotNull(mayor.Button);
	}

	[Fact]
	public void IsAbilityUse_UseAbility_CheckAbility_AndReveal_CoverSelfAndTargetBranches()
	{
		// Arrange
		Mayor mayor = new();
		mayor.CreateRoleAllOption();
		mayor.Initialize();
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "TargetPlayer", Vector3.zero, false, false);
		Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
		outfit.SetupGet(o => o.PlayerName).Returns("TargetPlayer");
		p2Info.SetupGet(d => d.DefaultOutfit).Returns(outfit.Object);
		Mock<NetworkedPlayerInfo.PlayerOutfit> localOutfit = new(IntPtr.Zero);
		localOutfit.SetupGet(o => o.PlayerName).Returns("MayorPlayer");
		this.context.LocalPlayerInfoMock.SetupGet(d => d.DefaultOutfit).Returns(localOutfit.Object);
		ExtremeRoleManager.GameRole[1] = mayor;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);

		// Act - UseAbility before target returns false
		bool useWithoutTarget = mayor.UseAbility();

		// Act - IsAbilityUse finds target, UseAbility sends RPC & reveals to self
		bool canUse = mayor.IsAbilityUse();
		bool checkOk = mayor.CheckAbility();
		this.context.ResetRpcBuffers();
		bool used = mayor.UseAbility();

		// Act - Reveal to target (local player is target)
		this.context.LocalPlayerMock.SetupGet(p => p.PlayerId).Returns((byte)2);
		Mayor.Reveal(1, 2);
		this.context.LocalPlayerMock.SetupGet(p => p.PlayerId).Returns((byte)1);

		// Act - Reveal with missing role returns cleanly
		Mayor.Reveal(99, 2);
		mayor.ResetOnMeetingStart();
		mayor.ResetOnMeetingEnd(null);

		// Assert
		Assert.False(useWithoutTarget);
		Assert.True(canUse);
		Assert.True(checkOk);
		Assert.True(used);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void ShowPopUp_AndClearPopUp_WorkWhenPopUpperUninitialized()
	{
		// Arrange
		Mayor mayor = new();

		// Act
		mayor.ClearPopUp();
		mayor.ShowPopUp(new Mayor.TextKey(1, 2), "hello", 5.0f);
		mayor.ShowPopUp(new Mayor.TextKey(1, 2), "again", 5.0f);
		mayor.ResetOnMeetingStart();
		mayor.ResetOnMeetingEnd(null);

		// Assert
		Assert.NotEmpty(this.context.PopUpBodyMock.Object.text);
	}
}
