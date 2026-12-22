using ExtremeRoles.GhostRoles;
using ExtremeRoles.Module.RoleAssign.Model;
using ExtremeRoles.Roles;
using Xunit;

namespace ExtremeRoles.UnitTest.Module.RoleAssign.Model;

public sealed class RoleAssignFilterIdTests
{
    [Fact]
    public void Test_FromAndDecode_LiberalDefaultRoles_OrderedBeforeNormalRoles()
    {
        // Arrange
        var leader = ExtremeRoleId.Leader;
        var dove = ExtremeRoleId.Dove;
        var militant = ExtremeRoleId.Militant;
        var sheriff = ExtremeRoleId.Sheriff;

        // Act
        RoleAssignFilterId leaderId = leader;
        RoleAssignFilterId doveId = dove;
        RoleAssignFilterId militantId = militant;
        RoleAssignFilterId sheriffId = sheriff;

        bool decodedLeader = leaderId.TryDecodeNormal(out var actualLeader);
        bool decodedSheriff = sheriffId.TryDecodeNormal(out var actualSheriff);
        bool decodedAsComb = leaderId.TryDecodeCombination(out _);
        bool decodedAsGhost = sheriffId.TryDecodeGhost(out _);

        // Assert
        Assert.True(leaderId.Value < sheriffId.Value);
        Assert.True(doveId.Value < sheriffId.Value);
        Assert.True(militantId.Value < sheriffId.Value);
        Assert.True(decodedLeader);
        Assert.Equal(leader, actualLeader);
        Assert.True(decodedSheriff);
        Assert.Equal(sheriff, actualSheriff);
        Assert.False(decodedAsComb);
        Assert.False(decodedAsGhost);
    }

    [Fact]
    public void Test_FromAndDecode_CombinationAndGhostRoles_RoundTripWithoutCollision()
    {
        // Arrange
        var normal = ExtremeRoleId.SpecialImpostor;
        var comb = CombinationRoleType.Lover;
        var ghost = ExtremeGhostRoleId.Wisp;

        // Act
        RoleAssignFilterId normalId = normal;
        RoleAssignFilterId combId = comb;
        RoleAssignFilterId ghostId = ghost;

        bool decodedComb = combId.TryDecodeCombination(out var actualComb);
        bool decodedGhost = ghostId.TryDecodeGhost(out var actualGhost);
        bool combAsNormal = combId.TryDecodeNormal(out _);
        bool ghostAsComb = ghostId.TryDecodeCombination(out _);

        // Assert
        Assert.True(normalId.Value < combId.Value);
        Assert.True(combId.Value < ghostId.Value);
        Assert.True(decodedComb);
        Assert.Equal(comb, actualComb);
        Assert.True(decodedGhost);
        Assert.Equal(ghost, actualGhost);
        Assert.False(combAsNormal);
        Assert.False(ghostAsComb);
    }
}
