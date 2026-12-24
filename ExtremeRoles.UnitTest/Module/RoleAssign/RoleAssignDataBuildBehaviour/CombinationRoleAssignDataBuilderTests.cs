using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using ExtremeRoles.GameMode;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.RoleAssign;
using ExtremeRoles.Module.RoleAssign.Model;
using ExtremeRoles.Module.RoleAssign.RoleAssignDataBuildBehaviour;
using ExtremeRoles.Module.RoleAssign.Update;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using Moq;
using Xunit;

namespace ExtremeRoles.UnitTest.Module.RoleAssign.RoleAssignDataBuildBehaviour;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public class CombinationRoleAssignDataBuilderTests
{
    public CombinationRoleAssignDataBuilderTests()
    {
        MockSetupHelper.SetupUnityCommonMocks();
        MockSetupHelper.SetupExtremeSystemTypeManagerMock();
        MockSetupHelper.SetupAmongUsClientMock();
        MockSetupHelper.SetupLobbyMock();
        MockSetupHelper.SetupGameDataMock();
        var plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
        MockSetupHelper.SetupMockConfig(plugin);
        MockSetupHelper.SetupLogger();
        MockSetupHelper.SetupDebugMode();

        var mockOptions = new Mock<IGameOptions>(System.IntPtr.Zero);
        mockOptions.SetupGet(o => o.NumImpostors).Returns(2);
        mockOptions.Setup(o => o.GetInt(Int32OptionNames.NumImpostors)).Returns(2);

        var mockOptionsMgr = new Mock<GameOptionsManager>(System.IntPtr.Zero);
        mockOptionsMgr.SetupGet(m => m.currentGameOptions).Returns(mockOptions.Object);
        mockOptionsMgr.SetupGet(m => m.CurrentGameOptions).Returns(mockOptions.Object);

        var mockOptionsMgrHelper = new Mock<MockGameOptionsManagerget_InstanceHelper>();
        mockOptionsMgrHelper.Setup(h => h.Invoke()).Returns(mockOptionsMgr.Object);
        MockGameOptionsManagerget_InstanceHelper.Instance = mockOptionsMgrHelper.Object;

        MockSetupHelper.SetupOptionManager();
        ExtremeRoleManager.CreateCombinationRoleOptions();

        if (ExtremeGameModeManager.Instance == null)
        {
            ExtremeGameModeManager.Create(GameModes.Normal);
        }

        RoleAssignFilter.Instance.Model.FilterSet.Clear();
        RoleAssignFilter.Instance.Initialize();
        PlayerCache.RemovePlayerControl(_ => true);
    }

    private static PlayerControl CreateMockPlayerControl(byte playerId, RoleTypes roleType = RoleTypes.Crewmate)
    {
        var mockPc = new Mock<PlayerControl>(System.IntPtr.Zero);
        mockPc.SetupGet(p => p.PlayerId).Returns(playerId);

        var mockData = new Mock<NetworkedPlayerInfo>(System.IntPtr.Zero);
        mockPc.SetupGet(p => p.Data).Returns(mockData.Object);

        var mockRole = new Mock<RoleBehaviour>(System.IntPtr.Zero);
        mockRole.SetupGet(r => r.Role).Returns(roleType);
        mockData.SetupGet(d => d.Role).Returns(mockRole.Object);

        return mockPc.Object;
    }

    [Fact]
    public void Build_WithEmptyCombRoles_DoesNotAssign()
    {
        var builder = new CombinationRoleAssignDataBuilder();

        var mockRoleProvider = new Mock<IVanillaRoleProvider>();
        mockRoleProvider.SetupGet(x => x.AllCrewmate).Returns(new HashSet<RoleTypes>());
        mockRoleProvider.SetupGet(x => x.AllImpostor).Returns(new HashSet<RoleTypes>());

        var mockAssignData = new Mock<IVanillaRolePlayerAssignDataProvider>();
        mockAssignData.SetupGet(x => x.Data).Returns(new List<VanillaRolePlayerAssignData>());

        var playerRoleAssignData = new PlayerRoleAssignData(mockRoleProvider.Object, mockAssignData.Object);
        var mockSpawnData = new Mock<ISpawnDataManager>();
        mockSpawnData.SetupGet(x => x.CurrentCombRoleSpawnData)
            .Returns(new Dictionary<byte, CombinationRoleSpawnData>());

        var mockLimiter = new Mock<ISpawnLimiter>();

        var prepData = new PreparationData(playerRoleAssignData, mockSpawnData.Object, mockLimiter.Object);

        builder.Build(prepData);

        Assert.Empty(playerRoleAssignData.Data);
    }

