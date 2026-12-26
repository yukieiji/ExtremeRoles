using System;
using System.Collections.Generic;
using System.Reflection;
using ExtremeRoles;
using ExtremeRoles.GhostRoles;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.RoleAssign;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace ExtremeRoles.UnitTest.Module.RoleAssign;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public class ExtremeRoleAssignDataBuilderTests : IDisposable
{
    private static readonly FieldInfo optionsField = typeof(OptionManager)
        .GetField("options", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private readonly Dictionary<OptionTab, OptionTabContainer> previousGhostTabs = [];

    public ExtremeRoleAssignDataBuilderTests()
    {
        MockSetupHelper.SetupUnityCommonMocks();
        MockSetupHelper.SetupAmongUsClientMock();
        MockSetupHelper.SetupLobbyMock();
        var plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
        MockSetupHelper.SetupMockConfig(plugin);
        MockSetupHelper.SetupLogger();
        MockSetupHelper.SetupDebugMode();
        MockSetupHelper.SetupGameOptionsManagerMock();

        MockSetupHelper.SetupOptionManager();

        var options = (Dictionary<OptionTab, OptionTabContainer>)optionsField.GetValue(OptionManager.Instance)!;
        foreach (OptionTab tab in new[] { OptionTab.GhostCrewmateTab, OptionTab.GhostImpostorTab, OptionTab.GhostNeutralTab })
        {
            this.previousGhostTabs[tab] = options[tab];
            options[tab] = new OptionTabContainer(tab);
        }
    }

    public void Dispose()
    {
        var options = (Dictionary<OptionTab, OptionTabContainer>)optionsField.GetValue(OptionManager.Instance)!;
        foreach (var (tab, container) in this.previousGhostTabs)
        {
            options[tab] = container;
        }
    }

    [Fact]
    public void Test_ExtremeRoleAssignDataBuilder_Build_ExecutesBehavioursAndReturnsAssignedData()
    {
        var mockRoleProvider = new Mock<IVanillaRoleProvider>();
        mockRoleProvider.SetupGet(x => x.AllCrewmate).Returns(new HashSet<AmongUs.GameOptions.RoleTypes>());
        mockRoleProvider.SetupGet(x => x.AllImpostor).Returns(new HashSet<AmongUs.GameOptions.RoleTypes>());

        var mockAssignData = new Mock<IVanillaRolePlayerAssignDataProvider>();
        mockAssignData.SetupGet(x => x.Data).Returns(new List<VanillaRolePlayerAssignData>());

        var playerRoleAssignData = new PlayerRoleAssignData(mockRoleProvider.Object, mockAssignData.Object);
        var mockSpawnDataManager = new Mock<ISpawnDataManager>();
        mockSpawnDataManager.SetupGet(x => x.UseGhostCombRole).Returns(new List<(CombinationRoleType, GhostAndAliveCombinationRoleManagerBase)>());

        var mockSpawnLimiter = new Mock<ISpawnLimiter>();

        var prepData = new PreparationData(playerRoleAssignData, mockSpawnDataManager.Object, mockSpawnLimiter.Object);

        var mockPreparer = new Mock<IRoleAssignDataPreparer>();
        mockPreparer.Setup(x => x.Prepare()).Returns(prepData);

        var mockFilterInitializer = new Mock<IAssignFilterInitializer>();
        var mockValidator = new Mock<IRoleAssignValidator>();
        mockValidator.Setup(x => x.IsReBuild(It.IsAny<PreparationData>())).Returns(false);

        var mockBehaviour = new Mock<IRoleAssignDataBuildBehaviour>();
        mockBehaviour.SetupGet(x => x.Priority).Returns((int)ExtremeRoleAssignDataBuilder.Priority.Single);
        mockBehaviour.Setup(x => x.Build(It.Ref<PreparationData>.IsAny))
            .Callback((in PreparationData data) =>
            {
                data.Assign.AddAssignData(new PlayerToSingleRoleAssignData(1, (int)ExtremeRoleId.Sheriff, data.Assign.ControlId));
            });

        var services = new ServiceCollection();
        services.AddSingleton(mockBehaviour.Object);
        var serviceProvider = services.BuildServiceProvider();

        if (ExtremeRoles.GameMode.ExtremeGameModeManager.Instance == null)
        {
            ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
        }

        var builder = new ExtremeRoleAssignDataBuilder(
            serviceProvider,
            mockPreparer.Object,
            mockFilterInitializer.Object,
            mockValidator.Object);

        var result = builder.Build();

        Assert.Single(result);
        Assert.IsType<PlayerToSingleRoleAssignData>(result[0]);
        var single = (PlayerToSingleRoleAssignData)result[0];
        Assert.Equal((byte)1, single.PlayerId);
        Assert.Equal((int)ExtremeRoleId.Sheriff, single.RoleId);
        Assert.Equal(0, single.ControlId);

        mockFilterInitializer.Verify(x => x.Initialize(It.IsAny<RoleAssignFilter>(), It.IsAny<PreparationData>()), Times.Once);
        mockBehaviour.Verify(x => x.Build(It.Ref<PreparationData>.IsAny), Times.Once);
    }
}
