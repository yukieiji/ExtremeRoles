using System.Reflection;
using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Module.GameEnd;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Neutral;
using Moq;
using Xunit;

namespace ExtremeRoles.UnitTest.Module.GameEnd;


[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class NeutralSpecialWinCheckerTests
{
    public NeutralSpecialWinCheckerTests()
    {
        MockSetupHelper.SetupUnityCommonMocks();
        SetupAmongUsClientAndShipState();
    }

    private static void SetupAmongUsClientAndShipState()
    {
        MockSetupHelper.SetupMockExtremeRolePlugin();
        if (ExtremeRolesPlugin.ShipState == null)
        {
            var shipStateProp = typeof(ExtremeRolesPlugin).GetProperty(nameof(ExtremeRolesPlugin.ShipState), BindingFlags.Public | BindingFlags.Static);
            shipStateProp?.SetValue(null, new ExtremeShipStatus());
        }

        var mockClient = new Mock<AmongUsClient>();
        var mockHelper = new Mock<MockAmongUsClientget_InstanceHelper>();
        mockHelper.Setup(h => h.Invoke()).Returns(mockClient.Object);
        MockAmongUsClientget_InstanceHelper.Instance = mockHelper.Object;

        var mockWriter = new Mock<Hazel.MessageWriter>(System.IntPtr.Zero);
        mockClient.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<Hazel.SendOption>(), It.IsAny<int>())).Returns(mockWriter.Object);

        var mockLocalPlayer = new Mock<PlayerControl>();
        mockLocalPlayer.SetupGet(p => p.NetId).Returns(1u);
        var mockPlayerHelper = new Mock<MockPlayerControlget_LocalPlayerHelper>();
        MockPlayerControlget_LocalPlayerHelper.Instance = mockPlayerHelper.Object;
        mockPlayerHelper.Setup(x => x.Invoke()).Returns(mockLocalPlayer.Object);
    }

    [Fact]
    public void TryCheckGameEnd_NoNeutralWinRoles_ReturnsFalse()
    {
        ExtremeRoleManager.GameRole.Clear();
        NeutralSpecialWinChecker checker = new NeutralSpecialWinChecker();

        bool result = checker.TryCheckGameEnd(out GameOverReason reason);

        Assert.False(result);
    }

    [Fact]
    public void TryCheckGameEnd_NeutralRoleIsWin_ReturnsTrueWithRoleReason()
    {
        // Arrange
        ExtremeRoleManager.GameRole.Clear();
        Jester jester = new Jester();
        jester.SetWin();

        ExtremeRoleManager.GameRole[1] = jester;

        NeutralSpecialWinChecker checker = new NeutralSpecialWinChecker();

        // Act
        bool result = checker.TryCheckGameEnd(out GameOverReason reason);

        // Assert
        Assert.True(result);
        Assert.Equal((GameOverReason)RoleGameOverReason.JesterMeetingFavorite, reason);
    }

    [Fact]
    public void TryCheckGameEnd_NeutralRoleWinStateFalse_ReturnsFalse()
    {
        // Arrange
        ExtremeRoleManager.GameRole.Clear();
        Jester jester = new Jester();
        ExtremeRoleManager.GameRole[1] = jester;

        NeutralSpecialWinChecker checker = new NeutralSpecialWinChecker();

        // Act
        bool result = checker.TryCheckGameEnd(out GameOverReason reason);

        // Assert
        Assert.False(result);
        Assert.Equal((GameOverReason)RoleGameOverReason.UnKnown, reason);
    }

    [Fact]
    public void TryCheckGameEnd_NeutralRoleWithoutWinStateInterface_ReturnsFalse()
    {
        // Arrange
        ExtremeRoleManager.GameRole.Clear();
        ExtremeRoleManager.GameRole[1] = new Heretic();

        NeutralSpecialWinChecker checker = new NeutralSpecialWinChecker();

        // Act
        bool result = checker.TryCheckGameEnd(out GameOverReason reason);

        // Assert
        Assert.False(result);
        Assert.Equal((GameOverReason)RoleGameOverReason.UnKnown, reason);
    }

    private sealed class DummyMultiRole : ExtremeRoles.Roles.API.MultiAssignRoleBase
    {
        public DummyMultiRole()
            : base(new ExtremeRoles.Roles.API.RoleArgs(
                new ExtremeRoles.Roles.API.RoleCore(ExtremeRoleId.Lover, ExtremeRoles.Roles.API.ExtremeRoleType.Crewmate, UnityEngine.Color.white),
                ExtremeRoles.Roles.API.RoleProp.None))
        {
            this.CanHasAnotherRole = true;
        }

        protected override void CreateSpecificOption(ExtremeRoles.Module.CustomOption.Factory.AutoParentSetOptionCategoryFactory factory)
        {
        }

        protected override void RoleSpecificInit()
        {
        }
    }

    [Fact]
    public void TryCheckGameEnd_MultiAssignAnotherRoleIsWin_ReturnsTrueWithAnotherRoleReason()
    {
        // Arrange
        ExtremeRoleManager.GameRole.Clear();
        Jester jester = new Jester();
        jester.SetWin();
        DummyMultiRole multiRole = new DummyMultiRole();
        multiRole.SetAnotherRole(jester);
        ExtremeRoleManager.GameRole[1] = multiRole;

        NeutralSpecialWinChecker checker = new NeutralSpecialWinChecker();

        // Act
        bool result = checker.TryCheckGameEnd(out GameOverReason reason);

        // Assert
        Assert.True(result);
        Assert.Equal((GameOverReason)RoleGameOverReason.JesterMeetingFavorite, reason);
    }
}
