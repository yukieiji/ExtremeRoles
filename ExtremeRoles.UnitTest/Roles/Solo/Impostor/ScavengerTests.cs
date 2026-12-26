using System;

using Hazel;
using Moq;
using Xunit;

using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.AutoActivator;
using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.CustomOption.Interfaces;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ScavengerTests : IDisposable
{
	private readonly RoleTestContext context;

	public ScavengerTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Scavenger);
		Scavenger role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Scavenger.Option, bool>(Scavenger.Option.IsRandomInitAbility));
		Assert.False(role.Loader.GetValue<Scavenger.Option, bool>(Scavenger.Option.AllowDupe));
		Assert.False(role.Loader.GetValue<Scavenger.Option, bool>(Scavenger.Option.AllowAdvancedWeapon));
		Assert.Equal((int)Scavenger.Ability.ScavengerNull, role.Loader.GetValue<Scavenger.Option, int>(Scavenger.Option.InitAbility));
		Assert.True(role.Loader.GetValue<Scavenger.Option, bool>(Scavenger.Option.IsSetWeapon));
		Assert.True(role.Loader.GetValue<Scavenger.Option, bool>(Scavenger.Option.SyncWeapon));
		Assert.Equal(1, role.Loader.GetValue<Scavenger.Option, int>(Scavenger.Option.HandGunCount));
		Assert.Equal(1, role.Loader.GetValue<Scavenger.Option, int>(Scavenger.Option.FlameCount));
		Assert.Equal(1, role.Loader.GetValue<Scavenger.Option, int>(Scavenger.Option.SwordCount));
		Assert.Equal(3.0f, role.Loader.GetValue<Scavenger.Option, float>(Scavenger.Option.WeaponMixTime), 1);
	}

	[Fact]
	public void IsSameTeam_AndRoleProperties_AreConfiguredAsImpostor()
	{
		// Arrange
		Scavenger role = new();

		// Act
		ExtremeRoleId id = role.Core.Id;
		ExtremeRoleType team = role.Core.Team;

		// Assert
		Assert.Equal(ExtremeRoleId.Scavenger, id);
		Assert.Equal(ExtremeRoleType.Impostor, team);
		Assert.True(role.IsImpostor());
	}

	[Fact]
	public void ButtonSetter_WhenAssignedNonMultiModalButton_ThrowsArgumentException()
	{
		// Arrange
		Scavenger role = new();
		ExtremeAbilityButton normalButton = new(
			new NullBehaviour(),
			new RoleButtonActivator(),
			UnityEngine.KeyCode.F);

		// Act & Assert
		Assert.Throws<ArgumentException>(() => role.Button = normalButton);
	}

	[Fact]
	public void FlameWepon_BeforeRoleAbilityInit_ThrowsInvalidOperationException()
	{
		// Arrange
		Scavenger role = new();

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => role.FlameWepon);
	}

	[Fact]
	public void RoleAbilityInit_InitializesFlameWeaponWithEmptyFireMap()
	{
		// Arrange
		Scavenger role = createInitializedScavenger();

		// Act
		role.RoleAbilityInit();

		// Assert
		Scavenger.Flame flame = role.FlameWepon;
		Assert.NotNull(flame);
		Assert.False(flame.TryGetFire(2, out _));
	}

	[Fact]
	public void Clone_RegistersScavengerAbilitySystemAndSetsInitAbility()
	{
		// Arrange
		Scavenger role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Scavenger.Option.InitAbility, (int)Scavenger.Ability.ScavengerHandGun);
		role.Initialize();

		// Act
		SingleRoleBase cloned = role.Clone();

		// Assert
		Scavenger clonedScavenger = Assert.IsType<Scavenger>(cloned);
		Assert.Equal(Scavenger.Ability.ScavengerHandGun, clonedScavenger.InitAbility);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<ScavengerAbilitySystem>(ScavengerAbilitySystem.Type, out _));
	}

	[Fact]
	public void AddWepon_WhenButtonNotCreated_RemainsNull()
	{
		// Arrange
		Scavenger role = createInitializedScavenger();

		// Act
		role.AddWepon(Scavenger.Ability.ScavengerHandGun);

		// Assert
		Assert.Null(role.Button);
	}

	[Fact]
	public void WeaponOps_ForFlameHideAndFireEndWithoutActiveFire_LeavesFireMapEmpty()
	{
		// Arrange
		Scavenger role = createInitializedScavenger();
		role.RoleAbilityInit();
		Mock<MessageReader> readerMock = new();
		readerMock.Setup(r => r.ReadByte()).Returns((byte)Scavenger.Flame.Ops.Hide);

		// Act
		role.WeaponOps(Scavenger.Ability.ScavengerFlame, this.context.LocalPlayerMock.Object, readerMock.Object);

		// Assert
		Assert.False(role.FlameWepon.TryGetFire(2, out _));
	}

	[Fact]
	public void WeaponOps_ForFlameFireEndWithMissingTarget_LeavesFireMapEmpty()
	{
		// Arrange
		Scavenger role = createInitializedScavenger();
		role.RoleAbilityInit();
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Scavenger.Flame.Ops.FireEnd)
			.Returns((byte)7);

		// Act
		role.WeaponOps(Scavenger.Ability.ScavengerFlame, this.context.LocalPlayerMock.Object, readerMock.Object);

		// Assert
		Assert.False(role.FlameWepon.TryGetFire(7, out _));
	}

	[Fact]
	public void ResetOnMeetingStart_WithoutButton_DoesNotSendRpc()
	{
		// Arrange
		Scavenger role = createInitializedScavenger();
		role.RoleAbilityInit();
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Theory]
	[InlineData(false, false, false, false)]
	[InlineData(true, false, false, false)]
	[InlineData(true, true, false, true)]
	[InlineData(true, false, true, true)]
	[InlineData(true, true, true, true)]
	public void ScavengerMapWepenSetIsActive_EvaluatesOptionCombination(
		bool parentChanged,
		bool randomChanged,
		bool initChanged,
		bool expectedActive)
	{
		// Arrange
		Mock<IOption> parent = new();
		parent.SetupGet(o => o.IsChangeDefault).Returns(parentChanged);
		Mock<IOption> randomOpt = new();
		randomOpt.SetupGet(o => o.IsChangeDefault).Returns(randomChanged);
		Mock<IOption> initOpt = new();
		initOpt.SetupGet(o => o.IsChangeDefault).Returns(initChanged);
		ScavengerMapWepenSetIsActive activator = new(parent.Object, randomOpt.Object, initOpt.Object);

		// Act
		bool isActive = activator.IsActive;

		// Assert
		Assert.Equal(expectedActive, isActive);
	}

	private static Scavenger createInitializedScavenger()
	{
		Scavenger role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
