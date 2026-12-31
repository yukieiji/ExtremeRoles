using System;

using AmongUs.GameOptions;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Core.Abstract;
using ExtremeRoles.Module.CustomOption.Factory;
using ExtremeRoles.Patches.Player;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Extension.State;
using ExtremeRoles.Roles.API.Interface.Status;

#nullable enable

namespace ExtremeRoles.UnitTest.Patches.Player;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class PlayerControlSetKillTimerPatchBodyTests : IDisposable
{
	private sealed class DummyKillTimerRole : SingleRoleBase
	{
		public override IStatusModel? Status { get; }

		public DummyKillTimerRole(
			RoleCore core,
			bool hasOtherKillCool,
			float killCoolTime,
			IStatusModel? status)
			: base(new RoleArgs(core, RoleProp.None))
		{
			this.HasOtherKillCool = hasOtherKillCool;
			this.KillCoolTime = killCoolTime;
			this.Status = status;
		}

		protected override void CreateSpecificOption(AutoParentSetOptionCategoryFactory factory)
		{
		}

		protected override void RoleSpecificInit()
		{
		}

		public override string GetRolePlayerNameTag(SingleRoleBase targetRole, byte targetPlayerId)
		{
			return string.Empty;
		}

		public override Color GetTargetRoleSeeColor(SingleRoleBase targetRole, byte targetPlayerId)
		{
			return Color.white;
		}
	}

	private readonly MockGameOptionsManagerget_InstanceHelper? previousOptionsManagerHelper;
	private readonly MockMathfClampHelper? previousClampHelper;

	public PlayerControlSetKillTimerPatchBodyTests()
	{
		this.previousOptionsManagerHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.previousClampHelper = MockMathfClampHelper.Instance;
		RoleState.Reset();
		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupMathfHelpers();
	}

	public void Dispose()
	{
		RoleState.Reset();
		MockGameOptionsManagerget_InstanceHelper.Instance = this.previousOptionsManagerHelper!;
		MockMathfClampHelper.Instance = this.previousClampHelper!;
	}

