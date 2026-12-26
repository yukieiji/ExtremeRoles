using System;
using System.Collections.Generic;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Impostor.Darkpointer;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class DarkpointerTests : IDisposable
{
	private sealed class MockUnityObjectFactory : IUnityObjectFactory
	{
		public List<GameObject> CreatedGameObjects { get; } = [];

		public GameObject CreateGameObject(string name)
		{
			Mock<GameObject> mockGo = new(IntPtr.Zero);
			Mock<Transform> mockTrans = new(IntPtr.Zero);
			Transform? parentTrans = null;
			mockTrans.Setup(t => t.SetParent(It.IsAny<Transform>())).Callback((Transform p) => parentTrans = p);
			mockTrans.SetupGet(t => t.position).Returns(() => parentTrans != null ? parentTrans.position : Vector3.zero);
			Mock<SpriteRenderer> mockSr = new(IntPtr.Zero);

			mockGo.SetupGet(g => g.transform).Returns(mockTrans.Object);
			mockGo.Setup(g => g.AddComponent<SpriteRenderer>()).Returns(mockSr.Object);
			mockGo.Setup(g => g.AddComponent(It.IsAny<Il2CppSystem.Type>())).Returns(mockSr.Object);

			this.CreatedGameObjects.Add(mockGo.Object);
			return mockGo.Object;
		}

		public Sprite LoadRoleSprite(ExtremeRoleId roleId) => new Mock<Sprite>(IntPtr.Zero).Object;
		public Sprite LoadRoleSprite(ExtremeRoleId roleId, string img) => new Mock<Sprite>(IntPtr.Zero).Object;
		public Material CreateSpriteMaterial() => new Mock<Material>(IntPtr.Zero).Object;
		public Vector3 CreateMapPos(Vector2 target, float offset = 1000.0f) => new Vector3(target.x, target.y, target.y / offset);
		public Mesh CreateMesh() => new Mock<Mesh>(IntPtr.Zero).Object;
	}

	private readonly RoleTestContext context;
	private readonly MockIntroCutsceneget_InstanceHelper? previousIntroHelper;
	private readonly MockVector2get_magnitudeHelper? previousVec2MagnitudeHelper;
	private readonly Mock<UseButton> mockUseButton;
	private readonly MockUnityObjectFactory mockFactory;
	private readonly ButtonLockSystem? reportLockSystem;

	public DarkpointerTests()
	{
		this.previousIntroHelper = MockIntroCutsceneget_InstanceHelper.Instance;
		this.previousVec2MagnitudeHelper = MockVector2get_magnitudeHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			Mock<MockVector2get_magnitudeHelper> magHelper = new();
			magHelper.Setup(h => h.Invoke(ref It.Ref<Vector2>.IsAny)).Returns((ref Vector2 v) => MathF.Sqrt((v.x * v.x) + (v.y * v.y)));
			MockVector2get_magnitudeHelper.Instance = magHelper.Object;

			this.context.EnsureShipState();
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Darkpointer);

			this.mockFactory = new MockUnityObjectFactory();
			this.reportLockSystem = ButtonLockSystem.CreateOrGetReportButtonLock();
			this.reportLockSystem.UnLock((int)ButtonLockSystem.ConditionId.Darkpointer);

			Mock<MockIntroCutsceneget_InstanceHelper> introHelper = new();
			introHelper.Setup(x => x.Invoke()).Returns((IntroCutscene)null!);
			MockIntroCutsceneget_InstanceHelper.Instance = introHelper.Object;

			this.mockUseButton = new Mock<UseButton>(IntPtr.Zero);
			this.mockUseButton.SetupGet(b => b.isActiveAndEnabled).Returns(false);
			this.mockUseButton.SetupGet(b => b.transform).Returns(this.context.KillButtonMock.Object.transform);
			this.context.HudMock.SetupGet(h => h.UseButton).Returns(this.mockUseButton.Object);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		this.reportLockSystem?.UnLock((int)ButtonLockSystem.ConditionId.Darkpointer);
		MockVector2get_magnitudeHelper.Instance = this.previousVec2MagnitudeHelper!;
		MockIntroCutsceneget_InstanceHelper.Instance = this.previousIntroHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndInitialize_RegistersDarknessSystemWithConfiguredRange()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Darkpointer);
		DarkpointerRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, DarkpointerRole.Option.Range, 2);

		// Act
		role.Initialize();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(2.0f, role.Loader.GetValue<DarkpointerRole.Option, float>(DarkpointerRole.Option.Range), 2);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<DarkpointerDarknessSystem>(
			ExtremeSystemType.DarkpointerDarkness, out _));
	}

	[Fact]
	public void DarkpointerDarknessSystem_IsPlayerInDarkness_WhenInsideRange_ReturnsTrue()
	{
		// Arrange
		DarkpointerDarknessSystem system = registerDarknessSystem(2.5f);
		system.PlaceDarkness(1);

		// Act
		bool inDarkness = system.IsPlayerInDarkness(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(inDarkness);
	}

	[Fact]
	public void DarkpointerDarknessSystem_IsPlayerInDarkness_WhenOutsideRange_ReturnsFalse()
	{
		// Arrange
		DarkpointerDarknessSystem system = registerDarknessSystem(2.5f);
		system.PlaceDarkness(1);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(50f, 50f));

		// Act
		bool inDarkness = system.IsPlayerInDarkness(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(inDarkness);
	}

	[Fact]
	public void DarkpointerDarknessSystem_Deteriorate_WhenLocalPlayerInDarkness_LocksReportButton()
	{
		// Arrange
		DarkpointerDarknessSystem system = registerDarknessSystem(2.5f);
		system.PlaceDarkness(1);

		// Act
		system.Deteriorate(1f);

		// Assert
		Assert.True(ButtonLockSystem.IsReportButtonLock());
	}

	[Fact]
	public void DarkpointerDarknessSystem_RemoveDarknessAndDeteriorate_UnlocksReportButton()
	{
		// Arrange
		DarkpointerDarknessSystem system = registerDarknessSystem(2.5f);
		system.PlaceDarkness(1);
		system.Deteriorate(1f);

		// Act
		system.RemoveDarkness(1);
		system.Deteriorate(1f);

		// Assert
		Assert.False(system.IsPlayerInDarkness(this.context.LocalPlayerMock.Object));
		Assert.False(ButtonLockSystem.IsReportButtonLock());
	}

	[Fact]
	public void DarkpointerDarknessSystem_ResetOnMeetingStart_ClearsCirclesAndUnlocksReport()
	{
		// Arrange
		DarkpointerDarknessSystem system = registerDarknessSystem(2.5f);
		system.PlaceDarkness(1);
		system.Deteriorate(1f);

		// Act
		system.Reset(ResetTiming.MeetingStart);

		// Assert
		Assert.False(system.IsPlayerInDarkness(this.context.LocalPlayerMock.Object));
		Assert.False(ButtonLockSystem.IsReportButtonLock());
	}

	[Fact]
	public void DarkpointerDarknessSystem_PlaceDarkness_ForLocalPlayer_CreatesCircle()
	{
		// Arrange
		MockUnityObjectFactory localFactory = new();
		DarkpointerDarknessSystem system = new(2.5f, localFactory);

		// Act
		system.PlaceDarkness(1);

		// Assert
		Assert.Single(localFactory.CreatedGameObjects);
		Assert.True(system.IsPlayerInDarkness(this.context.LocalPlayerMock.Object));
	}

	[Fact]
	public void DarkpointerDarknessSystem_PlaceDarkness_ForOtherPlayer_CreatesCircle()
	{
		// Arrange
		var (otherPlayer, _) = RoleTestContext.CreatePlayerMock(2, "Other", new Vector3(30f, 30f, 0f), false, false);
		PlayerCache.AddPlayerControl(otherPlayer.Object);
		MockUnityObjectFactory localFactory = new();
		DarkpointerDarknessSystem system = new(2.5f, localFactory);

		// Act
		system.PlaceDarkness(2);

		// Assert
		Assert.Single(localFactory.CreatedGameObjects);
		Assert.False(system.IsPlayerInDarkness(this.context.LocalPlayerMock.Object));
	}

	[Fact]
	public void DarkpointerRole_CreateAbility_CreatesButtonAndCheckReturnsTrue()
	{
		// Arrange
		DarkpointerDarknessSystem system = registerDarknessSystem(2.5f);
		DarkpointerRole role = initializeRole(1);
		_ = system;

		// Act
		role.CreateAbility();
		bool check = role.IsAbilityCheck();

		// Assert
		Assert.NotNull(role.Button);
		Assert.True(check);
	}

	[Fact]
	public void DarkpointerRole_UseAbility_PlacesDarknessAndSendsPlaceRpc()
	{
		// Arrange
		DarkpointerDarknessSystem system = registerDarknessSystem(2.5f);
		DarkpointerRole role = initializeRole(1);
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		byte[] expectedBytes =
		[
			(byte)ExtremeSystemType.DarkpointerDarkness,
			(byte)DarkpointerDarknessSystem.Ops.PlaceDarkness,
			(byte)1,
		];
		Assert.True(used);
		Assert.True(system.IsPlayerInDarkness(this.context.LocalPlayerMock.Object));
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.LastSentSystemBytes);
	}

	[Fact]
	public void DarkpointerRole_CleanUp_RemovesDarknessAndSendsRemoveRpc()
	{
		// Arrange
		DarkpointerDarknessSystem system = registerDarknessSystem(2.5f);
		DarkpointerRole role = initializeRole(1);
		role.UseAbility();
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		byte[] expectedBytes =
		[
			(byte)ExtremeSystemType.DarkpointerDarkness,
			(byte)DarkpointerDarknessSystem.Ops.RemoveDarkness,
			(byte)1,
		];
		Assert.False(system.IsPlayerInDarkness(this.context.LocalPlayerMock.Object));
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.LastSentSystemBytes);
	}

	[Fact]
	public void DarkpointerRole_RolePlayerKilledAction_RemovesDarknessForLocalPlayer()
	{
		// Arrange
		DarkpointerDarknessSystem system = registerDarknessSystem(2.5f);
		DarkpointerRole role = initializeRole(1);
		role.UseAbility();

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(system.IsPlayerInDarkness(this.context.LocalPlayerMock.Object));
	}

	[Fact]
	public void DarkpointerRole_AllReset_RemovesDarknessForLocalPlayer()
	{
		// Arrange
		DarkpointerDarknessSystem system = registerDarknessSystem(2.5f);
		DarkpointerRole role = initializeRole(1);
		role.UseAbility();

		// Act
		role.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(system.IsPlayerInDarkness(this.context.LocalPlayerMock.Object));
	}

	[Theory]
	[InlineData(false, true, false, true)]
	[InlineData(false, false, true, true)]
	[InlineData(false, false, false, false)]
	[InlineData(true, true, false, false)]
	[InlineData(true, false, true, false)]
	public void IsAbilityUse_ReturnsExpectedResult(
		bool isDead,
		bool canMove,
		bool inVent,
		bool expected)
	{
		// Arrange
		this.context.LocalPlayerInfoMock.SetupGet(d => d.IsDead).Returns(isDead);
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(canMove);
		this.context.LocalPlayerMock.SetupGet(p => p.inVent).Returns(inVent);
		DarkpointerRole role = initializeRole(1);

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData(false, true, false, true)]
	[InlineData(false, false, true, true)]
	[InlineData(false, false, false, false)]
	[InlineData(true, false, true, false)]
	[InlineData(true, true, false, false)]
	public void DarkpointerButtonActivator_IsActive_ReturnsExpectedResult(
		bool isDead,
		bool useButtonActive,
		bool inVent,
		bool expected)
	{
		// Arrange
		this.context.LocalPlayerInfoMock.SetupGet(d => d.IsDead).Returns(isDead);
		this.context.LocalPlayerMock.SetupGet(p => p.IsKillTimerEnabled).Returns(false);
		this.context.LocalPlayerMock.SetupGet(p => p.ForceKillTimerContinue).Returns(false);
		this.context.LocalPlayerMock.SetupGet(p => p.inVent).Returns(inVent);
		this.mockUseButton.SetupGet(b => b.isActiveAndEnabled).Returns(useButtonActive);
		DarkpointerRole.DarkpointerButtonActivator activator = new();

		// Act
		bool result = activator.IsActive();

		// Assert
		Assert.Equal(expected, result);
	}

	[Fact]
	public void DarkpointerButtonActivator_IsActive_WhenInVentAndMeetingOpen_ReturnsFalse()
	{
		// Arrange
		Mock<MeetingHud> mockMeeting = new(IntPtr.Zero);
		FieldInfo? cachedPtrField = typeof(UnityEngine.Object).GetField("m_CachedPtr", BindingFlags.NonPublic | BindingFlags.Instance);
		cachedPtrField?.SetValue(mockMeeting.Object, (IntPtr)3);
		this.context.SetMeetingHud(mockMeeting.Object);

		this.context.LocalPlayerInfoMock.SetupGet(d => d.IsDead).Returns(false);
		this.context.LocalPlayerMock.SetupGet(p => p.IsKillTimerEnabled).Returns(false);
		this.context.LocalPlayerMock.SetupGet(p => p.ForceKillTimerContinue).Returns(false);
		this.context.LocalPlayerMock.SetupGet(p => p.inVent).Returns(true);
		this.mockUseButton.SetupGet(b => b.isActiveAndEnabled).Returns(false);
		DarkpointerRole.DarkpointerButtonActivator activator = new();

		// Act
		bool result = activator.IsActive();

		// Assert
		Assert.False(result);
	}

	private DarkpointerDarknessSystem registerDarknessSystem(float range)
	{
		DarkpointerDarknessSystem system = new(range, this.mockFactory);
		ExtremeSystemTypeManager.Instance.TryAdd(ExtremeSystemType.DarkpointerDarkness, system);
		system.Reset(ResetTiming.MeetingStart);
		return system;
	}

	private static DarkpointerRole initializeRole(byte playerId)
	{
		DarkpointerRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[playerId] = role;
		return role;
	}
}
