using System;

using Moq;
using Xunit;

using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles.API.Extension.State;
using ExtremeRoles.Roles.Combination.Avalon;
using ExtremeRoles.Roles.Solo.Impostor;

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
	public void TryGetKillCool_BothHaveOtherKillCool_UsesMinimumPlusOffset()
	{
		// Arrange
		Assassin assassin = new();
		assassin.HasOtherKillCool = true;
		assassin.KillCoolTime = 30.0f;
		assassin.CanHasAnotherRole = true;
		SpecialImpostor another = new();
		another.HasOtherKillCool = true;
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
	public void TryGetKillCool_OnlyBaseHasOtherKillCool_IgnoresAnotherKillCool()
	{
		// Arrange
		Assassin assassin = new();
		assassin.HasOtherKillCool = true;
		assassin.KillCoolTime = 30.0f;
		assassin.CanHasAnotherRole = true;
		SpecialImpostor another = new();
		another.HasOtherKillCool = false;
		another.KillCoolTime = 0.0f;
		assassin.SetAnotherRole(another);
		RoleState.AddKillCoolOffset(2.0f);

		// Act
		bool hasOtherKillCool = assassin.TryGetKillCool(out float killCool);

		// Assert
		Assert.True(hasOtherKillCool);
		Assert.Equal(32.0f, killCool, 2);
	}

	[Fact]
	public void TryGetKillCool_OnlyAnotherHasOtherKillCool_IgnoresBaseKillCool()
	{
		// Arrange
		Assassin assassin = new();
		assassin.HasOtherKillCool = false;
		assassin.KillCoolTime = 0.0f;
		assassin.CanHasAnotherRole = true;
		SpecialImpostor another = new();
		another.HasOtherKillCool = true;
		another.KillCoolTime = 45.0f;
		assassin.SetAnotherRole(another);
		RoleState.AddKillCoolOffset(3.0f);

		// Act
		bool hasOtherKillCool = assassin.TryGetKillCool(out float killCool);

		// Assert
		Assert.True(hasOtherKillCool);
		Assert.Equal(48.0f, killCool, 2);
	}

	[Fact]
	public void TryGetKillCool_NeitherHasOtherKillCool_ReturnsFalseWithOffset()
	{
		// Arrange
		Assassin assassin = new();
		assassin.HasOtherKillCool = false;
		assassin.KillCoolTime = 0.0f;
		assassin.CanHasAnotherRole = true;
		SpecialImpostor another = new();
		another.HasOtherKillCool = false;
		another.KillCoolTime = 20.0f;
		assassin.SetAnotherRole(another);
		RoleState.AddKillCoolOffset(5.0f);

		// Act
		bool hasOtherKillCool = assassin.TryGetKillCool(out float killCool);

		// Assert
		Assert.False(hasOtherKillCool);
		Assert.Equal(25.0f, killCool, 2);
	}

	[Fact]
	public void TryGetVisionMod_BothHaveOtherVision_UsesMaxVisionAndAndEnvironmentFlag()
	{
		// Arrange
		Assassin assassin = new();
		assassin.HasOtherVision = true;
		assassin.Vision = 1.5f;
		assassin.IsApplyEnvironmentVision = false;
		assassin.CanHasAnotherRole = true;
		SpecialImpostor another = new();
		another.HasOtherVision = true;
		another.Vision = 2.5f;
		another.IsApplyEnvironmentVision = true;
		assassin.SetAnotherRole(another);

		// Act
		bool hasOtherVision = assassin.TryGetVisionMod(out float vision, out bool isApplyEnv);

		// Assert
		Assert.True(hasOtherVision);
		Assert.Equal(2.5f, vision, 2);
		Assert.False(isApplyEnv);
	}

	[Fact]
	public void TryGetVisionMod_BothHaveOtherVisionAndApplyEnv_ReturnsTrueForApplyEnv()
	{
		// Arrange
		Assassin assassin = new();
		assassin.HasOtherVision = true;
		assassin.Vision = 2.0f;
		assassin.IsApplyEnvironmentVision = true;
		assassin.CanHasAnotherRole = true;
		SpecialImpostor another = new();
		another.HasOtherVision = true;
		another.Vision = 1.5f;
		another.IsApplyEnvironmentVision = true;
		assassin.SetAnotherRole(another);

		// Act
		bool hasOtherVision = assassin.TryGetVisionMod(out float vision, out bool isApplyEnv);

		// Assert
		Assert.True(hasOtherVision);
		Assert.Equal(2.0f, vision, 2);
		Assert.True(isApplyEnv);
	}

	[Fact]
	public void TryGetVisionMod_OnlyBaseHasOtherVision_IgnoresAnotherVision()
	{
		// Arrange
		Assassin assassin = new();
		assassin.HasOtherVision = true;
		assassin.Vision = 1.5f;
		assassin.IsApplyEnvironmentVision = false;
		assassin.CanHasAnotherRole = true;
		SpecialImpostor another = new();
		another.HasOtherVision = false;
		another.Vision = 3.0f;
		another.IsApplyEnvironmentVision = true;
		assassin.SetAnotherRole(another);

		// Act
		bool hasOtherVision = assassin.TryGetVisionMod(out float vision, out bool isApplyEnv);

		// Assert
		Assert.True(hasOtherVision);
		Assert.Equal(1.5f, vision, 2);
		Assert.False(isApplyEnv);
	}

	[Fact]
	public void TryGetVisionMod_OnlyAnotherHasOtherVision_IgnoresBaseVision()
	{
		// Arrange
		Assassin assassin = new();
		assassin.HasOtherVision = false;
		assassin.Vision = 3.0f;
		assassin.IsApplyEnvironmentVision = true;
		assassin.CanHasAnotherRole = true;
		SpecialImpostor another = new();
		another.HasOtherVision = true;
		another.Vision = 1.75f;
		another.IsApplyEnvironmentVision = false;
		assassin.SetAnotherRole(another);

		// Act
		bool hasOtherVision = assassin.TryGetVisionMod(out float vision, out bool isApplyEnv);

		// Assert
		Assert.True(hasOtherVision);
		Assert.Equal(1.75f, vision, 2);
		Assert.False(isApplyEnv);
	}

	[Fact]
	public void TryGetVisionMod_NeitherHasOtherVision_ReturnsFalse()
	{
		// Arrange
		Assassin assassin = new();
		assassin.HasOtherVision = false;
		assassin.CanHasAnotherRole = true;
		SpecialImpostor another = new();
		another.HasOtherVision = false;
		assassin.SetAnotherRole(another);

		// Act
		bool hasOtherVision = assassin.TryGetVisionMod(out _, out _);

		// Assert
		Assert.False(hasOtherVision);
	}

	[Fact]
	public void TryGetKillRange_BothHaveOtherKillRange_UsesMaximum()
	{
		// Arrange
		Assassin assassin = new();
		assassin.HasOtherKillRange = true;
		assassin.KillRange = 0;
		assassin.CanHasAnotherRole = true;
		SpecialImpostor another = new();
		another.HasOtherKillRange = true;
		another.KillRange = 2;
		assassin.SetAnotherRole(another);

		// Act
		bool hasOtherKillRange = assassin.TryGetKillRange(out int killRange);

		// Assert
		Assert.True(hasOtherKillRange);
		Assert.Equal(2, killRange);
	}

	[Fact]
	public void TryGetKillRange_OnlyBaseHasOtherKillRange_IgnoresAnotherKillRange()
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
		Assert.Equal(0, killRange);
	}

	[Fact]
	public void TryGetKillRange_OnlyAnotherHasOtherKillRange_IgnoresBaseKillRange()
	{
		// Arrange
		Assassin assassin = new();
		assassin.HasOtherKillRange = false;
		assassin.KillRange = 2;
		assassin.CanHasAnotherRole = true;
		SpecialImpostor another = new();
		another.HasOtherKillRange = true;
		another.KillRange = 0;
		assassin.SetAnotherRole(another);

		// Act
		bool hasOtherKillRange = assassin.TryGetKillRange(out int killRange);

		// Assert
		Assert.True(hasOtherKillRange);
		Assert.Equal(0, killRange);
	}

	[Fact]
	public void TryGetKillRange_NeitherHasOtherKillRange_ReturnsFalse()
	{
		// Arrange
		Assassin assassin = new();
		assassin.HasOtherKillRange = false;
		assassin.CanHasAnotherRole = true;
		SpecialImpostor another = new();
		another.HasOtherKillRange = false;
		assassin.SetAnotherRole(another);

		// Act
		bool hasOtherKillRange = assassin.TryGetKillRange(out _);

		// Assert
		Assert.False(hasOtherKillRange);
	}
}