    [Fact]
    public void Build_AssignsMultipleCombinationRolesToMultiplePlayers()
    {
        PlayerCache.RemovePlayerControl(_ => true);
        var pc1 = CreateMockPlayerControl(1, RoleTypes.Crewmate);
        var pc2 = CreateMockPlayerControl(2, RoleTypes.Crewmate);
        PlayerCache.AddPlayerControl(pc1);
        PlayerCache.AddPlayerControl(pc2);

        var builder = new CombinationRoleAssignDataBuilder();

        byte combType = (byte)CombinationRoleType.Lover;

        var mockRoleProvider = new Mock<IVanillaRoleProvider>();
        mockRoleProvider.SetupGet(x => x.AllCrewmate).Returns(new HashSet<RoleTypes> { RoleTypes.Crewmate });
        mockRoleProvider.SetupGet(x => x.AllImpostor).Returns(new HashSet<RoleTypes>());

        var players = new List<VanillaRolePlayerAssignData>
        {
            new VanillaRolePlayerAssignData(1, "Player1", RoleTypes.Crewmate),
            new VanillaRolePlayerAssignData(2, "Player2", RoleTypes.Crewmate)
        };
        var mockAssignData = new Mock<IVanillaRolePlayerAssignDataProvider>();
        mockAssignData.SetupGet(x => x.Data).Returns(players);

        var playerRoleAssignData = new PlayerRoleAssignData(mockRoleProvider.Object, mockAssignData.Object);

        var combManager = ExtremeRoleManager.CombRole[combType];
        combManager.Initialize();

        var combSpawnData = new Dictionary<byte, CombinationRoleSpawnData>
        {
            { combType, new CombinationRoleSpawnData(combManager, 1, 100, 10, false) }
        };

        var mockSpawnData = new Mock<ISpawnDataManager>();
        mockSpawnData.SetupGet(x => x.CurrentCombRoleSpawnData).Returns(combSpawnData);

        var mockLimiter = new Mock<ISpawnLimiter>();
        mockLimiter.Setup(x => x.CanSpawn(It.IsAny<ExtremeRoleType>(), It.IsAny<int>())).Returns(true);

        var prepData = new PreparationData(playerRoleAssignData, mockSpawnData.Object, mockLimiter.Object);

        builder.Build(prepData);

        Assert.True(playerRoleAssignData.Data.Count >= 2);
        Assert.Contains(playerRoleAssignData.Data, a => a is PlayerToCombRoleAssignData comb && comb.PlayerId == 1 && comb.CombTypeId == combType);
        Assert.Contains(playerRoleAssignData.Data, a => a is PlayerToCombRoleAssignData comb && comb.PlayerId == 2 && comb.CombTypeId == combType);
    }

    [Fact]
    public void Build_WhenCombRoleBlockedByFilter_DoesNotAssign()
    {
        var builder = new CombinationRoleAssignDataBuilder();

        byte combType = (byte)CombinationRoleType.Lover;
        var filterGuid = Guid.NewGuid();
        RoleAssignFilterModelUpdater.AddFilter(RoleAssignFilter.Instance.Model, filterGuid);
        RoleAssignFilterModelUpdater.AddRoleData(RoleAssignFilter.Instance.Model, filterGuid, CombinationRoleType.Lover);
        RoleAssignFilter.Instance.Initialize();
        RoleAssignFilter.Instance.Update(combType);

        var mockRoleProvider = new Mock<IVanillaRoleProvider>();
        mockRoleProvider.SetupGet(x => x.AllCrewmate).Returns(new HashSet<RoleTypes> { RoleTypes.Crewmate });
        mockRoleProvider.SetupGet(x => x.AllImpostor).Returns(new HashSet<RoleTypes>());

        var mockAssignData = new Mock<IVanillaRolePlayerAssignDataProvider>();
        mockAssignData.SetupGet(x => x.Data).Returns(new List<VanillaRolePlayerAssignData>
        {
            new VanillaRolePlayerAssignData(1, "Player1", RoleTypes.Crewmate)
        });

        var playerRoleAssignData = new PlayerRoleAssignData(mockRoleProvider.Object, mockAssignData.Object);

        var combManager = ExtremeRoleManager.CombRole[combType];
        var combSpawnData = new Dictionary<byte, CombinationRoleSpawnData>
        {
            { combType, new CombinationRoleSpawnData(combManager, 1, 100, 10, false) }
        };

        var mockSpawnData = new Mock<ISpawnDataManager>();
        mockSpawnData.SetupGet(x => x.CurrentCombRoleSpawnData).Returns(combSpawnData);

        var mockLimiter = new Mock<ISpawnLimiter>();
        mockLimiter.Setup(x => x.CanSpawn(It.IsAny<ExtremeRoleType>(), It.IsAny<int>())).Returns(true);

        var prepData = new PreparationData(playerRoleAssignData, mockSpawnData.Object, mockLimiter.Object);

        builder.Build(prepData);

        Assert.Empty(playerRoleAssignData.Data);
    }

