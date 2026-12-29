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

	private static FemmeFataleRole createInitializedFemme(byte femmePlayerId)
	{
		FemmeFataleRole femme = new();
		femme.CreateRoleAllOption();
		femme.Initialize();
		ExtremeRoleManager.GameRole[femmePlayerId] = femme;
		return femme;
	}

	private void setupTargetPlayer(byte playerId, RoleTypes vanillaRoleType)
	{
		var (mockControl, mockInfo) = RoleTestContext.CreatePlayerMock(
			playerId, $"P{playerId}", Vector3.zero, false, false);

		Mock<RoleBehaviour> mockRoleBehaviour = new(IntPtr.Zero);
		mockRoleBehaviour.SetupGet(r => r.Role).Returns(vanillaRoleType);
		mockInfo.SetupGet(p => p.Role).Returns(mockRoleBehaviour.Object);

		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, mockInfo.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, mockControl.Object);
		PlayerCache.AddPlayerControl(mockControl.Object);
	}
}
