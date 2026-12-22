using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using BepInEx.Configuration;
using ExtremeRoles;
using ExtremeRoles.GhostRoles;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.RoleAssign.Model;
using ExtremeRoles.Roles;
using Xunit;

namespace ExtremeRoles.UnitTest.Module.RoleAssign.Model;


[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public class RoleAssignFilterModelTests
{
    public RoleAssignFilterModelTests()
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
    public void Test_RoleAssignFilterModel_Initialize_AddsDefaultLiberalRoles()
    {
        // Arrange
        string tempPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var config = new ConfigFile(tempPath, true);
        var entry = config.Bind("Test", "Filter", "");

        if (ExtremeRoles.GameMode.ExtremeGameModeManager.Instance == null)
        {
            ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
        }

        var model = new RoleAssignFilterModel(entry);
        RoleAssignFilterId expectedLeaderId = ExtremeRoleId.Leader;
        RoleAssignFilterId expectedDoveId = ExtremeRoleId.Dove;
        RoleAssignFilterId expectedMilitantId = ExtremeRoleId.Militant;

        // Act
        model.Initialize();

        // Assert
        Assert.Equal(expectedLeaderId, model.Id[0]);
        Assert.Equal(expectedDoveId, model.Id[1]);
        Assert.Equal(expectedMilitantId, model.Id[2]);
    }

    [Fact]
    public void Test_RoleAssignFilterModel_SerializeAndDeserialize_V2_PreservesData()
    {
        // Arrange
        string tempPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var config = new ConfigFile(tempPath, true);
        var entry = config.Bind("Test", "Filter", "");

        var model = new RoleAssignFilterModel(entry);
        var filterData = new RoleFilterSetData
        {
            AssignNum = 3,
        };
        filterData.RoleIds.Add(ExtremeRoleId.Sheriff);
        filterData.RoleIds.Add(CombinationRoleType.Lover);
        filterData.RoleIds.Add(ExtremeGhostRoleId.Wisp);
        model.FilterSet.Add(Guid.NewGuid(), filterData);

        // Act
        string serialized = model.SerializeToString();
        var deserializedModel = new RoleAssignFilterModel(entry);
        deserializedModel.DeserializeFromString(serialized);

        // Assert
        Assert.StartsWith("v2|", serialized);
        Assert.Single(deserializedModel.FilterSet);
        var deserializedData = deserializedModel.FilterSet.Values.First();
        Assert.Equal(3, deserializedData.AssignNum);
        Assert.Contains((RoleAssignFilterId)ExtremeRoleId.Sheriff, deserializedData.RoleIds);
        Assert.Contains((RoleAssignFilterId)CombinationRoleType.Lover, deserializedData.RoleIds);
        Assert.Contains((RoleAssignFilterId)ExtremeGhostRoleId.Wisp, deserializedData.RoleIds);
    }

    [Fact]
    public void Test_RoleAssignFilterModel_DeserializeV1_MigratesToV2()
    {
        // Arrange
        string tempPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var config = new ConfigFile(tempPath, true);
        var entry = config.Bind("Test", "Filter", "");

        var filterData = new RoleFilterData
        {
            AssignNum = 2,
            FilterNormalId = new Dictionary<int, ExtremeRoleId> { { 43, ExtremeRoleId.SpecialImpostor } },
            FilterCombinationId = new Dictionary<int, CombinationRoleType> { { 100, CombinationRoleType.Lover } },
            FilterGhostRole = new Dictionary<int, ExtremeGhostRoleId> { { 200, ExtremeGhostRoleId.Wisp } }
        };

        var serializer = new DataContractSerializer(typeof(RoleFilterData));
        string v1Serialized;
        using (var stream = new MemoryStream())
        {
            serializer.WriteObject(stream, filterData);
            v1Serialized = $"v1|{Convert.ToBase64String(stream.ToArray())}";
        }

        var deserializedModel = new RoleAssignFilterModel(entry);

        // Act
        deserializedModel.DeserializeFromString(v1Serialized);
        var deserializedData = deserializedModel.FilterSet.Values.First();
        bool addedSheriff = deserializedData.RoleIds.Add(ExtremeRoleId.Sheriff);

        // Assert
        Assert.Single(deserializedModel.FilterSet);
        Assert.Equal(2, deserializedData.AssignNum);
        Assert.Contains((RoleAssignFilterId)ExtremeRoleId.SpecialImpostor, deserializedData.RoleIds);
        Assert.True(addedSheriff);
        Assert.Contains((RoleAssignFilterId)ExtremeRoleId.Sheriff, deserializedData.RoleIds);
        Assert.Contains((RoleAssignFilterId)CombinationRoleType.Lover, deserializedData.RoleIds);
        Assert.Contains((RoleAssignFilterId)ExtremeGhostRoleId.Wisp, deserializedData.RoleIds);
    }

    [Fact]
    public void Test_RoleAssignFilterModel_DeserializeLegacy_MigratesToV2()
    {
        // Arrange
        string tempPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var config = new ConfigFile(tempPath, true);
        var entry = config.Bind("Test", "Filter", "");

        var filterData = new RoleFilterData
        {
            AssignNum = 1,
            FilterNormalId = new Dictionary<int, ExtremeRoleId> { { 0, ExtremeRoleId.Sheriff } },
            FilterCombinationId = new Dictionary<int, CombinationRoleType> { { 1, CombinationRoleType.Lover } },
            FilterGhostRole = new Dictionary<int, ExtremeGhostRoleId> { { 2, ExtremeGhostRoleId.Wisp } }
        };

        var serializer = new DataContractSerializer(typeof(RoleFilterData));
        string legacyBase64;
        using (var stream = new MemoryStream())
        {
            serializer.WriteObject(stream, filterData);
            legacyBase64 = Convert.ToBase64String(stream.ToArray());
        }

        var deserializedModel = new RoleAssignFilterModel(entry);

        // Act
        deserializedModel.DeserializeFromString(legacyBase64);

        // Assert
        Assert.Single(deserializedModel.FilterSet);
        var deserializedData = deserializedModel.FilterSet.Values.First();
        Assert.Equal(1, deserializedData.AssignNum);
        Assert.Contains((RoleAssignFilterId)ExtremeRoleId.Sheriff, deserializedData.RoleIds);
        Assert.Contains((RoleAssignFilterId)CombinationRoleType.Lover, deserializedData.RoleIds);
        Assert.Contains((RoleAssignFilterId)ExtremeGhostRoleId.Wisp, deserializedData.RoleIds);
    }
}