    [Fact]
    public void Build_WhenLimiterCannotSpawn_DoesNotAssign()
    {
        var builder = new CombinationRoleAssignDataBuilder();

        byte combType = (byte)CombinationRoleType.Lover;

        var mockRoleProvider = new Mock<IVanillaRoleProvider>();
        mockRoleProvider.SetupGet(x => x.AllCrewmate).Returns(new HashSet<RoleTypes> { RoleTypes.Crewmate });
        mockRoleProvider.SetupGet(x => x.AllImpostor).Returns(new HashSet<RoleTypes>());

        var mockAssignData = new Mock<IVanillaRolePlayerAssignDataProvider>();
        mockAssignData.SetupGet(x => x.Data).Returns(new List<VanillaRolePlayerAssignData>
        {
            new VanillaRolePlayerAssignData(1, "Player1", RoleTypes.Crewmate),
            new VanillaRolePlayerAssignData(2, "Player2", RoleTypes.Crewmate)
        });

        var playerRoleAssignData = new PlayerRoleAssignData(mockRoleProvider.Object, mockAssignData.Object);

        var combManager = ExtremeRoleManager.CombRole[combType];
        var combSpawnData = new Dictionary<byte, CombinationRoleSpawnData>
        {
            { combType, new CombinationRoleSpawnData(combManager, 1, 100, 10, false) }
        };

        var mockSpawnData = new Mock<ISpawnDataManager>();
        mockSpawnData.SetupGet(x => x.CurrentCombRoleSpawnData).Returns(combSpawnData);

        var mockLimiter = new Mock<ISpawnLimiter>();
        mockLimiter.Setup(x => x.CanSpawn(It.IsAny<ExtremeRoleType>(), It.IsAny<int>())).Returns(false);

        var prepData = new PreparationData(playerRoleAssignData, mockSpawnData.Object, mockLimiter.Object);

        builder.Build(prepData);

        Assert.Empty(playerRoleAssignData.Data);
    }

    private static void SetupMultiAssignOption(CombinationRoleType combType, bool isMultiAssign)
    {
        if (OptionManager.Instance.TryGetCategory(
                OptionTab.CombinationTab,
                ExtremeRoleManager.GetCombRoleGroupId(combType),
                out var cate))
        {
            var option = cate.Get((int)CombinationRoleCommonOption.IsMultiAssign);
            option.Selection = isMultiAssign ? 1 : 0;
        }
    }

