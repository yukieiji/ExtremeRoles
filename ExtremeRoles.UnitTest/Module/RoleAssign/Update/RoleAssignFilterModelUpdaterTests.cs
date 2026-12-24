using System;
using BepInEx.Configuration;
using ExtremeRoles;
using ExtremeRoles.GhostRoles;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.RoleAssign;
using ExtremeRoles.Module.RoleAssign.Model;
using ExtremeRoles.Module.RoleAssign.Update;
using ExtremeRoles.Roles;
using Xunit;

namespace ExtremeRoles.UnitTest.Module.RoleAssign.Update;


[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public class RoleAssignFilterModelUpdaterTests
{
    public RoleAssignFilterModelUpdaterTests()
    {
        MockSetupHelper.SetupUnityCommonMocks();
        MockSetupHelper.SetupAmongUsClientMock();
        MockSetupHelper.SetupLobbyMock();
        var plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
        MockSetupHelper.SetupMockConfig(plugin);
        MockSetupHelper.SetupLogger();
        MockSetupHelper.SetupDebugMode();

        MockSetupHelper.SetupOptionManager();
    }

    [Fact]
    public void Test_RoleAssignFilterModelUpdater_AddRoleData_And_FilterBlockingLogic()
    {
        string tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.IO.Path.GetRandomFileName());
        var config = new ConfigFile(tempPath, true);
        var entry = config.Bind("Test", "Filter", "");

        var model = RoleAssignFilter.Instance.Model;
        model.FilterSet.Clear();

        var filterGuid = Guid.NewGuid();
        RoleAssignFilterModelUpdater.AddFilter(model, filterGuid);
        Assert.True(model.FilterSet.ContainsKey(filterGuid));

        RoleAssignFilterId sheriffFilterId = ExtremeRoleId.Sheriff;
        RoleAssignFilterId loverFilterId = CombinationRoleType.Lover;
        RoleAssignFilterId wispFilterId = ExtremeGhostRoleId.Wisp;

        bool addedNormal = RoleAssignFilterModelUpdater.AddRoleData(model, filterGuid, sheriffFilterId);
        bool addedDuplicateNormal = RoleAssignFilterModelUpdater.AddRoleData(model, filterGuid, sheriffFilterId);
        bool addedComb = RoleAssignFilterModelUpdater.AddRoleData(model, filterGuid, loverFilterId);
        bool addedGhost = RoleAssignFilterModelUpdater.AddRoleData(model, filterGuid, wispFilterId);

        Assert.True(addedNormal);
        Assert.False(addedDuplicateNormal);
        Assert.True(addedComb);
        Assert.True(addedGhost);

        RoleAssignFilter.Instance.Initialize();

        // Before update: not blocked
        Assert.False(RoleAssignFilter.Instance.IsBlock((int)ExtremeRoleId.Sheriff));
        Assert.False(RoleAssignFilter.Instance.IsBlock((byte)CombinationRoleType.Lover));
        Assert.False(RoleAssignFilter.Instance.IsBlock(ExtremeGhostRoleId.Wisp));

        // Update assignment count for Sheriff (AssignNum is 1) -> now blocked
        RoleAssignFilter.Instance.Update((int)ExtremeRoleId.Sheriff);
        Assert.True(RoleAssignFilter.Instance.IsBlock((int)ExtremeRoleId.Sheriff));

        // Update assignment count for Lover -> now blocked
        RoleAssignFilter.Instance.Update((byte)CombinationRoleType.Lover);
        Assert.True(RoleAssignFilter.Instance.IsBlock((byte)CombinationRoleType.Lover));

        // Increase AssignNum to 2 via updater
        RoleAssignFilterModelUpdater.IncreaseFilterAssignNum(model, filterGuid);
        Assert.Equal(2, model.FilterSet[filterGuid].AssignNum);

        // Remove filter role data
        RoleAssignFilterModelUpdater.RemoveFilterRole(model, filterGuid, sheriffFilterId);
        Assert.DoesNotContain(sheriffFilterId, model.FilterSet[filterGuid].RoleIds);

        RoleAssignFilterModelUpdater.RemoveFilterRole(model, filterGuid, loverFilterId);
        Assert.DoesNotContain(loverFilterId, model.FilterSet[filterGuid].RoleIds);

        RoleAssignFilterModelUpdater.RemoveFilterRole(model, filterGuid, wispFilterId);
        Assert.DoesNotContain(wispFilterId, model.FilterSet[filterGuid].RoleIds);

        // Reset filter
        RoleAssignFilterModelUpdater.ResetFilter(model, filterGuid);
        Assert.Empty(model.FilterSet[filterGuid].RoleIds);

        // Remove filter
        RoleAssignFilterModelUpdater.RemoveFilter(model, filterGuid);
        Assert.False(model.FilterSet.ContainsKey(filterGuid));
    }
}
