using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class CrewshroomTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsHelper;

	public CrewshroomTests()
	{
		this.previousGameOptionsHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.CrewshroomSet);

		Mock<GameObject> mushroomGo = new(IntPtr.Zero);
		mushroomGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<Mushroom> mushroomMock = new(IntPtr.Zero);
		mushroomMock.SetupGet(m => m.gameObject).Returns(mushroomGo.Object);

		Mock<ShipStatus> shipMock = new(IntPtr.Zero);
		shipMock.Setup(s => s.GetComponentInChildren<Mushroom>()).Returns(mushroomMock.Object);
		shipMock.SetupGet(s => s.Type).Returns(ShipStatus.MapType.Fungle);
		this.context.SetShipStatus(shipMock.Object);

		Mock<AmongUs.GameOptions.IGameOptions> optsMock = new(IntPtr.Zero);
		optsMock.Setup(o => o.GetByte(AmongUs.GameOptions.ByteOptionNames.MapId)).Returns((byte)5);
		Mock<GameOptionsManager> mgrMock = new(IntPtr.Zero);
		mgrMock.SetupGet(m => m.CurrentGameOptions).Returns(optsMock.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(mgrMock.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = helper.Object;
	}

	public void Dispose()
	{
		MockGameOptionsManagerget_InstanceHelper.Instance = this.previousGameOptionsHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Crewshroom);
		Crewshroom role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(3, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(5.0f, role.Loader.GetValue<Crewshroom.Option, float>(Crewshroom.Option.DelaySecond));
	}

	[Fact]
	public void RoleSpecificInit_RegistersModedMushroomSystem()
	{
		// Arrange
		Crewshroom role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<ModedMushroomSystem>(ModedMushroomSystem.Type, out _);
		Assert.True(exists);
	}

	[Fact]
	public void CreateAbility_CreatesCountButton()
	{
		// Arrange
		Crewshroom role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		CountBehavior behavior = Assert.IsType<CountBehavior>(role.Button!.Behavior);
		Assert.Equal(3, behavior.AbilityCount);
	}

	[Fact]
	public void IsAbilityUse_ReturnsExpectedValueByCommonUse()
	{
		// Arrange
		Crewshroom role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(true);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);

		// Arrange
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);

		// Act
		bool cannotUse = role.IsAbilityUse();

		// Assert
		Assert.False(cannotUse);
	}
}
