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
		this.context.AddCachedSprite(ObjectPath.CrewshroomSet);

		Mock<IGameOptions> opts = new(IntPtr.Zero);
		opts.Setup(o => o.GetByte(ByteOptionNames.MapId)).Returns((byte)5);
		Mock<GameOptionsManager> mgr = new(IntPtr.Zero);
		mgr.SetupGet(m => m.CurrentGameOptions).Returns(opts.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> optHelper = new();
		optHelper.Setup(h => h.Invoke()).Returns(mgr.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = optHelper.Object;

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

	public void Dispose()
	{
		MockObjectInstantiateHelper5.Instance = this.previousInstantiate5Helper!;
		MockGameOptionsManagerget_InstanceHelper.Instance = this.previousGameOptionsHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_Initialize_AndCreateAbility_RegisterMushroomSystem()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Crewshroom);
		Crewshroom role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();
		role.CreateAbility();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.NotNull(role.Button);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<ModedMushroomSystem>(ModedMushroomSystem.Type, out _));
	}

	[Fact]
	public void IsAbilityUse_UseAbility_AndGetIntroDescription_CoverAllBranches()
	{
		// Arrange
		Crewshroom role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var allSystems = (Dictionary<ExtremeSystemType, IExtremeSystemType>)
			typeof(ExtremeSystemTypeManager)
				.GetField("allSystems", BindingFlags.NonPublic | BindingFlags.Instance)!
				.GetValue(ExtremeSystemTypeManager.Instance)!;
		allSystems.Remove(ModedMushroomSystem.Type);
		this.context.ResetRpcBuffers();

		// Act
		bool canUse = role.IsAbilityUse();
		bool used = role.UseAbility();
		string introFungle = role.GetIntroDescription();
		Mock<IGameOptions> skeldOpts = new(IntPtr.Zero);
		skeldOpts.Setup(o => o.GetByte(ByteOptionNames.MapId)).Returns((byte)0);
		Mock<GameOptionsManager> skeldMgr = new(IntPtr.Zero);
		skeldMgr.SetupGet(m => m.CurrentGameOptions).Returns(skeldOpts.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> skeldHelper = new();
		skeldHelper.Setup(h => h.Invoke()).Returns(skeldMgr.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = skeldHelper.Object;
		string introDefault = role.GetIntroDescription();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(canUse);
		Assert.True(used);
		Assert.NotEmpty(introFungle);
		Assert.NotEmpty(introDefault);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}
}