	private static void setupDefaultKillCool(float defaultKillCool)
	{
		var mockGameOptions = new Mock<IGameOptions>(IntPtr.Zero);
		mockGameOptions
			.Setup(o => o.GetFloat(FloatOptionNames.KillCooldown))
			.Returns(defaultKillCool);

		var mockGameOptionsManager = new Mock<GameOptionsManager>(IntPtr.Zero);
		mockGameOptionsManager
			.SetupGet(m => m.CurrentGameOptions)
			.Returns(mockGameOptions.Object);

		var mockOptionsMgrHelper = new Mock<MockGameOptionsManagerget_InstanceHelper>();
		mockOptionsMgrHelper
			.Setup(h => h.Invoke())
			.Returns(mockGameOptionsManager.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = mockOptionsMgrHelper.Object;
	}

	private static Mock<KillButton> setupKillButtonMock()
	{
		var mockKillButton = new Mock<KillButton>(IntPtr.Zero);
		var mockHudManager = MockSetupHelper.SetupDestroyableSingletonMock<HudManager>();
		mockHudManager.SetupGet(h => h.KillButton).Returns(mockKillButton.Object);
		return mockKillButton;
	}

	private static Mock<PlayerControl> createPlayerMock(byte playerId)
	{
		var mockPlayer = new Mock<PlayerControl>(IntPtr.Zero);
		mockPlayer.SetupGet(p => p.PlayerId).Returns(playerId);
		mockPlayer.SetupProperty(p => p.killTimer);
		return mockPlayer;
	}

	private static PlayerControlSetKillTimerPatchBody createPatchBodyWithRole(
		byte playerId,
		SingleRoleBase? role,
		bool isRoleSetUpEnd,
		bool hasContext,
		bool hasRole)
	{
		var mockProgress = new Mock<IGameProgress>();
		mockProgress.SetupGet(p => p.IsRoleSetUpEnd).Returns(isRoleSetUpEnd);

		var mockRoleContainer = new Mock<INomalGameRoleContainer>();
		SingleRoleBase? outRole = role;
		mockRoleContainer
			.Setup(r => r.TryGetRole(playerId, out outRole))
			.Returns(hasRole);

		var mockContext = new Mock<IGameContext>();
		mockContext.SetupGet(c => c.Roles).Returns(mockRoleContainer.Object);

		var mockRuntime = new Mock<IGameRuntime>();
		IGameContext? ctx = hasContext ? mockContext.Object : null;
		mockRuntime
			.Setup(r => r.TryGetGameContext(out ctx))
			.Returns(hasContext);

		return new PlayerControlSetKillTimerPatchBody(mockProgress.Object, mockRuntime.Object);
	}

	[Fact]
	public void Prefix_WhenRoleSetUpNotEnd_ReturnsTrue()
	{
		// Arrange
		byte playerId = 1;
		var mockPlayer = createPlayerMock(playerId);
		var patchBody = createPatchBodyWithRole(
			playerId: playerId,
			role: null,
			isRoleSetUpEnd: false,
			hasContext: true,
			hasRole: false);

		// Act
		bool result = patchBody.Prefix(mockPlayer.Object, 10f);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void Prefix_WhenGameContextNotAvailable_ReturnsTrue()
	{
		// Arrange
		byte playerId = 1;
		var mockPlayer = createPlayerMock(playerId);
		var patchBody = createPatchBodyWithRole(
			playerId: playerId,
			role: null,
			isRoleSetUpEnd: true,
			hasContext: false,
			hasRole: false);

		// Act
		bool result = patchBody.Prefix(mockPlayer.Object, 10f);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void Prefix_WhenRoleNotFound_ReturnsTrue()
	{
		// Arrange
		byte playerId = 1;
		var mockPlayer = createPlayerMock(playerId);
		var patchBody = createPatchBodyWithRole(
			playerId: playerId,
			role: null,
			isRoleSetUpEnd: true,
			hasContext: true,
			hasRole: false);

		// Act
		bool result = patchBody.Prefix(mockPlayer.Object, 10f);

		// Assert
		Assert.True(result);
	}

	[Theory]
	[InlineData(0f)]
	[InlineData(-5f)]
	public void Prefix_WhenDefaultKillCoolIsNonPositive_ReturnsFalseAndDoesNotSetCoolDown(
		float defaultKillCool)
	{
		// Arrange
		byte playerId = 1;
		setupDefaultKillCool(defaultKillCool);
		var mockKillButton = setupKillButtonMock();
		var mockPlayer = createPlayerMock(playerId);
		var role = new DummyKillTimerRole(
			RoleCore.BuildImpostor(ExtremeRoleId.Assassin),
			hasOtherKillCool: false,
			killCoolTime: 15f,
			status: null);
		var patchBody = createPatchBodyWithRole(
			playerId: playerId,
			role: role,
			isRoleSetUpEnd: true,
			hasContext: true,
			hasRole: true);

		// Act
		bool result = patchBody.Prefix(mockPlayer.Object, 10f);

		// Assert
		Assert.False(result);
		mockKillButton.Verify(
			k => k.SetCoolDown(It.IsAny<float>(), It.IsAny<float>()),
			Times.Never);
	}

	[Fact]
	public void Prefix_WhenNoCustomKillCoolAndNoOffset_ClampsToDefaultKillCool()
	{
		// Arrange
		byte playerId = 1;
		setupDefaultKillCool(25f);
		var mockKillButton = setupKillButtonMock();
		var mockPlayer = createPlayerMock(playerId);
		var role = new DummyKillTimerRole(
			RoleCore.BuildImpostor(ExtremeRoleId.Assassin),
			hasOtherKillCool: false,
			killCoolTime: 10f,
			status: null);
		var patchBody = createPatchBodyWithRole(
			playerId: playerId,
			role: role,
			isRoleSetUpEnd: true,
			hasContext: true,
			hasRole: true);

		// Act
		bool result = patchBody.Prefix(mockPlayer.Object, 12.5f);

		// Assert
		Assert.False(result);
		Assert.Equal(12.5f, mockPlayer.Object.killTimer);
		mockKillButton.Verify(k => k.SetCoolDown(12.5f, 25f), Times.Once);
	}

	[Fact]
	public void Prefix_WhenCustomKillCoolIsSet_UsesCustomMaxTime()
	{
		// Arrange
		byte playerId = 1;
		setupDefaultKillCool(25f);
		var mockKillButton = setupKillButtonMock();
		var mockPlayer = createPlayerMock(playerId);
		var role = new DummyKillTimerRole(
			RoleCore.BuildImpostor(ExtremeRoleId.Assassin),
			hasOtherKillCool: true,
			killCoolTime: 15f,
			status: null);
		var patchBody = createPatchBodyWithRole(
			playerId: playerId,
			role: role,
			isRoleSetUpEnd: true,
			hasContext: true,
			hasRole: true);

		// Act
		bool result = patchBody.Prefix(mockPlayer.Object, 20f);

		// Assert
		Assert.False(result);
		Assert.Equal(15f, mockPlayer.Object.killTimer);
		mockKillButton.Verify(k => k.SetCoolDown(15f, 15f), Times.Once);
	}

	[Theory]
	[InlineData(10f, 5f, 20f, 15f)]
	[InlineData(22f, 5f, 20f, 25f)]
	[InlineData(2f, -5f, 20f, 0f)]
	[InlineData(30f, -5f, 20f, 15f)]
	public void Prefix_WhenRoleHasKillCoolOffset_ClampsWithOffsetAndPassesMaxTime(
		float inputTime,
		float offset,
		float customKillCool,
		float expectedTimer)
	{
		// Arrange
		byte playerId = 1;
		setupDefaultKillCool(30f);
		var mockKillButton = setupKillButtonMock();
		var mockPlayer = createPlayerMock(playerId);

		var mockStatus = new Mock<IStatusModel>();
		var mockOffset = mockStatus.As<IKillCoolOffset>();
		mockOffset.SetupGet(s => s.Offset).Returns(offset);

		var role = new DummyKillTimerRole(
			RoleCore.BuildImpostor(ExtremeRoleId.Assassin),
			hasOtherKillCool: true,
			killCoolTime: customKillCool,
			status: mockStatus.Object);
		var patchBody = createPatchBodyWithRole(
			playerId: playerId,
			role: role,
			isRoleSetUpEnd: true,
			hasContext: true,
			hasRole: true);

		// Act
		bool result = patchBody.Prefix(mockPlayer.Object, inputTime);

		// Assert
		Assert.False(result);
		Assert.Equal(expectedTimer, mockPlayer.Object.killTimer);
		mockKillButton.Verify(k => k.SetCoolDown(expectedTimer, customKillCool), Times.Once);
	}
}
