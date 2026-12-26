using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MayorTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockObjectDestroyHelper2? prevDestroyHelper;
	private readonly Mock<MockObjectDestroyHelper2> destroyHelperMock;

	public MayorTests()
	{
		this.prevDestroyHelper = MockObjectDestroyHelper2.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Mayor);
			this.destroyHelperMock = new Mock<MockObjectDestroyHelper2>();
			this.destroyHelperMock.Setup(d => d.Invoke(It.IsAny<UnityEngine.Object>()));
			MockObjectDestroyHelper2.Instance = this.destroyHelperMock.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockObjectDestroyHelper2.Instance = this.prevDestroyHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_RegistersCategoryInCrewmateTab()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Mayor);
		Mayor mayor = new();

		// Act
		mayor.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(ExtremeRoleId.Mayor, mayor.Core.Id);
	}

	[Fact]
	public void CreateAbility_CreatesButton()
	{
		// Arrange
		Mayor mayor = createInitializedMayor();

		// Act
		mayor.CreateAbility();

		// Assert
		Assert.NotNull(mayor.Button);
	}

	[Fact]
	public void UseAbility_WhenNoTargetSet_ReturnsFalse()
	{
		// Arrange
		Mayor mayor = createInitializedMayor();

		// Act
		bool result = mayor.UseAbility();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsAbilityUse_WhenTargetInRange_ReturnsTrue()
	{
		// Arrange
		Mayor mayor = setupMayorWithTarget();

		// Act
		bool canUse = mayor.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void CheckAbility_WhenCommonUse_ReturnsTrue()
	{
		// Arrange
		Mayor mayor = createInitializedMayor();

		// Act
		bool checkOk = mayor.CheckAbility();

		// Assert
		Assert.True(checkOk);
	}

	[Fact]
	public void UseAbility_WhenTargetSet_SendsRevealRpcWithMayorAndTargetIds()
	{
		// Arrange
		Mayor mayor = setupMayorWithTarget();
		if (!mayor.IsAbilityUse())
		{
			throw new InvalidOperationException("Expected target player in range.");
		}
		this.context.ResetRpcBuffers();

		// Act
		bool used = mayor.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal([(byte)1, (byte)2], this.context.WrittenBytes);
	}

	[Fact]
	public void Reveal_WhenLocalIsMayor_ShowsSelfRevealPopUp()
	{
		// Arrange
		setupMayorWithTarget();
		this.context.LocalPlayerMock.SetupGet(p => p.PlayerId).Returns((byte)1);
		this.context.PopUpBodyMock.Object.text = string.Empty;

		// Act
		Mayor.Reveal(1, 2);

		// Assert
		Assert.Equal("mayorRevealToSelf", this.context.PopUpBodyMock.Object.text);
	}

	[Fact]
	public void Reveal_WhenLocalIsTarget_ShowsTargetRevealPopUp()
	{
		// Arrange
		Mayor mayor = createInitializedMayor();
		var (mayorPlayer, mayorInfo) = RoleTestContext.CreatePlayerMock(1, "MayorPlayer", Vector3.zero, false, false);
		Mock<NetworkedPlayerInfo.PlayerOutfit> mayorOutfit = new(IntPtr.Zero);
		mayorOutfit.SetupGet(o => o.PlayerName).Returns("MayorPlayer");
		mayorInfo.SetupGet(d => d.DefaultOutfit).Returns(mayorOutfit.Object);
		var (targetPlayer, targetInfo) = RoleTestContext.CreatePlayerMock(2, "TargetPlayer", Vector3.zero, false, false);
		Mock<NetworkedPlayerInfo.PlayerOutfit> targetOutfit = new(IntPtr.Zero);
		targetOutfit.SetupGet(o => o.PlayerName).Returns("TargetPlayer");
		targetInfo.SetupGet(d => d.DefaultOutfit).Returns(targetOutfit.Object);
		ExtremeRoleManager.GameRole[1] = mayor;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.LocalPlayerMock.SetupGet(p => p.PlayerId).Returns((byte)2);
		this.context.SetupGameData(mayorInfo.Object, targetInfo.Object);
		this.context.SetAllPlayerControls(mayorPlayer.Object, targetPlayer.Object);
		PlayerCache.AddPlayerControl(mayorPlayer.Object);
		PlayerCache.AddPlayerControl(targetPlayer.Object);
		this.context.PopUpBodyMock.Object.text = string.Empty;

		// Act
		Mayor.Reveal(1, 2);

		// Assert
		Assert.Equal("mayorRevealToTarget", this.context.PopUpBodyMock.Object.text);
	}

	[Fact]
	public void Reveal_WhenRoleMissing_DoesNotUpdatePopUp()
	{
		// Arrange
		setupMayorWithTarget();
		this.context.PopUpBodyMock.Object.text = "unchanged";

		// Act
		Mayor.Reveal(99, 2);

		// Assert
		Assert.Equal("unchanged", this.context.PopUpBodyMock.Object.text);
	}

	[Fact]
	public void ShowPopUp_WhenPopUpperUninitialized_InitializesAndShowsMessage()
	{
		// Arrange
		Mayor mayor = new();
		this.context.PopUpBodyMock.Object.text = string.Empty;

		// Act
		mayor.ShowPopUp(new Mayor.TextKey(1, 2), "hello", 5.0f);

		// Assert
		Assert.Equal("hello", this.context.PopUpBodyMock.Object.text);
	}

	[Fact]
	public void ShowPopUp_WhenCalledAgainWithSameKey_ReplacesMessageAndDestroysPrevious()
	{
		// Arrange
		Mayor mayor = new();
		mayor.ShowPopUp(new Mayor.TextKey(1, 2), "first", 5.0f);
		this.destroyHelperMock.Invocations.Clear();

		// Act
		mayor.ShowPopUp(new Mayor.TextKey(1, 2), "second", 5.0f);

		// Assert
		Assert.Equal("second", this.context.PopUpBodyMock.Object.text);
		this.destroyHelperMock.Verify(d => d.Invoke(It.IsAny<UnityEngine.Object>()), Times.Once);
	}

	[Fact]
	public void ClearPopUp_WhenPopUpExists_DestroysPopUpObject()
	{
		// Arrange
		Mayor mayor = new();
		mayor.ShowPopUp(new Mayor.TextKey(1, 2), "hello", 5.0f);
		this.destroyHelperMock.Invocations.Clear();

		// Act
		mayor.ClearPopUp();

		// Assert
		this.destroyHelperMock.Verify(d => d.Invoke(It.IsAny<UnityEngine.Object>()), Times.Once);
	}

	private static Mayor createInitializedMayor()
	{
		Mayor mayor = new();
		mayor.CreateRoleAllOption();
		mayor.Initialize();
		return mayor;
	}

	private Mayor setupMayorWithTarget()
	{
		Mayor mayor = createInitializedMayor();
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
		PlayerCache.AddPlayerControl(p2.Object);
		return mayor;
	}
}