    [Fact]
    public void Build_NeutralCombRoleWithMultiAssign_DoesNotAssignToVanillaCrewmateAdditionalRole()
    {
        // Arrange
        PlayerCache.RemovePlayerControl(_ => true);
        var pc1 = CreateMockPlayerControl(1, RoleTypes.Engineer);
        var pc2 = CreateMockPlayerControl(2, RoleTypes.Scientist);
        var pc3 = CreateMockPlayerControl(3, RoleTypes.Impostor);
        PlayerCache.AddPlayerControl(pc1);
        PlayerCache.AddPlayerControl(pc2);
        PlayerCache.AddPlayerControl(pc3);

        byte combType = (byte)CombinationRoleType.HeroAca;
        SetupMultiAssignOption(CombinationRoleType.HeroAca, true);
        var combManager = ExtremeRoleManager.CombRole[combType];
        combManager.Initialize();

        var mockRoleProvider = new Mock<IVanillaRoleProvider>();
        mockRoleProvider.SetupGet(x => x.AllCrewmate).Returns(new HashSet<RoleTypes> { RoleTypes.Crewmate, RoleTypes.Engineer, RoleTypes.Scientist });
        mockRoleProvider.SetupGet(x => x.AllImpostor).Returns(new HashSet<RoleTypes> { RoleTypes.Impostor });

        var mockAssignData = new Mock<IVanillaRolePlayerAssignDataProvider>();
        mockAssignData.SetupGet(x => x.Data).Returns(new List<VanillaRolePlayerAssignData>
        {
            new VanillaRolePlayerAssignData(1, "Player1", RoleTypes.Engineer),
            new VanillaRolePlayerAssignData(2, "Player2", RoleTypes.Scientist),
            new VanillaRolePlayerAssignData(3, "Player3", RoleTypes.Impostor)
        });

        var playerRoleAssignData = new PlayerRoleAssignData(mockRoleProvider.Object, mockAssignData.Object);
        var combSpawnData = new Dictionary<byte, CombinationRoleSpawnData>
        {
            { combType, new CombinationRoleSpawnData(combManager, 1, 100, 10, true) }
        };

        var mockSpawnData = new Mock<ISpawnDataManager>();
        mockSpawnData.SetupGet(x => x.CurrentCombRoleSpawnData).Returns(combSpawnData);

        var mockLimiter = new Mock<ISpawnLimiter>();
        mockLimiter.Setup(x => x.CanSpawn(It.IsAny<ExtremeRoleType>(), It.IsAny<int>())).Returns(true);

        var prepData = new PreparationData(playerRoleAssignData, mockSpawnData.Object, mockLimiter.Object);
        var builder = new CombinationRoleAssignDataBuilder();

        // Act
        builder.Build(prepData);

        // Assert
        Assert.DoesNotContain(
            playerRoleAssignData.Data,
            a => a.RoleId == (int)ExtremeRoleId.Vigilante);
        Assert.Contains(
            playerRoleAssignData.Data,
            a => a.RoleId == (int)ExtremeRoleId.Hero);
        Assert.Contains(
            playerRoleAssignData.Data,
            a => a.RoleId == (int)ExtremeRoleId.Villain);
    }

    [Fact]
    public void Build_NeutralCombRoleWithMultiAssign_AssignsOnlyToDefaultCrewmate()
    {
        // Arrange
        PlayerCache.RemovePlayerControl(_ => true);
        var pc1 = CreateMockPlayerControl(1, RoleTypes.Engineer);
        var pc2 = CreateMockPlayerControl(2, RoleTypes.Crewmate);
        var pc3 = CreateMockPlayerControl(3, RoleTypes.Crewmate);
        var pc4 = CreateMockPlayerControl(4, RoleTypes.Impostor);
        PlayerCache.AddPlayerControl(pc1);
        PlayerCache.AddPlayerControl(pc2);
        PlayerCache.AddPlayerControl(pc3);
        PlayerCache.AddPlayerControl(pc4);

        byte combType = (byte)CombinationRoleType.HeroAca;
        SetupMultiAssignOption(CombinationRoleType.HeroAca, true);
        var combManager = ExtremeRoleManager.CombRole[combType];
        combManager.Initialize();

        var mockRoleProvider = new Mock<IVanillaRoleProvider>();
        mockRoleProvider.SetupGet(x => x.AllCrewmate).Returns(new HashSet<RoleTypes> { RoleTypes.Crewmate, RoleTypes.Engineer });
        mockRoleProvider.SetupGet(x => x.AllImpostor).Returns(new HashSet<RoleTypes> { RoleTypes.Impostor });

        var mockAssignData = new Mock<IVanillaRolePlayerAssignDataProvider>();
        mockAssignData.SetupGet(x => x.Data).Returns(new List<VanillaRolePlayerAssignData>
        {
            new VanillaRolePlayerAssignData(1, "Player1", RoleTypes.Engineer),
            new VanillaRolePlayerAssignData(2, "Player2", RoleTypes.Crewmate),
            new VanillaRolePlayerAssignData(3, "Player3", RoleTypes.Crewmate),
            new VanillaRolePlayerAssignData(4, "Player4", RoleTypes.Impostor)
        });

        var playerRoleAssignData = new PlayerRoleAssignData(mockRoleProvider.Object, mockAssignData.Object);
        var combSpawnData = new Dictionary<byte, CombinationRoleSpawnData>
        {
            { combType, new CombinationRoleSpawnData(combManager, 1, 100, 10, true) }
        };

        var mockSpawnData = new Mock<ISpawnDataManager>();
        mockSpawnData.SetupGet(x => x.CurrentCombRoleSpawnData).Returns(combSpawnData);

        var mockLimiter = new Mock<ISpawnLimiter>();
        mockLimiter.Setup(x => x.CanSpawn(It.IsAny<ExtremeRoleType>(), It.IsAny<int>())).Returns(true);

        var prepData = new PreparationData(playerRoleAssignData, mockSpawnData.Object, mockLimiter.Object);
        var builder = new CombinationRoleAssignDataBuilder();

        // Act
        builder.Build(prepData);

        // Assert
        Assert.Contains(
            playerRoleAssignData.Data,
            a => a is PlayerToCombRoleAssignData comb &&
                comb.RoleId == (int)ExtremeRoleId.Vigilante &&
                comb.AmongUsRoleId == (byte)RoleTypes.Crewmate);
        Assert.DoesNotContain(
            playerRoleAssignData.Data,
            a => a.PlayerId == 1 && a.RoleId == (int)ExtremeRoleId.Vigilante);
    }

