using System;
using System.Reflection;

using AmongUs.GameOptions;
using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.Event;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Combination.Avalon;
using ExtremeRoles.Roles.Combination.Guesser;
using ExtremeRoles.Roles.Solo;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Impostor.Darkpointer;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ImitaterTests : IDisposable
{
	private static readonly FieldInfo eventManagerInstanceField = typeof(EventManager)
		.GetField("instance", BindingFlags.NonPublic | BindingFlags.Static)!;

	private readonly RoleTestContext context;
	private readonly MockDestroyableSingletonget_InstanceHelper<RoleManager>? previousRoleManagerHelper;
	private readonly Il2CppSystem.MockObjectop_ImplicitHelper6? previousObjectImplicitIntHelper;
	private readonly object? previousEventManager;

	public ImitaterTests()
	{
		this.previousRoleManagerHelper = MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance;
		this.previousObjectImplicitIntHelper = Il2CppSystem.MockObjectop_ImplicitHelper6.Instance;
		this.previousEventManager = eventManagerInstanceField.GetValue(null);
		this.context = new RoleTestContext();
		try
		{
			MockSetupHelper.SetupPaletteHelpers();
			this.context.EnsureShipState();
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Imitater);

			Mock<RoleManager> roleMgr = new(IntPtr.Zero);
			Mock<MockDestroyableSingletonget_InstanceHelper<RoleManager>> roleMgrHelper = new();
			roleMgrHelper.Setup(h => h.Invoke()).Returns(roleMgr.Object);
			MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = roleMgrHelper.Object;

			Mock<Il2CppSystem.MockObjectop_ImplicitHelper6> mockObjectImplicitInt = new();
			mockObjectImplicitInt
				.Setup(x => x.Invoke(It.IsAny<int>()))
				.Returns(new Mock<Il2CppSystem.Object>(IntPtr.Zero).Object);
			Il2CppSystem.MockObjectop_ImplicitHelper6.Instance = mockObjectImplicitInt.Object;

			ExtremeRoleManager.CreateNormalRoleOptions();
			ExtremeRoleManager.CreateCombinationRoleOptions();
			eventManagerInstanceField.SetValue(null, new EventManager());

			Mock<ShipStatus> mockShipStatus = new(IntPtr.Zero);
			var emptyTasks = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<NormalPlayerTask>(0);
			mockShipStatus.SetupGet(s => s.CommonTasks).Returns(emptyTasks);
			mockShipStatus.SetupGet(s => s.LongTasks).Returns(emptyTasks);
			mockShipStatus.SetupGet(s => s.ShortTasks).Returns(emptyTasks);
			this.context.SetShipStatus(mockShipStatus.Object);

			attachDummyPhysics(this.context.LocalPlayerMock);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		eventManagerInstanceField.SetValue(null, this.previousEventManager);
		Il2CppSystem.MockObjectop_ImplicitHelper6.Instance = this.previousObjectImplicitIntHelper!;
		MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = this.previousRoleManagerHelper!;
		this.context.Dispose();
	}

	private static void initializeRole(SingleRoleBase role, byte playerId)
	{
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[playerId] = role;
	}

	private static void attachDummyPhysics(Mock<PlayerControl> playerMock)
	{
		Mock<PlayerPhysics> physicsMock = new(IntPtr.Zero);
		Mock<PlayerAnimations> animMock = new(IntPtr.Zero);
		animMock.Setup(a => a.IsPlayingAnyLadderAnimation()).Returns(false);
		animMock.Setup(a => a.IsPlayingEnterVentAnimation()).Returns(false);
		physicsMock.SetupGet(p => p.Animations).Returns(animMock.Object);
		playerMock.SetupGet(p => p.MyPhysics).Returns(physicsMock.Object);
	}

	private sealed class UnknownTestRole : SingleRoleBase
	{
		public UnknownTestRole() : base(
			RoleArgs.BuildCrewmate(ExtremeRoleId.Null, ColorPalette.NeutralColor))
		{
		}

		protected override void CreateSpecificOption(ExtremeRoles.Module.CustomOption.Factory.AutoParentSetOptionCategoryFactory factory)
		{
		}

		protected override void RoleSpecificInit()
		{
		}
	}

	[Fact]
	public void TryKilledFrom_WhenAttackerValid_BlocksKillAndSendsReplaceRoleRpc()
	{
		// Arrange
		Imitater role = new();
		initializeRole(role, 1);
		role.CreateAbility();
		SpecialImpostor attackerRole = new();
		initializeRole(attackerRole, 2);
		var (attacker, _) = RoleTestContext.CreatePlayerMock(2, "Attacker", Vector3.zero, false, false);
		ImitaterAbilityHandler handler = (ImitaterAbilityHandler)role.AbilityClass!;
		this.context.ResetRpcBuffers();

		// Act
		bool result = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, attacker.Object);

		// Assert
		Assert.False(result);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Contains((byte)1, this.context.WrittenBytes);
		Assert.Contains((byte)2, this.context.WrittenBytes);
		Assert.Contains((byte)ExtremeRoleManager.ReplaceOperation.ImitaterInherit, this.context.WrittenBytes);
	}

	[Fact]
	public void TryKilledFrom_WhenAttackerIsLocalPlayer_SetsKillTimerToTen()
	{
		// Arrange
		Imitater role = new();
		initializeRole(role, 2);
		role.CreateAbility();
		SpecialImpostor attackerRole = new();
		initializeRole(attackerRole, 1);
		var (imitaterPc, _) = RoleTestContext.CreatePlayerMock(2, "Imitater", Vector3.zero, false, false);
		this.context.LocalPlayerMock.Setup(p => p.SetKillTimer(It.IsAny<float>()));
		ImitaterAbilityHandler handler = (ImitaterAbilityHandler)role.AbilityClass!;
		this.context.ResetRpcBuffers();

		// Act
		bool result = handler.TryKilledFrom(imitaterPc.Object, this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(result);
		this.context.LocalPlayerMock.Verify(p => p.SetKillTimer(10.0f), Times.Once);
		Assert.Equal(1, this.context.StartRpcCallCount);
	}

	[Fact]
	public void TryKilledFrom_WhenAttackerNull_ReturnsTrueWithoutRpc()
	{
		// Arrange
		Imitater role = new();
		initializeRole(role, 1);
		role.CreateAbility();
		ImitaterAbilityHandler handler = (ImitaterAbilityHandler)role.AbilityClass!;
		this.context.ResetRpcBuffers();

		// Act
		bool result = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, null!);

		// Assert
		Assert.True(result);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void TryKilledFrom_WhenAttackerRoleNotExtractable_ReturnsTrueWithoutRpc()
	{
		// Arrange
		Imitater role = new();
		initializeRole(role, 1);
		role.CreateAbility();
		ExtremeRoleManager.GameRole[3] = new UnknownTestRole();
		var (attacker, _) = RoleTestContext.CreatePlayerMock(3, "Unk", Vector3.zero, false, false);
		ImitaterAbilityHandler handler = (ImitaterAbilityHandler)role.AbilityClass!;
		this.context.ResetRpcBuffers();

		// Act
		bool result = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, attacker.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void TryGetExtractInheritedRole_WhenTargetIsSheriff_ReturnsTrue()
	{
		// Arrange
		Sheriff sheriff = new();

		// Act
		bool result = Imitater.TryGetExtractInheritedRole(sheriff, out SingleRoleBase? extracted);

		// Assert
		Assert.True(result);
		Assert.NotNull(extracted);
	}

	[Fact]
	public void TryGetExtractInheritedRole_WhenTargetIsVanillaCrewmate_ReturnsTrue()
	{
		// Arrange
		VanillaRoleWrapper vanilla = new(RoleTypes.Crewmate);

		// Act
		bool result = Imitater.TryGetExtractInheritedRole(vanilla, out SingleRoleBase? extracted);

		// Assert
		Assert.True(result);
		Assert.NotNull(extracted);
	}

	[Fact]
	public void CheckAbility_WhenNoTargetSet_ReturnsFalse()
	{
		// Arrange
		Imitater role = new();
		initializeRole(role, 1);
		role.CreateAbility();

		// Act
		bool canUse = role.CheckAbility();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void TryGetExtractInheritedRole_WhenTargetIsEvilGuesserWithDarkpointer_ReturnsImpostorGuesser()
	{
		// Arrange
		Guesser evilGuesser = (Guesser)ExtremeRoleManager.CombRole[(byte)CombinationRoleType.Guesser]
			.GetRole((int)ExtremeRoleId.Guesser, RoleTypes.Impostor);
		evilGuesser.CanHasAnotherRole = true;
		evilGuesser.Initialize();

		DarkpointerRole darkpointer = new();
		darkpointer.Initialize();
		evilGuesser.SetAnotherRole(darkpointer);

		// Act
		bool result = Imitater.TryGetExtractInheritedRole(evilGuesser, out SingleRoleBase? extractedRole);

		// Assert
		Assert.True(result);
		Assert.NotNull(extractedRole);
		Assert.IsType<Guesser>(extractedRole);
		Assert.True(extractedRole.IsImpostor());
		Assert.True(extractedRole.CanKill);
		Assert.True(extractedRole.UseVent);
		Assert.True(extractedRole.UseSabotage);
		Assert.False(extractedRole.HasTask);
	}

	[Fact]
	public void TryGetExtractInheritedRole_WhenTargetIsNiceGuesser_ReturnsCrewmateGuesser()
	{
		// Arrange
		Guesser niceGuesser = (Guesser)ExtremeRoleManager.CombRole[(byte)CombinationRoleType.Guesser]
			.GetRole((int)ExtremeRoleId.Guesser, RoleTypes.Crewmate);
		niceGuesser.Initialize();

		// Act
		bool result = Imitater.TryGetExtractInheritedRole(niceGuesser, out SingleRoleBase? extractedRole);

		// Assert
		Assert.True(result);
		Assert.NotNull(extractedRole);
		Assert.IsType<Guesser>(extractedRole);
		Assert.True(extractedRole.IsCrewmate());
		Assert.False(extractedRole.CanKill);
	}

	[Fact]
	public void TryGetExtractInheritedRole_WhenTargetIsImpostorConstCombRole_ReturnsImpostorRole()
	{
		// Arrange
		Assassin assassin = new();

		// Act
		bool result = Imitater.TryGetExtractInheritedRole(assassin, out SingleRoleBase? extractedRole);

		// Assert
		Assert.True(result);
		Assert.NotNull(extractedRole);
		Assert.Equal(ExtremeRoleId.Assassin, extractedRole.Core.Id);
		Assert.True(extractedRole.IsImpostor());
	}

	[Fact]
	public void TryGetExtractInheritedRole_WhenTargetIsNull_ReturnsFalse()
	{
		// Arrange
		SingleRoleBase? targetRole = null;

		// Act
		bool result = Imitater.TryGetExtractInheritedRole(targetRole, out SingleRoleBase? extractedRole);

		// Assert
		Assert.False(result);
		Assert.Null(extractedRole);
	}

	[Fact]
	public void TryGetExtractInheritedRole_WhenTargetIsUnknownRole_ReturnsFalse()
	{
		// Arrange
		UnknownTestRole unknownRole = new();

		// Act
		bool result = Imitater.TryGetExtractInheritedRole(unknownRole, out SingleRoleBase? extractedRole);

		// Assert
		Assert.False(result);
		Assert.Null(extractedRole);
	}

	[Fact]
	public void InheritTargetRole_WhenTargetIsEvilGuesserWithDarkpointer_BecomesEvilGuesserWithoutAnotherRole()
	{
		// Arrange
		byte imitaterPlayerId = 1;
		byte targetPlayerId = 2;
		int expectedControlId = 42;

		Imitater imitater = new();
		imitater.SetControlId(expectedControlId);
		imitater.CreateRoleAllOption();
		imitater.Initialize();
		imitater.CreateAbility();
		ExtremeRoleManager.GameRole[imitaterPlayerId] = imitater;

		Guesser evilGuesser = (Guesser)ExtremeRoleManager.CombRole[(byte)CombinationRoleType.Guesser]
			.GetRole((int)ExtremeRoleId.Guesser, RoleTypes.Impostor);
		evilGuesser.CanHasAnotherRole = true;
		evilGuesser.Initialize();

		DarkpointerRole darkpointer = new();
		darkpointer.Initialize();
		evilGuesser.SetAnotherRole(darkpointer);
		ExtremeRoleManager.GameRole[targetPlayerId] = evilGuesser;

		// Act
		Imitater.InheritTargetRole(imitaterPlayerId, targetPlayerId);

		// Assert
		SingleRoleBase newRole = ExtremeRoleManager.GameRole[imitaterPlayerId];
		Guesser newGuesser = Assert.IsType<Guesser>(newRole);
		Assert.True(newGuesser.IsImpostor());
		Assert.Equal("EvilGuesser", newGuesser.RoleName);
		Assert.True(newGuesser.CanKill);
		Assert.Null(newGuesser.AnotherRole);
		Assert.False(newGuesser.CanHasAnotherRole);
		Assert.Equal(expectedControlId, newGuesser.GameControlId);
	}

	[Fact]
	public void InheritTargetRole_WhenTargetIsVanillaRoleWithAnotherRole_BecomesCleanVanillaRoleWithoutAnotherRole()
	{
		// Arrange
		byte imitaterPlayerId = 1;
		byte targetPlayerId = 2;

		Imitater imitater = new();
		imitater.CreateRoleAllOption();
		imitater.Initialize();
		imitater.CreateAbility();
		ExtremeRoleManager.GameRole[imitaterPlayerId] = imitater;

		VanillaRoleWrapper vanillaRole = new(RoleTypes.Shapeshifter);
		vanillaRole.CanHasAnotherRole = true;
		DarkpointerRole darkpointer = new();
		darkpointer.Initialize();
		vanillaRole.SetAnotherRole(darkpointer);
		ExtremeRoleManager.GameRole[targetPlayerId] = vanillaRole;

		// Act
		Imitater.InheritTargetRole(imitaterPlayerId, targetPlayerId);

		// Assert
		SingleRoleBase newRole = ExtremeRoleManager.GameRole[imitaterPlayerId];
		VanillaRoleWrapper newVanillaRole = Assert.IsType<VanillaRoleWrapper>(newRole);
		Assert.NotSame(vanillaRole, newVanillaRole);
		Assert.Equal(RoleTypes.Shapeshifter, newVanillaRole.VanilaRoleId);
		Assert.True(newVanillaRole.IsImpostor());
		Assert.Null(newVanillaRole.AnotherRole);
		Assert.False(newVanillaRole.CanHasAnotherRole);
	}

	[Fact]
	public void UseAbility_WhenNoTargetSelected_ReturnsFalse()
	{
		// Arrange
		Imitater role = new();
		initializeRole(role, 1);
		role.CreateAbility();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.False(used);
	}

	[Fact]
	public void IsAbilityUse_UseAbility_AndCheckAbility_WhenTargetInRange_ReturnTrue()
	{
		// Arrange
		Imitater role = new();
		initializeRole(role, 1);
		role.CreateAbility();
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "ImpTarget", new Vector3(0.2f, 0f, 0f), false, false);
		attachDummyPhysics(p2);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		PlayerCache.AddPlayerControl(p2.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		// Act
		bool canUse = role.IsAbilityUse();
		bool used = role.UseAbility();
		bool checkOk = role.CheckAbility();

		// Assert
		Assert.True(canUse);
		Assert.True(used);
		Assert.True(checkOk);
	}

	[Fact]
	public void CleanUp_WhenTargetIsValidKiller_SendsKyugenKillAndUncheckedMurderRpcs()
	{
		// Arrange
		Imitater role = new();
		initializeRole(role, 1);
		role.CreateAbility();
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "ImpTarget", new Vector3(0.2f, 0f, 0f), false, false);
		attachDummyPhysics(p2);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[1] = role;
		PlayerCache.AddPlayerControl(this.context.LocalPlayerMock.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		role.IsAbilityUse();
		role.UseAbility();
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.ImitaterKyugenKill,
				It.IsAny<SendOption>(),
				It.IsAny<int>()),
			Times.Once);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.ReplaceRole,
				It.IsAny<SendOption>(),
				It.IsAny<int>()),
			Times.Once);
		Assert.Contains((byte)2, this.context.WrittenBytes);
		Assert.Contains((byte)1, this.context.WrittenBytes);
	}

	[Fact]
	public void KyugenKill_WhenKillerIsLocalPlayer_DoesNotSendMurderRpc()
	{
		// Arrange
		ExtremeRoleManager.GameRole[1] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[2] = new Imitater();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Imitater", Vector3.zero, false, false);
		attachDummyPhysics(p2);
		PlayerCache.AddPlayerControl(this.context.LocalPlayerMock.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		this.context.ResetRpcBuffers();

		// Act
		Imitater.KyugenKill(1, 2);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void IsSameTeam_WhenSameControlId_ReturnsTrue()
	{
		// Arrange
		Imitater self = new();
		self.SetControlId(1);

		// Act
		bool same = self.IsSameTeam(self);

		// Assert
		Assert.True(same);
	}

	[Fact]
	public void IsSameTeam_WhenDifferentControlId_ReturnsFalse()
	{
		// Arrange
		Imitater self = new();
		self.SetControlId(1);
		Imitater other = new();
		other.SetControlId(2);

		// Act
		bool diff = self.IsSameTeam(other);

		// Assert
		Assert.False(diff);
	}
}
