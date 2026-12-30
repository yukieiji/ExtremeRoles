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

    private sealed class GhostAssignRole : SingleRoleBase, IRoleGhostRoleAssign
    {
        public bool IsAssignGhostRole { get; }

        public GhostAssignRole(bool isAssignGhostRole)
            : base(new RoleArgs(new RoleCore(ExtremeRoleId.Survivor, ExtremeRoleType.Crewmate, Color.white), RoleProp.None))
        {
            this.IsAssignGhostRole = isAssignGhostRole;
        }

        protected override void CreateSpecificOption(AutoParentSetOptionCategoryFactory factory)
        {
        }

        protected override void RoleSpecificInit()
        {
        }
    }

    private sealed class InfoBlockRole : SingleRoleBase, IRoleInfoBlock
    {
        private readonly bool blockMeeting;
        private readonly bool blockPlaying;

        public InfoBlockRole(bool blockMeeting, bool blockPlaying)
            : base(new RoleArgs(new RoleCore(ExtremeRoleId.CEO, ExtremeRoleType.Crewmate, Color.white), RoleProp.None))
        {
            this.blockMeeting = blockMeeting;
            this.blockPlaying = blockPlaying;
        }

        public bool IsBlockShowMeetingRoleInfo()
        {
            return this.blockMeeting;
        }

        public bool IsBlockShowPlayingRoleInfo()
        {
            return this.blockPlaying;
        }

        protected override void CreateSpecificOption(AutoParentSetOptionCategoryFactory factory)
        {
        }

        protected override void RoleSpecificInit()
        {
        }
    }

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

    private sealed class GhostAssignMultiRole : MultiAssignRoleBase, IRoleGhostRoleAssign
    {
        public bool IsAssignGhostRole { get; }

        public GhostAssignMultiRole(bool isAssignGhostRole)
            : base(new RoleArgs(new RoleCore(ExtremeRoleId.Delinquent, ExtremeRoleType.Neutral, Color.white), RoleProp.None))
        {
            this.CanHasAnotherRole = true;
            this.IsAssignGhostRole = isAssignGhostRole;
        }

        protected override void CreateSpecificOption(AutoParentSetOptionCategoryFactory factory)
        {
        }

        protected override void RoleSpecificInit()
        {
        }
    }

    private sealed class InfoBlockMultiRole : MultiAssignRoleBase, IRoleInfoBlock
    {
        private readonly bool blockMeeting;
        private readonly bool blockPlaying;

        public InfoBlockMultiRole(bool blockMeeting, bool blockPlaying)
            : base(new RoleArgs(new RoleCore(ExtremeRoleId.Assassin, ExtremeRoleType.Impostor, Color.red), RoleProp.None))
        {
            this.CanHasAnotherRole = true;
            this.blockMeeting = blockMeeting;
            this.blockPlaying = blockPlaying;
        }

        public bool IsBlockShowMeetingRoleInfo()
        {
            return this.blockMeeting;
        }

        public bool IsBlockShowPlayingRoleInfo()
        {
            return this.blockPlaying;
        }

        protected override void CreateSpecificOption(AutoParentSetOptionCategoryFactory factory)
        {
        }

        protected override void RoleSpecificInit()
        {
        }
    }

    [Fact]
    public void IsAssignGhostRole_SingleRoleWithoutInterface_ReturnsTrue()
    {
        // Arrange
        SingleRoleBase role = new PlainSingleRole();

        // Act
        bool result = role.IsAssignGhostRole();

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void IsAssignGhostRole_SingleRoleWithInterface_ReturnsExpected(bool value, bool expected)
    {
        // Arrange
        SingleRoleBase role = new GhostAssignRole(value);

        // Act
        bool result = role.IsAssignGhostRole();

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void IsAssignGhostRole_MultiRoleWithoutAnotherRole_ReturnsOwnValue()
    {
        // Arrange
        MultiAssignRoleBase role = new GhostAssignMultiRole(false);

        // Act
        bool result = role.IsAssignGhostRole();

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    public void IsAssignGhostRole_MultiRoleWithAnotherRole_ReturnsLogicalAnd(bool main, bool another, bool expected)
    {
        // Arrange
        MultiAssignRoleBase role = new GhostAssignMultiRole(main);
        role.SetAnotherRole(new GhostAssignRole(another));

        // Act
        bool result = role.IsAssignGhostRole();

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void IsAssignGhostRole_MultiRoleWithoutInterfaceWithBlockedAnotherRole_ReturnsFalse()
    {
        // Arrange
        MultiAssignRoleBase role = new DummyMultiRole();
        role.SetAnotherRole(new GhostAssignRole(false));

        // Act
        bool result = role.IsAssignGhostRole();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void IsBlockShowMeetingRoleInfo_SingleRoleWithoutInterface_ReturnsFalse()
    {
        // Arrange
        SingleRoleBase role = new PlainSingleRole();

        // Act
        bool result = role.IsBlockShowMeetingRoleInfo();

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void IsBlockShowMeetingRoleInfo_SingleRoleWithInterface_ReturnsExpected(bool value, bool expected)
    {
        // Arrange
        SingleRoleBase role = new InfoBlockRole(value, false);

        // Act
        bool result = role.IsBlockShowMeetingRoleInfo();

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void IsBlockShowMeetingRoleInfo_MultiRoleWithoutAnotherRole_ReturnsOwnValue()
    {
        // Arrange
        MultiAssignRoleBase role = new InfoBlockMultiRole(true, false);

        // Act
        bool result = role.IsBlockShowMeetingRoleInfo();

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, true)]
    public void IsBlockShowMeetingRoleInfo_MultiRoleWithAnotherRole_ReturnsLogicalOr(bool main, bool another, bool expected)
    {
        // Arrange
        MultiAssignRoleBase role = new InfoBlockMultiRole(main, false);
        role.SetAnotherRole(new InfoBlockRole(another, false));

        // Act
        bool result = role.IsBlockShowMeetingRoleInfo();

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void IsBlockShowPlayingRoleInfo_SingleRoleWithoutInterface_ReturnsFalse()
    {
        // Arrange
        SingleRoleBase role = new PlainSingleRole();

        // Act
        bool result = role.IsBlockShowPlayingRoleInfo();

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void IsBlockShowPlayingRoleInfo_SingleRoleWithInterface_ReturnsExpected(bool value, bool expected)
    {
        // Arrange
        SingleRoleBase role = new InfoBlockRole(false, value);

        // Act
        bool result = role.IsBlockShowPlayingRoleInfo();

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void IsBlockShowPlayingRoleInfo_MultiRoleWithoutAnotherRole_ReturnsOwnValue()
    {
        // Arrange
        MultiAssignRoleBase role = new InfoBlockMultiRole(false, true);

        // Act
        bool result = role.IsBlockShowPlayingRoleInfo();

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, true)]
    public void IsBlockShowPlayingRoleInfo_MultiRoleWithAnotherRole_ReturnsLogicalOr(bool main, bool another, bool expected)
    {
        // Arrange
        MultiAssignRoleBase role = new InfoBlockMultiRole(false, main);
        role.SetAnotherRole(new InfoBlockRole(false, another));

        // Act
        bool result = role.IsBlockShowPlayingRoleInfo();

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void IsBlockShowMeetingRoleInfo_MultiRoleWithoutInterfaceWithBlockedAnotherRole_ReturnsTrue()
    {
        // Arrange
        MultiAssignRoleBase role = new DummyMultiRole();
        role.SetAnotherRole(new InfoBlockRole(true, false));

        // Act
        bool result = role.IsBlockShowMeetingRoleInfo();

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void IsBlockShowPlayingRoleInfo_MultiRoleWithoutInterfaceWithBlockedAnotherRole_ReturnsTrue()
    {
        // Arrange
        MultiAssignRoleBase role = new DummyMultiRole();
        role.SetAnotherRole(new InfoBlockRole(false, true));

        // Act
        bool result = role.IsBlockShowPlayingRoleInfo();

        // Assert
        Assert.True(result);
    }
}
