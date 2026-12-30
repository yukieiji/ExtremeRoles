using System;

using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption.Factory;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Neutral;

namespace ExtremeRoles.UnitTest;

#nullable enable

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class RPCOperatorSetRoleWinTests : IDisposable
{
    private sealed class DummyMultiRole : MultiAssignRoleBase
    {
        public DummyMultiRole()
            : base(new RoleArgs(new RoleCore(ExtremeRoleId.Lover, ExtremeRoleType.Crewmate, Color.white), RoleProp.None))
        {
            this.CanHasAnotherRole = true;
        }

        protected override void CreateSpecificOption(AutoParentSetOptionCategoryFactory factory)
        {
        }

        protected override void RoleSpecificInit()
        {
        }
    }

    public RPCOperatorSetRoleWinTests()
    {
        MockSetupHelper.SetupUnityCommonMocks();
        ExtremeRoleManager.GameRole.Clear();
    }

    public void Dispose()
    {
        ExtremeRoleManager.GameRole.Clear();
    }

    [Fact]
    public void SetRoleWin_WhenRoleImplementsIRoleWinState_SetsIsWinTrue()
    {
        // Arrange
        Jester jester = new Jester();
        ExtremeRoleManager.GameRole[1] = jester;

        // Act
        RPCOperator.SetRoleWin(1);

        // Assert
        Assert.True(jester.IsWin);
    }

    [Fact]
    public void SetRoleWin_WhenMultiAssignAnotherRoleImplementsIRoleWinState_SetsAnotherRoleIsWinTrue()
    {
        // Arrange
        Jester jester = new Jester();
        DummyMultiRole multiRole = new DummyMultiRole();
        multiRole.SetAnotherRole(jester);
        ExtremeRoleManager.GameRole[2] = multiRole;

        // Act
        RPCOperator.SetRoleWin(2);

        // Assert
        Assert.True(jester.IsWin);
    }

    [Fact]
    public void SetRoleWin_WhenRoleDoesNotImplementIRoleWinState_LeavesOtherRolesUnchanged()
    {
        // Arrange
        Jester otherJester = new Jester();
        ExtremeRoleManager.GameRole[1] = new Heretic();
        ExtremeRoleManager.GameRole[2] = otherJester;

        // Act
        RPCOperator.SetRoleWin(1);

        // Assert
        Assert.False(otherJester.IsWin);
    }

    [Fact]
    public void SetRoleWin_WhenPlayerNotRegistered_DoesNotModifyExistingRoles()
    {
        // Arrange
        Jester jester = new Jester();
        ExtremeRoleManager.GameRole[1] = jester;

        // Act
        RPCOperator.SetRoleWin(99);

        // Assert
        Assert.False(jester.IsWin);
    }
}