    [Fact]
    public void Build_CrewmateCombRoleWithMultiAssign_AssignsToVanillaCrewmateAdditionalRole()
    {
        // Arrange
        PlayerCache.RemovePlayerControl(_ => true);
        var pc1 = CreateMockPlayerControl(1, RoleTypes.Engineer);
        var pc2 = CreateMockPlayerControl(2, RoleTypes.Scientist);
        PlayerCache.AddPlayerControl(pc1);
        PlayerCache.AddPlayerControl(pc2);

        byte combType = (byte)CombinationRoleType.Lover;
        SetupMultiAssignOption(CombinationRoleType.Lover, true);

        var combManager = ExtremeRoleManager.CombRole[combType];
        combManager.Initialize();

        var mockRoleProvider = new Mock<IVanillaRoleProvider>();
        mockRoleProvider.SetupGet(x => x.AllCrewmate).Returns(new HashSet<RoleTypes> { RoleTypes.Crewmate, RoleTypes.Engineer, RoleTypes.Scientist });
        mockRoleProvider.SetupGet(x => x.AllImpostor).Returns(new HashSet<RoleTypes>());

        var mockAssignData = new Mock<IVanillaRolePlayerAssignDataProvider>();
        mockAssignData.SetupGet(x => x.Data).Returns(new List<VanillaRolePlayerAssignData>
        {
            new VanillaRolePlayerAssignData(1, "Player1", RoleTypes.Engineer),
            new VanillaRolePlayerAssignData(2, "Player2", RoleTypes.Scientist)
        });

        var playerRoleAssignData = new PlayerRoleAssignData(mockRoleProvider.Object, mockAssignData.Object);
        var combSpawnData = new Dictionary<byte, CombinationRoleSpawnData>
        {
            { combType, new CombinationRoleSpawnData(combManager, 1, 100, 10, true) }
        };

        var mockSpawnData = new Mock<ISpawnDataManager>();
        mockSpawnData.SetupGet(x => x.CurrentCombRoleSpawnData).Returns(combSpawnData);

        var mockLimiter = new Mock<ISpawnLimiter>();
        mockLimiter.Setup(x => x.CanSpawn(It.IsAny<ExtremeRoleType>(), It.IsAny<int>())).Returns(true);

        var prepData = new PreparationData(playerRoleAssignData, mockSpawnData.Object, mockLimiter.Object);
        var builder = new CombinationRoleAssignDataBuilder();

        // Act
        builder.Build(prepData);

        // Assert
        Assert.Equal(2, playerRoleAssignData.Data.Count);
        Assert.Contains(
            playerRoleAssignData.Data,
            a => a is PlayerToCombRoleAssignData comb && comb.PlayerId == 1 && comb.CombTypeId == combType);
        Assert.Contains(
            playerRoleAssignData.Data,
            a => a is PlayerToCombRoleAssignData comb && comb.PlayerId == 2 && comb.CombTypeId == combType);
    }

