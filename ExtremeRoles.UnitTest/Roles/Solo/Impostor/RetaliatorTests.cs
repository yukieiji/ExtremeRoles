using System;
using AmongUs.GameOptions;
using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Impostor.Retaliator;
using ExtremeRoles.Extension.Player;
using ExtremeRoles.Roles.Solo.Neutral;
using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class RetaliatorTests
{
    private readonly Mock<AmongUsClient> mockClient;
    private readonly Mock<PlayerControl> mockLocalPlayer;

    public RetaliatorTests()
    {
        MockSetupHelper.SetupUnityCommonMocks();
        var plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
        MockSetupHelper.SetupMockConfig(plugin);

        SetupTranslationControllerMock();
        MockSetupHelper.SetupConstantsHelpers();
        MockSetupHelper.SetupObjectImplicitHelpers();
        MockSetupHelper.SetupPlayerVoteAreaMocks();
        MockSetupHelper.SetupDestroyableSingletonMock<RoleManager>();

        mockClient = MockSetupHelper.SetupAmongUsClientMock();
        var mockWriter = new Mock<MessageWriter>(IntPtr.Zero);
        mockClient.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
            .Returns(mockWriter.Object);

        mockLocalPlayer = MockSetupHelper.SetupPlayerControlMocks();
        mockLocalPlayer.SetupGet(p => p.PlayerId).Returns((byte)1);

        MockSetupHelper.SetupGameDataMock();
        MockSetupHelper.SetupGameOptionsManagerMock();
        MockSetupHelper.SetupOptionManager();

        if (ExtremeRolesPlugin.ShipState == null)
        {
            var shipStateProp = typeof(ExtremeRolesPlugin).GetProperty(
                nameof(ExtremeRolesPlugin.ShipState),
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            shipStateProp?.SetValue(null, new ExtremeRoles.Module.ExtremeShipStatus.ExtremeShipStatus());
        }
    }

    private static void SetupTranslationControllerMock()
    {
        var mockTranslation = MockSetupHelper.SetupDestroyableSingletonMock<TranslationController>();
        mockTranslation.Setup(t => t.GetString(It.IsAny<StringNames>())).Returns("TestString");
        mockTranslation.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppReferenceArray<Il2CppSystem.Object>>())).Returns("TestString");
        mockTranslation.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>())).Returns("TestString");
        mockTranslation.Setup(t => t.GetString(It.IsAny<StringNames>(), It.IsAny<Il2CppReferenceArray<Il2CppSystem.Object>>())).Returns("TestString");
    }

    private static RetaliatorRole CreateAndInitRole(byte playerId = 1)
    {
        var role = new RetaliatorRole();
        role.CreateRoleAllOption();
        role.Initialize();
        ExtremeRoleManager.GameRole[playerId] = role;
        return role;
    }

    [Fact]
    public void StatusModel_TargetPlayer_DecrementsUsesAndIncrementsMeetingCount()
    {
        // Arrange
        var status = new RetaliatorStatusModel(0, 3, 2, RetaliatorTargetTeam.CrewmateOnly, true);

        // Act
        status.TargetPlayer(2);

        // Assert
        Assert.Equal(2, status.RemainingAbilityUses);
        Assert.Equal(1, status.CurrentMeetingTargetCount);
        Assert.True(status.IsTargeted(2));
    }

    [Fact]
    public void RetaliatorRole_TryRolePlayerKillTo_WhenPreAwake_IncrementsKillCountAndAwakesWhenThresholdReached()
    {
        // Arrange
        var role = CreateAndInitRole(1);
        var status = new RetaliatorStatusModel(2, 3, 1, RetaliatorTargetTeam.CrewmateOnly, true);
        typeof(RetaliatorRole).GetField("status", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(role, status);

        var killer = new Mock<PlayerControl>().Object;
        var target = new Mock<PlayerControl>().Object;

        // Act 1
        role.TryRolePlayerKillTo(killer, target);

        // Assert 1
        Assert.Equal(1, status.AwakeKillCount);
        Assert.False(status.IsAwake);

        // Act 2
        role.TryRolePlayerKillTo(killer, target);

        // Assert 2
        Assert.Equal(0, status.AwakeKillCount);
        Assert.True(status.IsAwake);
    }

    [Fact]
    public void AbilityHandler_TryKilledFrom_WhenTargetedMatchingTeam_BlocksKill()
    {
        // Arrange
        var status = new RetaliatorStatusModel(0, 3, 1, RetaliatorTargetTeam.CrewmateOnly, true);
        status.TargetPlayer(2);
        var handler = new RetaliatorAbilityHandler(status);

        var crewmateRole = new Sheriff();
        crewmateRole.CreateRoleAllOption();
        crewmateRole.Initialize();
        ExtremeRoleManager.GameRole[2] = crewmateRole;

        var mockRetaliatorPlayer = new Mock<PlayerControl>(IntPtr.Zero);
        mockRetaliatorPlayer.SetupGet(p => p.PlayerId).Returns((byte)1);
        var mockRetaliatorData = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
        mockRetaliatorData.SetupGet(d => d.PlayerId).Returns((byte)1);
        mockRetaliatorData.SetupGet(d => d.Disconnected).Returns(false);
        mockRetaliatorData.SetupGet(d => d.Object).Returns(mockRetaliatorPlayer.Object);
        mockRetaliatorPlayer.SetupGet(p => p.Data).Returns(mockRetaliatorData.Object);

        var mockAttackerPlayer = new Mock<PlayerControl>(IntPtr.Zero);
        mockAttackerPlayer.SetupGet(p => p.PlayerId).Returns((byte)2);
        var mockAttackerData = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
        mockAttackerData.SetupGet(d => d.PlayerId).Returns((byte)2);
        mockAttackerData.SetupGet(d => d.Disconnected).Returns(false);
        mockAttackerData.SetupGet(d => d.Object).Returns(mockAttackerPlayer.Object);
        mockAttackerPlayer.SetupGet(p => p.Data).Returns(mockAttackerData.Object);

        ExtremeRoles.Performance.PlayerCache.AddPlayerControl(mockRetaliatorPlayer.Object);
        ExtremeRoles.Performance.PlayerCache.AddPlayerControl(mockAttackerPlayer.Object);

        // Act
        bool result = handler.TryKilledFrom(mockRetaliatorPlayer.Object, mockAttackerPlayer.Object);

        // Assert
        Assert.False(result); // Kill blocked
    }

    [Fact]
    public void AbilityHandler_TryKilledFrom_WhenTargetedNonMatchingTeam_AllowsKill()
    {
        // Arrange: Retaliator target team is CrewmateOnly, but attacker is Impostor
        var status = new RetaliatorStatusModel(0, 3, 1, RetaliatorTargetTeam.CrewmateOnly, true);
        status.TargetPlayer(2);
        var handler = new RetaliatorAbilityHandler(status);

        var impostorRole = new YoYo();
        impostorRole.CreateRoleAllOption();
        impostorRole.Initialize();
        ExtremeRoleManager.GameRole[2] = impostorRole;

        var mockRetaliatorPlayer = new Mock<PlayerControl>(IntPtr.Zero);
        mockRetaliatorPlayer.SetupGet(p => p.PlayerId).Returns((byte)1);
        var mockRetaliatorData = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
        mockRetaliatorData.SetupGet(d => d.PlayerId).Returns((byte)1);
        mockRetaliatorData.SetupGet(d => d.Disconnected).Returns(false);
        mockRetaliatorData.SetupGet(d => d.Object).Returns(mockRetaliatorPlayer.Object);
        mockRetaliatorPlayer.SetupGet(p => p.Data).Returns(mockRetaliatorData.Object);

        var mockAttackerPlayer = new Mock<PlayerControl>(IntPtr.Zero);
        mockAttackerPlayer.SetupGet(p => p.PlayerId).Returns((byte)2);
        var mockAttackerData = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
        mockAttackerData.SetupGet(d => d.PlayerId).Returns((byte)2);
        mockAttackerData.SetupGet(d => d.Disconnected).Returns(false);
        mockAttackerData.SetupGet(d => d.Object).Returns(mockAttackerPlayer.Object);
        mockAttackerPlayer.SetupGet(p => p.Data).Returns(mockAttackerData.Object);

        ExtremeRoles.Performance.PlayerCache.AddPlayerControl(mockRetaliatorPlayer.Object);
        ExtremeRoles.Performance.PlayerCache.AddPlayerControl(mockAttackerPlayer.Object);

        // Act
        bool result = handler.TryKilledFrom(mockRetaliatorPlayer.Object, mockAttackerPlayer.Object);

        // Assert
        Assert.True(result); // Kill allowed because team did not match
    }

    [Fact]
    public void RetaliatorRole_IsBlockMeetingButtonAbility_WhenAwake_AllowsValidTargetRegardlessOfTeam()
    {
        // Arrange: Player 1 (Local) is Retaliator, Player 2 is target
        var targetRole = new YoYo(); // Impostor role
        targetRole.CreateRoleAllOption();
        targetRole.Initialize();

        var role = CreateAndInitRole(1);
        ExtremeRoleManager.GameRole[0] = targetRole;
        ExtremeRoleManager.GameRole[2] = targetRole;

        // Awaken Retaliator
        role.TryRolePlayerKillTo(null!, null!);

        var mockPva = new Mock<PlayerVoteArea>(IntPtr.Zero);
        mockPva.SetupGet(p => p.PlayerId).Returns((byte)2);

        // Act
        bool isBlocked = role.IsBlockMeetingButtonAbility(mockPva.Object);

		// Assert
		Assert.False(isBlocked); // Allowed in meeting regardless of target team (no team leak)
	}

    [Fact]
    public void RetaliatorRole_IsBlockMeetingButtonAbility_WhenTargetingSelf_BlocksAbility()
    {
        // Arrange: Player 1 (Local) is Retaliator
        var role = CreateAndInitRole(1);

        var mockPva = new Mock<PlayerVoteArea>(IntPtr.Zero);
        mockPva.SetupGet(p => p.PlayerId).Returns((byte)1); // Self

        // Act
        bool isBlocked = role.IsBlockMeetingButtonAbility(mockPva.Object);

        // Assert
        Assert.True(isBlocked); // Blocked for self
    }

    [Fact]
    public void RetaliatorRole_GetRolePlayerNameTag_WhenTargeted_ReturnsTagContainingString()
    {
        // Arrange
        var role = CreateAndInitRole(1);
        role.TargetPlayer(2);

        var crewmateRole = new Sheriff();
        crewmateRole.CreateRoleAllOption();
        crewmateRole.Initialize();

        // Act
        string tag = role.GetRolePlayerNameTag(crewmateRole, 2);
        string untargetedTag = role.GetRolePlayerNameTag(crewmateRole, 3);

        // Assert
        Assert.Contains("■", tag);
        Assert.DoesNotContain("■", untargetedTag);
    }

    [Fact]
    public void StatusModel_ClearTargets_ClearsTargetsWithoutChangingUses()
    {
        // Arrange
        var status = new RetaliatorStatusModel(0, 3, 2, RetaliatorTargetTeam.CrewmateOnly, true);
        status.TargetPlayer(2);
        status.TargetPlayer(3);

        // Act
        status.ClearTargets();

        // Assert
        Assert.Empty(status.TargetedPlayerIds);
        Assert.False(status.IsTargeted(2));
        Assert.False(status.IsTargeted(3));
        Assert.Equal(1, status.RemainingAbilityUses);
        Assert.Equal(0, status.CurrentMeetingTargetCount);
    }

    [Fact]
    public void RetaliatorRole_ExiledAction_ClearsTargets()
    {
        // Arrange
        var role = CreateAndInitRole(1);
        role.TargetPlayer(2);
        var status = Assert.IsType<RetaliatorStatusModel>(role.Status);
        var rolePlayer = new Mock<PlayerControl>(IntPtr.Zero).Object;

        // Act
        role.ExiledAction(rolePlayer);

        // Assert
        Assert.Empty(status.TargetedPlayerIds);
        Assert.False(status.IsTargeted(2));
    }

    [Fact]
    public void RetaliatorRole_RolePlayerKilledAction_ClearsTargets()
    {
        // Arrange
        var role = CreateAndInitRole(1);
        role.TargetPlayer(2);
        var status = Assert.IsType<RetaliatorStatusModel>(role.Status);
        var rolePlayer = new Mock<PlayerControl>(IntPtr.Zero).Object;
        var killerPlayer = new Mock<PlayerControl>(IntPtr.Zero).Object;

        // Act
        role.RolePlayerKilledAction(rolePlayer, killerPlayer);

        // Assert
        Assert.Empty(status.TargetedPlayerIds);
        Assert.False(status.IsTargeted(2));
    }

    [Fact]
    public void RetaliatorRole_AllReset_ClearsTargets()
    {
        // Arrange
        var role = CreateAndInitRole(1);
        role.TargetPlayer(2);
        var status = Assert.IsType<RetaliatorStatusModel>(role.Status);
        var rolePlayer = new Mock<PlayerControl>(IntPtr.Zero).Object;

        // Act
        role.AllReset(rolePlayer);

        // Assert
        Assert.Empty(status.TargetedPlayerIds);
        Assert.False(status.IsTargeted(2));
    }

    [Fact]
    public void RetaliatorRole_DisplayInfo_MeetingUi_ButtonAction_AndReset_CoverRemainingBranches()
    {
        using var context = new RoleTestContext();
        context.AddCachedSprite(ExtremeRoles.Resources.ObjectPath.FencerCounter);
        var prevIdToByte = InnerNet.MockPlayerIdop_ImplicitHelper.Instance;
        var prevByteToId = InnerNet.MockPlayerIdop_ImplicitHelper2.Instance;
        var idValField = typeof(InnerNet.PlayerId).GetField("Value")!;
        Mock<InnerNet.MockPlayerIdop_ImplicitHelper> idToByte = new();
        idToByte.Setup(h => h.Invoke(It.IsAny<InnerNet.PlayerId>())).Returns((InnerNet.PlayerId id) => (byte)idValField.GetValue(id)!);
        InnerNet.MockPlayerIdop_ImplicitHelper.Instance = idToByte.Object;
        Mock<InnerNet.MockPlayerIdop_ImplicitHelper2> byteToId = new();
        byteToId.Setup(h => h.Invoke(It.IsAny<byte>())).Returns((byte v) =>
        {
            object boxed = default(InnerNet.PlayerId);
            idValField.SetValue(boxed, v);
            return (InnerNet.PlayerId)boxed;
        });
        InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = byteToId.Object;
        var prevTextColor = MockExtensionsToTextColorHelper.Instance;
        Mock<MockExtensionsToTextColorHelper> textColor = new();
        textColor.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
        MockExtensionsToTextColorHelper.Instance = textColor.Object;
        try
        {
            context.SetLobbyMode(false);
            var role = new RetaliatorRole();
            role.CreateRoleAllOption();
            context.SetOptionSelection(role.Loader, RetaliatorRole.RetaliatorOption.AwakeKillCount, 1);
            role.Initialize();
            ExtremeRoleManager.GameRole[1] = role;

            // Act - asleep display info
            string asleepName = role.GetColoredRoleName(false);
            string asleepDesc = role.GetFullDescription();
            string asleepImp = role.GetImportantText();
            string asleepIntro = role.GetIntroDescription();
            Color asleepColor = role.GetNameColor(false);
            Mock<PlayerVoteArea> area = new(IntPtr.Zero);
            area.SetupGet(a => a.PlayerId).Returns((byte)2);
            bool blockedAsleep = role.IsBlockMeetingButtonAbility(area.Object);

            // Act - awake & display info
            var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
            role.TryRolePlayerKillTo(context.LocalPlayerMock.Object, p2.Object);
            string awakeName = role.GetColoredRoleName(false);
            string awakeDesc = role.GetFullDescription();
            string awakeImp = role.GetImportantText();
            string awakeIntro = role.GetIntroDescription();
            Color awakeColor = role.GetNameColor(false);
            Color truthColor = role.GetNameColor(true);
            Mock<PlayerVoteArea> selfArea = new(IntPtr.Zero);
            selfArea.SetupGet(a => a.PlayerId).Returns((byte)1);
            bool blockedSelf = role.IsBlockMeetingButtonAbility(selfArea.Object);
            bool blockedTargetBefore = role.IsBlockMeetingButtonAbility(area.Object);
            context.ResetRpcBuffers();
            Action retaliate = role.CreateAbilityAction(area.Object);
            retaliate();
            bool blockedTargetAfter = role.IsBlockMeetingButtonAbility(area.Object);
            string tag = role.GetRolePlayerNameTag(new SpecialCrew(), 2);
            string noTag = role.GetRolePlayerNameTag(new SpecialCrew(), 3);
            var statusModel = Assert.IsType<RetaliatorStatusModel>(role.Status);
            Assert.True(statusModel.IsTargeted(2), $"targets=[{string.Join(',', statusModel.TargetedPlayerIds)}], areaId={area.Object.PlayerId}, uses={statusModel.RemainingAbilityUses}, meet={statusModel.CurrentMeetingTargetCount}");
            Assert.Contains("■", tag);
            Assert.Equal(string.Empty, noTag);

            // Act - Update with meeting HUD then without
            Mock<GameObject> go = new(IntPtr.Zero);
            go.Setup(g => g.SetActive(It.IsAny<bool>()));
            Mock<Transform> tf = new(IntPtr.Zero);
            tf.SetupProperty(t => t.position);
            tf.SetupProperty(t => t.localPosition);
            tf.SetupProperty(t => t.localScale);
            Mock<TMPro.TextMeshPro> text = new(IntPtr.Zero);
            text.SetupGet(t => t.gameObject).Returns(go.Object);
            text.SetupGet(t => t.transform).Returns(tf.Object);
            text.SetupProperty(t => t.alignment);
            text.SetupProperty(t => t.color);
            text.SetupProperty(t => t.text);
            Mock<TaskPanelBehaviour> panel = new(IntPtr.Zero);
            panel.SetupGet(p => p.taskText).Returns(text.Object);
            context.HudMock.SetupGet(h => h.TaskPanel).Returns(panel.Object);
            Mock<MeetingHud> meeting = new(IntPtr.Zero);
            meeting.SetupGet(m => m.transform).Returns(tf.Object);
            context.SetMeetingHud(meeting.Object);
            role.Update(context.LocalPlayerMock.Object);
            context.SetMeetingHud(null);
            role.Update(context.LocalPlayerMock.Object);

            // Act - ResetOnMeetingStart notifies target
            context.ResetRpcBuffers();
            role.ResetOnMeetingStart();
            role.ResetOnMeetingEnd(null);

            // Act - serializer
            var ser = new RetaliatorRole.RetaliatorTargetReportSerializer();
            ser.Serialize(null!);
            ser.Deserialize(null!);
            string serText = ser.ToString();

            // Assert
            Assert.Contains("Impostor", asleepName);
            Assert.NotEmpty(asleepDesc);
            Assert.NotEmpty(asleepImp);
            Assert.NotEmpty(asleepIntro);
            Assert.Equal(Palette.ImpostorRed, asleepColor);
            Assert.True(blockedAsleep);
            Assert.Contains("Retaliator", awakeName);
            Assert.Contains("Retaliator", awakeDesc);
            Assert.NotEmpty(awakeImp);
            Assert.NotEmpty(awakeIntro);
            Assert.Equal(truthColor, awakeColor);
            Assert.False(blockedTargetBefore);
            Assert.True(blockedTargetAfter);
            Assert.Equal(string.Empty, role.GetFakeOptionString());
            Assert.NotNull(role.AbilityImage);
            Assert.NotEmpty(serText);
            Assert.Equal(ExtremeRoles.Module.Interface.StringSerializerType.RetaliatorTargetNotification, ser.Type);
            Assert.True(blockedSelf);
        }
        finally
        {
            MockExtensionsToTextColorHelper.Instance = prevTextColor!;
            InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = prevByteToId!;
            InnerNet.MockPlayerIdop_ImplicitHelper.Instance = prevIdToByte!;
        }
    }
}
