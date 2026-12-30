using System;

using Moq;
using Xunit;

using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Extension.State;
using ExtremeRoles.Roles.Combination.Avalon;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Neutral.FemmeFatale;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.API.Extension;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class RoleStateTests : IDisposable
{
	private readonly RoleTestContext context;

	public RoleStateTests()
	{
		this.context = new RoleTestContext();
		try
		{
			RoleState.Reset();
			this.context.EnsureShipState();
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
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
		}
		finally
		{
			this.context.Dispose();
		}
	}

	[Fact]
	public void TryGetKillCool_SingleRoleWithOffset_ReturnsKillCoolPlusOffset()
	{
		// Arrange
		SpecialImpostor role = new();
		role.HasOtherKillCool = true;
		role.KillCoolTime = 20.0f;
		RoleState.AddKillCoolOffset(4.5f);

		// Act
		bool hasOtherKillCool = role.TryGetKillCool(out float killCool);

		// Assert
		Assert.True(hasOtherKillCool);
		Assert.Equal(24.5f, killCool, 2);
	}

	[Fact]
	public void TryGetKillCool_StandardMultiAssignRoles_UsesMinimumKillCoolPlusOffset()
	{
		// Arrange
		Assassin assassin = new();
		assassin.HasOtherKillCool = true;
		assassin.KillCoolTime = 30.0f;
		assassin.CanHasAnotherRole = true;
		SpecialImpostor another = new();
		another.HasOtherKillCool = false;
		another.KillCoolTime = 15.0f;
		assassin.SetAnotherRole(another);
		RoleState.AddKillCoolOffset(2.0f);

		// Act
		bool hasOtherKillCool = assassin.TryGetKillCool(out float killCool);

		// Assert
		Assert.True(hasOtherKillCool);
		Assert.Equal(17.0f, killCool, 2);
	}

	[Fact]
	public void TryGetVisionMod_StandardMultiAssignRoles_CombinesMaxVisionAndOrFlags()
	{
		// Arrange
		Assassin assassin = new();
		assassin.HasOtherVision = true;
		assassin.Vision = 1.5f;
		assassin.IsApplyEnvironmentVision = false;
		assassin.CanHasAnotherRole = true;
		SpecialImpostor another = new();
		another.HasOtherVision = false;
		another.Vision = 2.5f;
		another.IsApplyEnvironmentVision = true;
		assassin.SetAnotherRole(another);

		// Act
		bool hasOtherVision = assassin.TryGetVisionMod(out float vision, out bool isApplyEnv);

		// Assert
		Assert.True(hasOtherVision);
		Assert.Equal(2.5f, vision, 2);
		Assert.True(isApplyEnv);
	}

	[Fact]
	public void TryGetKillRange_StandardMultiAssignRoles_UsesMaximumKillRange()
	{
		// Arrange
		Assassin assassin = new();
		assassin.HasOtherKillRange = true;
		assassin.KillRange = 0;
		assassin.CanHasAnotherRole = true;
		SpecialImpostor another = new();
		another.HasOtherKillRange = false;
		another.KillRange = 2;
		assassin.SetAnotherRole(another);

		// Act
		bool hasOtherKillRange = assassin.TryGetKillRange(out int killRange);

		// Assert
		Assert.True(hasOtherKillRange);
		Assert.Equal(2, killRange);
	}

	[Fact]
	public void TryGetSettings_WhenJoseWrapsBaseRole_DelegatesDirectlyToBaseRole()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		SpecialImpostor baseRole = new();
		baseRole.HasOtherVision = true;
		baseRole.Vision = 1.75f;
		baseRole.IsApplyEnvironmentVision = false;
		baseRole.HasOtherKillCool = true;
		baseRole.KillCoolTime = 35.0f;
		baseRole.HasOtherKillRange = true;
		baseRole.KillRange = 0;
		JoseRole jose = new(2, 1, femme, baseRole);
		jose.CanHasAnotherRole = true;
		jose.SetAnotherRole(baseRole);
		RoleState.AddKillCoolOffset(5.0f);

		// Act
		bool hasOtherVision = jose.TryGetVisionMod(out float vision, out bool isApplyEnv);
		bool hasOtherKillCool = jose.TryGetKillCool(out float killCool);
		bool hasOtherKillRange = jose.TryGetKillRange(out int killRange);

		// Assert
		Assert.True(hasOtherVision);
		Assert.Equal(1.75f, vision, 2);
		Assert.False(isApplyEnv);
		Assert.True(hasOtherKillCool);
		Assert.Equal(40.0f, killCool, 2);
		Assert.True(hasOtherKillRange);
		Assert.Equal(0, killRange);
	}

	[Fact]
	public void TryGetSettings_WhenMultiAssignHasJoseAsAnotherRole_DelegatesDirectlyToBaseRole()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		Assassin baseRole = new();
		baseRole.HasOtherVision = true;
		baseRole.Vision = 1.25f;
		baseRole.IsApplyEnvironmentVision = false;
		baseRole.HasOtherKillCool = true;
		baseRole.KillCoolTime = 28.0f;
		baseRole.HasOtherKillRange = true;
		baseRole.KillRange = 0;
		baseRole.CanHasAnotherRole = true;
		JoseRole jose = new(2, 1, femme, baseRole);
		baseRole.SetAnotherRole(jose);
		RoleState.AddKillCoolOffset(1.5f);

		// Act
		bool hasOtherVision = baseRole.TryGetVisionMod(out float vision, out bool isApplyEnv);
		bool hasOtherKillCool = baseRole.TryGetKillCool(out float killCool);
		bool hasOtherKillRange = baseRole.TryGetKillRange(out int killRange);

		// Assert
		Assert.True(hasOtherVision);
		Assert.Equal(1.25f, vision, 2);
		Assert.False(isApplyEnv);
		Assert.True(hasOtherKillCool);
		Assert.Equal(29.5f, killCool, 2);
		Assert.True(hasOtherKillRange);
		Assert.Equal(0, killRange);
	}

	private static FemmeFataleRole createInitializedFemme(byte femmePlayerId)
	{
		FemmeFataleRole femme = new();
		femme.CreateRoleAllOption();
		femme.Initialize();
		ExtremeRoleManager.GameRole[femmePlayerId] = femme;
		return femme;
	}
}
