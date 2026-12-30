using System;

using AmongUs.GameOptions;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Extension.State;
using ExtremeRoles.Roles.Combination.Avalon;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Neutral.FemmeFatale;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral.FemmeFatale;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class JoseRoleTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockDestroyableSingletonget_InstanceHelper<RoleManager>? previousRoleManagerHelper;
	private readonly MockDestroyableSingletonget_InstanceExistsHelper<RoleManager>? previousRoleManagerExistsHelper;

	public JoseRoleTests()
	{
		this.previousRoleManagerHelper = MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance;
		this.previousRoleManagerExistsHelper = MockDestroyableSingletonget_InstanceExistsHelper<RoleManager>.Instance;
		this.context = new RoleTestContext();
		try
		{
			RoleState.Reset();
			this.context.EnsureShipState();
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
			MockSetupHelper.SetupDestroyableSingletonMock<RoleManager>();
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
			RoleState.Reset();
			MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = this.previousRoleManagerHelper!;
			MockDestroyableSingletonget_InstanceExistsHelper<RoleManager>.Instance = this.previousRoleManagerExistsHelper!;
		}
		finally
		{
			this.context.Dispose();
		}
	}

	[Fact]
	public void TryGetKillCool_MultiAssignImpostorPromotedToJose_PreservesBaseKillCool()
	{
		// Arrange
		createInitializedFemme(1);
		Assassin assassin = new();
		assassin.HasOtherKillCool = true;
		assassin.KillCoolTime = 30.0f;
		assassin.CanHasAnotherRole = true;
		assassin.SetAnotherRole(new SpecialImpostor());
		ExtremeRoleManager.GameRole[2] = assassin;
		setupTargetPlayer(2, RoleTypes.Impostor);
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);

		// Act
		bool hasOtherKillCool = assassin.TryGetKillCool(out float killCool);

		// Assert
		Assert.True(hasOtherKillCool);
		Assert.Equal(30.0f, killCool);
	}

	[Fact]
	public void TryGetKillCool_SingleImpostorPromotedToJose_PreservesBaseKillCool()
	{
		// Arrange
		createInitializedFemme(1);
		SpecialImpostor impRole = new();
		impRole.HasOtherKillCool = true;
		impRole.KillCoolTime = 22.5f;
		ExtremeRoleManager.GameRole[2] = impRole;
		setupTargetPlayer(2, RoleTypes.Impostor);
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);
		SingleRoleBase promotedRole = ExtremeRoleManager.GameRole[2];

		// Act
		bool hasOtherKillCool = promotedRole.TryGetKillCool(out float killCool);

		// Assert
		Assert.IsType<JoseRole>(promotedRole);
		Assert.True(hasOtherKillCool);
		Assert.Equal(22.5f, killCool);
	}

	[Fact]
	public void TryGetKillRange_MultiAssignImpostorWithShortRange_PreservesBaseKillRange()
	{
		// Arrange
		createInitializedFemme(1);
		Assassin assassin = new();
		assassin.HasOtherKillRange = true;
		assassin.KillRange = 0;
		assassin.CanHasAnotherRole = true;
		assassin.SetAnotherRole(new SpecialImpostor());
		ExtremeRoleManager.GameRole[2] = assassin;
		setupTargetPlayer(2, RoleTypes.Impostor);
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);

		// Act
		bool hasOtherKillRange = assassin.TryGetKillRange(out int killRange);

		// Assert
		Assert.True(hasOtherKillRange);
		Assert.Equal(0, killRange);
	}

	[Fact]
	public void TryGetVisionMod_ImpostorPromotedToJose_PreservesEnvironmentVisionSetting()
	{
		// Arrange
		createInitializedFemme(1);
		Assassin assassin = new();
		assassin.HasOtherVision = true;
		assassin.Vision = 2.0f;
		assassin.IsApplyEnvironmentVision = false;
		assassin.CanHasAnotherRole = true;
		assassin.SetAnotherRole(new SpecialImpostor());
		ExtremeRoleManager.GameRole[2] = assassin;
		setupTargetPlayer(2, RoleTypes.Impostor);
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);

		// Act
		bool hasOtherVision = assassin.TryGetVisionMod(out float vision, out bool isApplyEnv);

		// Assert
		Assert.True(hasOtherVision);
		Assert.Equal(2.0f, vision);
		Assert.False(isApplyEnv);
	}

	[Fact]
	public void RemoveJose_MultiAssignImpostor_ClearsJoseAndRestoresAnotherRoleSlot()
	{
		// Arrange
		createInitializedFemme(1);
		Assassin assassin = new();
		assassin.CanHasAnotherRole = true;
		assassin.SetAnotherRole(new SpecialImpostor());
		ExtremeRoleManager.GameRole[2] = assassin;
		setupTargetPlayer(2, RoleTypes.Impostor);
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);

		// Act
		JoseRole.RemoveJose(2);

		// Assert
		Assert.Same(assassin, ExtremeRoleManager.GameRole[2]);
		Assert.Null(assassin.AnotherRole);
		Assert.True(assassin.CanHasAnotherRole);
	}

	[Fact]
	public void TryGetSettings_AwakenedShooterPromotedToJoseAndShoots_ClearsFlagsAndPreservesKillCoolOffset()
	{
		// Arrange
		createInitializedFemme(1);
		Shooter shooter = new();
		shooter.CreateRoleAllOption();
		this.context.SetOptionSelection(shooter.Loader, Shooter.ShooterOption.IsInitAwake, 1);
		this.context.SetOptionSelection(shooter.Loader, Shooter.ShooterOption.NoneAwakeWhenShoot, 1);
		shooter.Initialize();
		shooter.HasOtherVision = true;
		shooter.Vision = 2.5f;
		shooter.HasOtherKillCool = true;
		shooter.KillCoolTime = 20.0f;
		shooter.HasOtherKillRange = true;
		shooter.KillRange = 2;
		ExtremeRoleManager.GameRole[2] = shooter;
		setupTargetPlayer(2, RoleTypes.Impostor);
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);
		SingleRoleBase promotedRole = ExtremeRoleManager.GameRole[2];

		// Act
		shooter.Shoot();
		bool hasOtherVision = promotedRole.TryGetVisionMod(out _, out _);
		bool hasOtherKillCool = promotedRole.TryGetKillCool(out float effectiveKillCool);
		bool hasOtherKillRange = promotedRole.TryGetKillRange(out _);

		// Assert
		Assert.IsType<JoseRole>(promotedRole);
		Assert.False(hasOtherVision);
		Assert.False(hasOtherKillCool);
		Assert.False(hasOtherKillRange);
		Assert.Equal(25.0f, effectiveKillCool, 2);
	}

	[Fact]
	public void TryGetKillCool_BountyHunterPromotedToJoseAndKillsNonTarget_ReflectsUpdatedKillCoolAndOffset()
	{
		// Arrange
		createInitializedFemme(1);
		BountyHunter bountyHunter = new();
		bountyHunter.CreateRoleAllOption();
		bountyHunter.Initialize();
		bountyHunter.HasOtherKillCool = true;
		bountyHunter.KillCoolTime = 20.0f;
		ExtremeRoleManager.GameRole[2] = bountyHunter;
		PlayerControl rolePlayer = setupTargetPlayer(2, RoleTypes.Impostor);
		var (nonTargetMock, _) = RoleTestContext.CreatePlayerMock(3, "P3", Vector3.zero, false, false);
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);
		SingleRoleBase promotedRole = ExtremeRoleManager.GameRole[2];

		// Act
		bountyHunter.TryRolePlayerKillTo(rolePlayer, nonTargetMock.Object);
		RoleState.AddKillCoolOffset(3.0f);
		bool hasOtherKillCool = promotedRole.TryGetKillCool(out float effectiveKillCool);

		// Assert
		Assert.IsType<JoseRole>(promotedRole);
		Assert.True(hasOtherKillCool);
		Assert.Equal(48.0f, effectiveKillCool, 2);
	}

	[Fact]
	public void TryGetSettings_MultiAssignImpostorModifiedAfterJosePromotion_ReflectsUpdatedSettings()
	{
		// Arrange
		createInitializedFemme(1);
		Assassin assassin = new();
		assassin.HasOtherVision = true;
		assassin.Vision = 2.0f;
		assassin.IsApplyEnvironmentVision = false;
		assassin.HasOtherKillCool = true;
		assassin.KillCoolTime = 20.0f;
		assassin.HasOtherKillRange = true;
		assassin.KillRange = 0;
		assassin.CanHasAnotherRole = true;
		assassin.SetAnotherRole(new SpecialImpostor());
		ExtremeRoleManager.GameRole[2] = assassin;
		setupTargetPlayer(2, RoleTypes.Impostor);
		FemmeFataleJosePromotionHandler.TargetToJose(1, 2);

		// Act
		assassin.KillCoolTime = 40.0f;
		assassin.HasOtherVision = false;
		assassin.HasOtherKillRange = false;
		RoleState.AddKillCoolOffset(2.5f);
		bool hasOtherKillCool = assassin.TryGetKillCool(out float effectiveKillCool);
		bool hasOtherVision = assassin.TryGetVisionMod(out _, out _);
		bool hasOtherKillRange = assassin.TryGetKillRange(out _);

		// Assert
		Assert.True(hasOtherKillCool);
		Assert.Equal(42.5f, effectiveKillCool, 2);
		Assert.False(hasOtherVision);
		Assert.False(hasOtherKillRange);
	}

	private static FemmeFataleRole createInitializedFemme(byte femmePlayerId)
	{
		FemmeFataleRole femme = new();
		femme.CreateRoleAllOption();
		femme.Initialize();
		ExtremeRoleManager.GameRole[femmePlayerId] = femme;
		return femme;
	}

	private PlayerControl setupTargetPlayer(byte playerId, RoleTypes vanillaRoleType)
	{
		var (mockControl, mockInfo) = RoleTestContext.CreatePlayerMock(
			playerId, $"P{playerId}", Vector3.zero, false, false);

		Mock<RoleBehaviour> mockRoleBehaviour = new(IntPtr.Zero);
		mockRoleBehaviour.SetupGet(r => r.Role).Returns(vanillaRoleType);
		mockInfo.SetupGet(p => p.Role).Returns(mockRoleBehaviour.Object);

		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, mockInfo.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, mockControl.Object);
		PlayerCache.AddPlayerControl(mockControl.Object);
		return mockControl.Object;
	}
}
