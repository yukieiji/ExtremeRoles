using System;

using AmongUs.GameOptions;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomMonoBehaviour;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Neutral.IronMate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class IronMateTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjectsHelper;

	public IronMateTests()
	{
		this.previousFindObjectsHelper = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			this.context.AddCachedAudio(Sound.Type.GuardianAngleGuard);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjectsHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.IronMate);
		IronMateRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1, role.Loader.GetValue<IronMateRole.Option, int>(IronMateRole.Option.BlockNum));
		Assert.False(role.IsAwake);
		Assert.Equal(RoleTypes.Crewmate, role.NoneAwakeRole);
	}

	[Fact]
	public void RoleSpecificInit_InitializesStatusSystemAndAbilityHandler()
	{
		// Arrange
		IronMateRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, IronMateRole.Option.BlockNum, 3);

		// Act
		role.Initialize();

		// Assert
		IronMateStatusModel status = Assert.IsType<IronMateStatusModel>(role.Status);
		Assert.False(status.CanReport);
		Assert.Equal(3, status.BlockNum);
		Assert.IsType<IronMateAbilityHandler>(role.AbilityClass);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<IronMateGurdSystem>(ExtremeSystemType.IronMateGuard, out _));
	}

	[Fact]
	public void AbilityHandler_TryKilledFrom_WhenShieldRemaining_BlocksKillAndSetsTimer()
	{
		// Arrange
		IronMateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		IronMateAbilityHandler handler = Assert.IsType<IronMateAbilityHandler>(role.AbilityClass);
		var (target, _) = RoleTestContext.CreatePlayerMock(2, "Iron", Vector3.zero, false, false);
		this.context.LocalPlayerMock.Setup(p => p.SetKillTimer(It.IsAny<float>()));
		this.context.ResetRpcBuffers();

		// Act
		bool killAllowed = handler.TryKilledFrom(target.Object, this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(killAllowed);
		this.context.LocalPlayerMock.Verify(p => p.SetKillTimer(10.0f), Times.Once);
	}

	[Fact]
	public void AbilityHandler_TryKilledFrom_WhenShieldExhausted_AllowsKill()
	{
		// Arrange
		IronMateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		IronMateAbilityHandler handler = Assert.IsType<IronMateAbilityHandler>(role.AbilityClass);
		var (target, _) = RoleTestContext.CreatePlayerMock(2, "Iron", Vector3.zero, false, false);
		ExtremeSystemTypeManager.Instance.TryGet<IronMateGurdSystem>(ExtremeSystemType.IronMateGuard, out var sys);
		Assert.NotNull(sys);
		sys.SetUp(2, 0);

		// Act
		bool killAllowed = handler.TryKilledFrom(target.Object, this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(killAllowed);
	}

	[Theory]
	[InlineData(GameOverReason.CrewmatesByVote, true)]
	[InlineData(GameOverReason.CrewmatesByTask, true)]
	[InlineData(GameOverReason.CrewmateDisconnect, true)]
	[InlineData(GameOverReason.ImpostorsByKill, false)]
	public void ModifiedWinPlayer_AddsOnlyOnCrewmateWinReasons(GameOverReason reason, bool expected)
	{
		// Arrange
		IronMateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		WinnerContainer winners = new();

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, reason, in winners);

		// Assert
		Assert.Equal(expected, winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	[Fact]
	public void GetDisplayInfo_DisguisesAsCrewmateWhenNotTruthColor()
	{
		// Arrange
		IronMateRole role = new();

		// Act
		string disguised = role.GetColoredRoleName(false);
		string desc = role.GetFullDescription();
		string important = role.GetImportantText();
		string intro = role.GetIntroDescription();
		string fakeOpt = role.GetFakeOptionString();
		Color disguisedColor = role.GetNameColor(false);

		// Assert
		Assert.Contains("Crewmate", disguised);
		Assert.Contains("Crewmate", desc);
		Assert.Contains("Crewmate", important);
		Assert.Contains("CrewBlurb", intro);
		Assert.Equal(string.Empty, fakeOpt);
		Assert.Equal(Palette.White, disguisedColor);
	}

	[Fact]
	public void GetDisplayInfo_ShowsTruthNameAndColorWhenRequested()
	{
		// Arrange
		IronMateRole role = new();

		// Act
		string truth = role.GetColoredRoleName(true);
		Color truthColor = role.GetNameColor(true);

		// Assert
		Assert.Contains("IronMate", truth);
		Assert.Equal(ColorPalette.IronMateAluminium, truthColor);
	}

	[Fact]
	public void HookMurderPlayer_WhenTargetAlive_LeavesDeadBodyColliderEnabled()
	{
		// Arrange
		IronMateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (aliveTarget, _) = RoleTestContext.CreatePlayerMock(2, "Alive", Vector3.zero, false, false);
		var (_, colliderMock) = setSingleDeadBody(2);

		// Act
		role.HookMurderPlayer(this.context.LocalPlayerMock.Object, aliveTarget.Object);

		// Assert
		Assert.True(colliderMock.Object.enabled);
	}

	[Fact]
	public void HookMurderPlayer_WhenTargetDisconnected_LeavesDeadBodyColliderEnabled()
	{
		// Arrange
		IronMateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (discTarget, _) = RoleTestContext.CreatePlayerMock(3, "Disc", Vector3.zero, true, true);
		var (_, colliderMock) = setSingleDeadBody(3);

		// Act
		role.HookMurderPlayer(this.context.LocalPlayerMock.Object, discTarget.Object);

		// Assert
		Assert.True(colliderMock.Object.enabled);
	}

	[Fact]
	public void HookMurderPlayer_WhenTargetDead_DisablesDeadBodyCollider()
	{
		// Arrange
		IronMateRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, IronMateRole.Option.PlayerShowTime, 0);
		role.Initialize();
		var (deadTarget, _) = RoleTestContext.CreatePlayerMock(4, "Dead", Vector3.zero, true, false);
		var (bodyMock, colliderMock) = setSingleDeadBody(4);
		bodyMock.SetupGet(b => b.bodyRenderers).Returns(new Il2CppReferenceArray<SpriteRenderer>(0));
		Mock<GameObject> goMock = Mock.Get(bodyMock.Object.gameObject);
		goMock.Setup(g => g.GetComponent<DeadBody>()).Returns(bodyMock.Object);
		System.Reflection.MethodInfo getGo = typeof(Component).GetProperty(nameof(Component.gameObject))!.GetGetMethod()!;
		using MonoMod.RuntimeDetour.Hook goHook = new(
			getGo,
			new GetGameObjectHook((orig, self) => self is IronMateDeadBody ? goMock.Object : orig(self)));

		// Act
		role.HookMurderPlayer(this.context.LocalPlayerMock.Object, deadTarget.Object);

		// Assert
		Assert.False(colliderMock.Object.enabled);
	}

	private delegate GameObject GetGameObjectOrig(Component self);
	private delegate GameObject GetGameObjectHook(GetGameObjectOrig orig, Component self);

	private static (Mock<DeadBody> bodyMock, Mock<Collider2D> colliderMock) setSingleDeadBody(byte parentId)
	{
		Mock<GameObject> goMock = new(IntPtr.Zero);
		IronMateDeadBody ironDeadBody = new(IntPtr.Zero);
		goMock.Setup(g => g.AddComponent<IronMateDeadBody>()).Returns(ironDeadBody);
		Mock<Collider2D> colliderMock = new(IntPtr.Zero);
		colliderMock.SetupProperty(c => c.enabled, true);
		Mock<DeadBody> bodyMock = new(IntPtr.Zero);
		bodyMock.SetupGet(b => b.ParentId).Returns(parentId);
		bodyMock.SetupGet(b => b.gameObject).Returns(goMock.Object);
		bodyMock.SetupGet(b => b.myCollider).Returns(colliderMock.Object);

		Mock<MockObjectFindObjectsOfTypeHelper3> helper = new();
		helper.Setup(h => h.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>([bodyMock.Object]));
		MockObjectFindObjectsOfTypeHelper3.Instance = helper.Object;
		return (bodyMock, colliderMock);
	}
}
