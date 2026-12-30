using System;

using AmongUs.GameOptions;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Combination.Avalon;
using ExtremeRoles.Roles.Solo;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Neutral.FemmeFatale;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral.FemmeFatale;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class FemmeFataleJosePromotionHandlerTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockDestroyableSingletonget_InstanceHelper<RoleManager>? previousRoleManagerHelper;
	private readonly MockDestroyableSingletonget_InstanceExistsHelper<RoleManager>? previousRoleManagerExistsHelper;
	private readonly Mock<RoleManager> roleManagerMock;

	public FemmeFataleJosePromotionHandlerTests()
	{
		this.previousRoleManagerHelper = MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance;
		this.previousRoleManagerExistsHelper = MockDestroyableSingletonget_InstanceExistsHelper<RoleManager>.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
			this.roleManagerMock = MockSetupHelper.SetupDestroyableSingletonMock<RoleManager>();
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		try
		{
			MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = this.previousRoleManagerHelper!;
			MockDestroyableSingletonget_InstanceExistsHelper<RoleManager>.Instance = this.previousRoleManagerExistsHelper!;
		}
		finally
		{
			this.context.Dispose();
		}
	}

	[Fact]
	public void TargetToJose_MultiAssignImpostorWithExrRole_DoesNotReplaceVanillaRole()
	{
		// Arrange
		createInitializedFemme(1);
		Assassin assassin = new();
		assassin.CanHasAnotherRole = true;
		assassin.SetAnotherRole(new SpecialImpostor());
		ExtremeRoleManager.GameRole[2] = assassin;
		setupTargetPlayer(2, RoleTypes.Impostor, false);

		// Act
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);

		// Assert
		this.roleManagerMock.Verify(
			r => r.SetRole(It.IsAny<PlayerControl>(), It.IsAny<RoleTypes>()),
			Times.Never);
		Assert.Same(assassin, ExtremeRoleManager.GameRole[2]);
		Assert.IsType<JoseRole>(assassin.AnotherRole);
		Assert.True(assassin.IsImpostor());
	}

	[Fact]
	public void TargetToJose_MultiAssignImpostorWithVanillaSpecialRole_ResetsVanillaRoleToImpostor()
	{
		// Arrange
		createInitializedFemme(1);
		Assassin assassin = new();
		assassin.CanHasAnotherRole = true;
		assassin.SetAnotherRole(new VanillaRoleWrapper(RoleTypes.Shapeshifter));
		ExtremeRoleManager.GameRole[2] = assassin;
		PlayerControl targetPlayer = setupTargetPlayer(2, RoleTypes.Shapeshifter, false);

		// Act
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);

		// Assert
		this.roleManagerMock.Verify(
			r => r.SetRole(targetPlayer, RoleTypes.Impostor),
			Times.Once);
		this.roleManagerMock.Verify(
			r => r.SetRole(It.IsAny<PlayerControl>(), RoleTypes.Crewmate),
			Times.Never);
		Assert.Same(assassin, ExtremeRoleManager.GameRole[2]);
		Assert.IsType<JoseRole>(assassin.AnotherRole);
	}

	[Fact]
	public void TargetToJose_MultiAssignImpostorWithVanillaImpostor_DoesNotCallSetRoleWhenAlreadyImpostor()
	{
		// Arrange
		createInitializedFemme(1);
		Assassin assassin = new();
		assassin.CanHasAnotherRole = true;
		assassin.SetAnotherRole(new VanillaRoleWrapper(RoleTypes.Impostor));
		ExtremeRoleManager.GameRole[2] = assassin;
		setupTargetPlayer(2, RoleTypes.Impostor, false);

		// Act
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);

		// Assert
		this.roleManagerMock.Verify(
			r => r.SetRole(It.IsAny<PlayerControl>(), It.IsAny<RoleTypes>()),
			Times.Never);
		Assert.Same(assassin, ExtremeRoleManager.GameRole[2]);
		Assert.IsType<JoseRole>(assassin.AnotherRole);
	}

	[Fact]
	public void TargetToJose_MultiAssignCrewmateWithVanillaSpecialRole_ResetsVanillaRoleToCrewmate()
	{
		// Arrange
		createInitializedFemme(1);
		Marlin marlin = new();
		marlin.CanHasAnotherRole = true;
		marlin.SetAnotherRole(new VanillaRoleWrapper(RoleTypes.Scientist));
		ExtremeRoleManager.GameRole[2] = marlin;
		PlayerControl targetPlayer = setupTargetPlayer(2, RoleTypes.Scientist, false);

		// Act
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);

		// Assert
		this.roleManagerMock.Verify(
			r => r.SetRole(targetPlayer, RoleTypes.Crewmate),
			Times.Once);
		Assert.Same(marlin, ExtremeRoleManager.GameRole[2]);
		Assert.IsType<JoseRole>(marlin.AnotherRole);
	}

	[Fact]
	public void TargetToJose_MultiAssignCrewmateWithVanillaCrewmate_DoesNotCallSetRoleWhenAlreadyCrewmate()
	{
		// Arrange
		createInitializedFemme(1);
		Marlin marlin = new();
		marlin.CanHasAnotherRole = true;
		marlin.SetAnotherRole(new VanillaRoleWrapper(RoleTypes.Crewmate));
		ExtremeRoleManager.GameRole[2] = marlin;
		setupTargetPlayer(2, RoleTypes.Crewmate, false);

		// Act
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);

		// Assert
		this.roleManagerMock.Verify(
			r => r.SetRole(It.IsAny<PlayerControl>(), It.IsAny<RoleTypes>()),
			Times.Never);
		Assert.Same(marlin, ExtremeRoleManager.GameRole[2]);
		Assert.IsType<JoseRole>(marlin.AnotherRole);
	}

	[Fact]
	public void TargetToJose_SingleImpostorRole_DoesNotReplaceVanillaRole()
	{
		// Arrange
		createInitializedFemme(1);
		SpecialImpostor impRole = new();
		ExtremeRoleManager.GameRole[2] = impRole;
		setupTargetPlayer(2, RoleTypes.Impostor, false);

		// Act
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);

		// Assert
		this.roleManagerMock.Verify(
			r => r.SetRole(It.IsAny<PlayerControl>(), It.IsAny<RoleTypes>()),
			Times.Never);
		JoseRole promoted = Assert.IsType<JoseRole>(ExtremeRoleManager.GameRole[2]);
		Assert.Same(impRole, promoted.AnotherRole);
		Assert.True(promoted.IsImpostor());
	}

	[Fact]
	public void TargetToJose_VanillaImpostorRole_DoesNotReplaceVanillaRole()
	{
		// Arrange
		createInitializedFemme(1);
		VanillaRoleWrapper vanillaImpostor = new(RoleTypes.Impostor);
		ExtremeRoleManager.GameRole[2] = vanillaImpostor;
		setupTargetPlayer(2, RoleTypes.Impostor, false);

		// Act
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);

		// Assert
		this.roleManagerMock.Verify(
			r => r.SetRole(It.IsAny<PlayerControl>(), It.IsAny<RoleTypes>()),
			Times.Never);
		JoseRole promoted = Assert.IsType<JoseRole>(ExtremeRoleManager.GameRole[2]);
		Assert.Same(vanillaImpostor, promoted.AnotherRole);
		Assert.True(promoted.IsImpostor());
	}

	[Fact]
	public void TargetToJose_MultiAssignWithVanillaRoleAndNullDataRole_DoesNotCallSetRole()
	{
		// Arrange
		createInitializedFemme(1);
		Assassin assassin = new();
		assassin.CanHasAnotherRole = true;
		assassin.SetAnotherRole(new VanillaRoleWrapper(RoleTypes.Shapeshifter));
		ExtremeRoleManager.GameRole[2] = assassin;
		setupTargetPlayer(2, null, false);

		// Act
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);

		// Assert
		this.roleManagerMock.Verify(
			r => r.SetRole(It.IsAny<PlayerControl>(), It.IsAny<RoleTypes>()),
			Times.Never);
		Assert.Same(assassin, ExtremeRoleManager.GameRole[2]);
		Assert.IsType<JoseRole>(assassin.AnotherRole);
	}

	[Fact]
	public void TargetToJose_DeadMultiAssignWithVanillaRole_DoesNotOverwriteGhostRole()
	{
		// Arrange
		createInitializedFemme(1);
		Assassin assassin = new();
		assassin.CanHasAnotherRole = true;
		assassin.SetAnotherRole(new VanillaRoleWrapper(RoleTypes.Shapeshifter));
		ExtremeRoleManager.GameRole[2] = assassin;
		setupTargetPlayer(2, RoleTypes.ImpostorGhost, true);

		// Act
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);

		// Assert
		this.roleManagerMock.Verify(
			r => r.SetRole(It.IsAny<PlayerControl>(), It.IsAny<RoleTypes>()),
			Times.Never);
		Assert.Same(assassin, ExtremeRoleManager.GameRole[2]);
		Assert.IsType<JoseRole>(assassin.AnotherRole);
	}

	[Fact]
	public void TargetToJose_MultiAssignWithVanillaRoleAndNullData_DoesNotCallSetRole()
	{
		// Arrange
		createInitializedFemme(1);
		Assassin assassin = new();
		assassin.CanHasAnotherRole = true;
		assassin.SetAnotherRole(new VanillaRoleWrapper(RoleTypes.Shapeshifter));
		ExtremeRoleManager.GameRole[2] = assassin;
		var (mockControl, _) = RoleTestContext.CreatePlayerMock(2, "P2", Vector3.zero, false, false);
		mockControl.SetupGet(p => p.Data).Returns((NetworkedPlayerInfo)null!);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, mockControl.Object);
		PlayerCache.AddPlayerControl(mockControl.Object);

		// Act
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);

		// Assert
		this.roleManagerMock.Verify(
			r => r.SetRole(It.IsAny<PlayerControl>(), It.IsAny<RoleTypes>()),
			Times.Never);
		Assert.Same(assassin, ExtremeRoleManager.GameRole[2]);
		Assert.IsType<JoseRole>(assassin.AnotherRole);
	}

	private static FemmeFataleRole createInitializedFemme(byte femmePlayerId)
	{
		FemmeFataleRole femme = new();
		femme.CreateRoleAllOption();
		femme.Initialize();
		ExtremeRoleManager.GameRole[femmePlayerId] = femme;
		return femme;
	}

	private PlayerControl setupTargetPlayer(byte playerId, RoleTypes? vanillaRoleType, bool isDead)
	{
		var (mockControl, mockInfo) = RoleTestContext.CreatePlayerMock(
			playerId, $"P{playerId}", Vector3.zero, isDead, false);

		if (vanillaRoleType.HasValue)
		{
			Mock<RoleBehaviour> mockRoleBehaviour = new(IntPtr.Zero);
			mockRoleBehaviour.SetupGet(r => r.Role).Returns(vanillaRoleType.Value);
			mockInfo.SetupGet(p => p.Role).Returns(mockRoleBehaviour.Object);
		}
		else
		{
			mockInfo.SetupGet(p => p.Role).Returns((RoleBehaviour)null!);
		}

		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, mockInfo.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, mockControl.Object);
		PlayerCache.AddPlayerControl(mockControl.Object);

		return mockControl.Object;
	}
}