    [Fact]
    public void Build_HeroAcaWithMultiAssignAndSingleDefaultCrewmateFirst_AssignsVigilanteWithoutMissing()
    {
        // Arrange
        PlayerCache.RemovePlayerControl(_ => true);
        var pc1 = CreateMockPlayerControl(1, RoleTypes.Crewmate);
        var pc2 = CreateMockPlayerControl(2, RoleTypes.Engineer);
        var pc3 = CreateMockPlayerControl(3, RoleTypes.Scientist);
        var pc4 = CreateMockPlayerControl(4, RoleTypes.Impostor);
        PlayerCache.AddPlayerControl(pc1);
        PlayerCache.AddPlayerControl(pc2);
        PlayerCache.AddPlayerControl(pc3);
        PlayerCache.AddPlayerControl(pc4);

        byte combType = (byte)CombinationRoleType.HeroAca;
        SetupMultiAssignOption(CombinationRoleType.HeroAca, true);

        var combManager = ExtremeRoleManager.CombRole[combType];
        combManager.Initialize();

        var mockRoleProvider = new Mock<IVanillaRoleProvider>();
        mockRoleProvider.SetupGet(x => x.AllCrewmate).Returns(new HashSet<RoleTypes> { RoleTypes.Crewmate, RoleTypes.Engineer, RoleTypes.Scientist });
        mockRoleProvider.SetupGet(x => x.AllImpostor).Returns(new HashSet<RoleTypes> { RoleTypes.Impostor });

        var mockAssignData = new Mock<IVanillaRolePlayerAssignDataProvider>();
        mockAssignData.SetupGet(x => x.Data).Returns(new List<VanillaRolePlayerAssignData>
        {
            new VanillaRolePlayerAssignData(1, "Player1", RoleTypes.Crewmate),
            new VanillaRolePlayerAssignData(2, "Player2", RoleTypes.Engineer),
            new VanillaRolePlayerAssignData(3, "Player3", RoleTypes.Scientist),
            new VanillaRolePlayerAssignData(4, "Player4", RoleTypes.Impostor)
        });

        var playerRoleAssignData = new PlayerRoleAssignData(mockRoleProvider.Object, mockAssignData.Object);
        var combSpawnData = new Dictionary<byte, CombinationRoleSpawnData>
        {
            { combType, new CombinationRoleSpawnData(combManager, 1, 100, 10, true) }
        };

        var mockSpawnData = new Mock<ISpawnDataManager>();
        mockSpawnData.SetupGet(x => x.CurrentCombRoleSpawnData).Returns(combSpawnData);

        var mockLimiter = new Mock<ISpawnLimiter>();
        mockLimiter.Setup(x => x.CanSpawn(It.IsAny<ExtremeRoleType>(), It.IsAny<int>())).Returns(true);

        var prepData = new PreparationData(playerRoleAssignData, mockSpawnData.Object, mockLimiter.Object);
        var builder = new CombinationRoleAssignDataBuilder();

        // Act
        builder.Build(prepData);

        // Assert
        Assert.Equal(3, playerRoleAssignData.Data.Count);
        Assert.Contains(
            playerRoleAssignData.Data,
            a => a is PlayerToCombRoleAssignData comb &&
                comb.RoleId == (int)ExtremeRoleId.Vigilante &&
                comb.PlayerId == 1 &&
                comb.AmongUsRoleId == (byte)RoleTypes.Crewmate);
        Assert.Contains(
            playerRoleAssignData.Data,
            a => a is PlayerToCombRoleAssignData comb &&
                comb.RoleId == (int)ExtremeRoleId.Hero &&
                (comb.PlayerId == 2 || comb.PlayerId == 3));
        Assert.Contains(
            playerRoleAssignData.Data,
            a => a is PlayerToCombRoleAssignData comb &&
                comb.RoleId == (int)ExtremeRoleId.Villain &&
                comb.PlayerId == 4);
    }
}
