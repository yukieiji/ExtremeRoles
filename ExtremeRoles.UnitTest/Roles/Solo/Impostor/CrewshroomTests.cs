using System;
using System.Collections.Generic;
using System.Reflection;

using AmongUs.GameOptions;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class CrewshroomTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsHelper;
	private readonly MockObjectInstantiateHelper5? previousInstantiate5Helper;

	public CrewshroomTests()
	{
		this.previousGameOptionsHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.previousInstantiate5Helper = MockObjectInstantiateHelper5.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.CrewshroomSet);
			setMapId(5);

			Mock<GameObject> mushGo = new(IntPtr.Zero);
			mushGo.Setup(g => g.SetActive(It.IsAny<bool>()));
			Mock<Mushroom> mushMock = new(IntPtr.Zero);
			mushMock.SetupGet(m => m.gameObject).Returns(mushGo.Object);

			Mock<ShipStatus> ship = new(IntPtr.Zero);
			ship.SetupGet(s => s.Type).Returns(ShipStatus.MapType.Fungle);
			ship.Setup(s => s.GetComponentInChildren<Mushroom>()).Returns(mushMock.Object);
			this.context.SetShipStatus(ship.Object);

			Mock<MockObjectInstantiateHelper5> inst5 = new();
			inst5.Setup(h => h.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>()))
				.Returns((UnityEngine.Object orig, Transform _) => orig);
			MockObjectInstantiateHelper5.Instance = inst5.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockObjectInstantiateHelper5.Instance = this.previousInstantiate5Helper!;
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
		Assert.Equal(5.0f, role.Loader.GetValue<Crewshroom.Option, float>(Crewshroom.Option.DelaySecond), 2);
	}

	[Fact]
	public void Initialize_RegistersModedMushroomSystem()
	{
		// Arrange
		Crewshroom role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		bool registered = ExtremeSystemTypeManager.Instance.TryGet<ModedMushroomSystem>(ModedMushroomSystem.Type, out _);
		Assert.True(registered);
	}

	[Fact]
	public void CreateAbility_CreatesButton()
	{
		// Arrange
		Crewshroom role = createInitializedCrewshroom();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_WhenAliveAndCanMove_ReturnsTrue()
	{
		// Arrange
		Crewshroom role = createInitializedCrewshroom();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void GetIntroDescription_WhenMapIsFungle_ReturnsFungleIntroDescription()
	{
		// Arrange
		this.context.TranslationMock
			.Setup(t => t.GetString("CrewshroomFungleIntroDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("FUNGLE_INTRO");
		this.context.TranslationMock
			.Setup(t => t.GetString("CrewshroomIntroDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("DEFAULT_INTRO");
		Crewshroom role = createInitializedCrewshroom();
		setMapId(5);

		// Act
		string intro = role.GetIntroDescription();

		// Assert
		Assert.Equal("FUNGLE_INTRO", intro);
	}

	[Fact]
	public void GetIntroDescription_WhenMapIsNotFungle_ReturnsDefaultIntroDescription()
	{
		// Arrange
		this.context.TranslationMock
			.Setup(t => t.GetString("CrewshroomFungleIntroDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("FUNGLE_INTRO");
		this.context.TranslationMock
			.Setup(t => t.GetString("CrewshroomIntroDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("DEFAULT_INTRO");
		Crewshroom role = createInitializedCrewshroom();
		setMapId(0);

		// Act
		string intro = role.GetIntroDescription();

		// Assert
		Assert.Equal("DEFAULT_INTRO", intro);
	}

	[Fact]
	public void UseAbility_SendsSetModMushroomRpcWithExpectedPayload()
	{
		// Arrange
		Crewshroom role = createInitializedCrewshroom();
		Dictionary<ExtremeSystemType, IExtremeSystemType> allSystems = (Dictionary<ExtremeSystemType, IExtremeSystemType>)
			typeof(ExtremeSystemTypeManager)
				.GetField("allSystems", BindingFlags.NonPublic | BindingFlags.Instance)!
				.GetValue(ExtremeSystemTypeManager.Instance)!;
		allSystems.Remove(ModedMushroomSystem.Type);
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		byte[] expectedBytes = [(byte)ModedMushroomSystem.Type, (byte)ModedMushroomSystem.Ops.Set];
		Assert.True(used);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.LastSentSystemBytes);
	}

	private static void setMapId(byte mapId)
	{
		Mock<IGameOptions> opts = new(IntPtr.Zero);
		opts.Setup(o => o.GetByte(ByteOptionNames.MapId)).Returns(mapId);
		Mock<GameOptionsManager> mgr = new(IntPtr.Zero);
		mgr.SetupGet(m => m.CurrentGameOptions).Returns(opts.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> optHelper = new();
		optHelper.Setup(h => h.Invoke()).Returns(mgr.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = optHelper.Object;
	}

	private static Crewshroom createInitializedCrewshroom()
	{
		Crewshroom role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
