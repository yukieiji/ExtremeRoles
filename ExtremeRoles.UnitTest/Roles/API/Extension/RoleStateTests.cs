using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption.Factory;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Extension.State;
using ExtremeRoles.Roles.API.Interface;

namespace ExtremeRoles.UnitTest.Roles.API.Extension;

#nullable enable

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class RoleStateTests
{
    public RoleStateTests()
    {
        MockSetupHelper.SetupUnityCommonMocks();
    }

    private sealed class PlainSingleRole : SingleRoleBase
    {
        public PlainSingleRole()
            : base(new RoleArgs(new RoleCore(ExtremeRoleId.SpecialCrew, ExtremeRoleType.Crewmate, Color.white), RoleProp.None))
        {
        }

        protected override void CreateSpecificOption(AutoParentSetOptionCategoryFactory factory)
        {
        }

        protected override void RoleSpecificInit()
        {
        }
    }

    private sealed class NamedSingleRole : SingleRoleBase, IRoleName
    {
        public string RoleName { get; }

        public NamedSingleRole(string roleName)
            : base(new RoleArgs(new RoleCore(ExtremeRoleId.SpecialCrew, ExtremeRoleType.Crewmate, Color.white), RoleProp.None))
        {
            this.RoleName = roleName;
        }

        protected override void CreateSpecificOption(AutoParentSetOptionCategoryFactory factory)
        {
        }

        protected override void RoleSpecificInit()
        {
        }
    }

    private sealed class NamedMultiRole : MultiAssignRoleBase, IRoleName
    {
        public string RoleName { get; }

        public NamedMultiRole(string roleName)
            : base(new RoleArgs(new RoleCore(ExtremeRoleId.Guesser, ExtremeRoleType.Impostor, Color.red), RoleProp.None))
        {
            this.CanHasAnotherRole = true;
            this.RoleName = roleName;
        }

        protected override void CreateSpecificOption(AutoParentSetOptionCategoryFactory factory)
        {
        }

        protected override void RoleSpecificInit()
        {
        }
    }

    [Fact]
    public void GetRoleName_SingleRoleWithoutInterface_ReturnsCoreName()
    {
        // Arrange
        SingleRoleBase role = new PlainSingleRole();

        // Act
        string result = role.GetRoleName();

        // Assert
        Assert.Equal(nameof(ExtremeRoleId.SpecialCrew), result);
    }

    [Fact]
    public void GetRoleName_SingleRoleWithInterface_ReturnsOverriddenRoleName()
    {
        // Arrange
        SingleRoleBase role = new NamedSingleRole("CustomRoleName");

        // Act
        string result = role.GetRoleName();

        // Assert
        Assert.Equal("CustomRoleName", result);
    }

    private sealed class PlainMultiRole : MultiAssignRoleBase
    {
        public PlainMultiRole()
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

    [Fact]
    public void GetRoleName_MultiRoleWithAnotherRole_ReturnsOwnRoleName()
    {
        // Arrange
        MultiAssignRoleBase role = new NamedMultiRole("EvilGuesser");
        role.SetAnotherRole(new NamedSingleRole("AnotherCustomName"));

        // Act
        string result = role.GetRoleName();

        // Assert
        Assert.Equal("EvilGuesser", result);
    }

    [Fact]
    public void GetRoleName_MultiRoleWithoutInterfaceWithNamedAnotherRole_ReturnsOwnCoreName()
    {
        // Arrange
        MultiAssignRoleBase role = new PlainMultiRole();
        role.SetAnotherRole(new NamedSingleRole("AnotherCustomName"));

        // Act
        string result = role.GetRoleName();

        // Assert
        Assert.Equal(nameof(ExtremeRoleId.Lover), result);
    }
}
