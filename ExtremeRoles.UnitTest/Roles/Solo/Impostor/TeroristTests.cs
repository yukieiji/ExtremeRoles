using System;
using System.Collections.Generic;
using System.Reflection;

using Hazel;
using Moq;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class TeroristTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly List<byte> rpcCommands = [];

	public TeroristTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Terorist);
			Mock<ShipStatus> ship = new(IntPtr.Zero);
			Mock<Il2CppSystem.Collections.Generic.Dictionary<SystemTypes, ISystemType>> systems = new(IntPtr.Zero);
			ship.SetupGet(s => s.Systems).Returns(systems.Object);
			this.context.SetShipStatus(ship.Object);
			Mock<MessageWriter> dummyRpcWriter = new(IntPtr.Zero);
			this.context.ClientMock
				.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
				.Callback((uint _, byte cmd, SendOption _, int _) => this.rpcCommands.Add(cmd))
				.Returns(dummyRpcWriter.Object);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Terorist);
		Terorist role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Terorist.TeroristOption, bool>(Terorist.TeroristOption.CanActiveOtherSabotage));
		Assert.Equal(3, role.Loader.GetValue<Terorist.TeroristOption, int>(Terorist.TeroristOption.BombNum));
	}

	[Fact]
	public void Initialize_RegistersTeroristSabotageSystem()
	{
		// Arrange
		Terorist role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<TeroristTeroSabotageSystem>(
			TeroristTeroSabotageSystem.SystemType, out _);
		Assert.True(exists);
	}

	[Fact]
	public void CreateAbility_InitializesButton()
	{
		// Arrange
		Terorist role = createInitializedTerorist(canActiveOther: false);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_BeforeInitialize_ReturnsFalse()
	{
		// Arrange
		Terorist role = new();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenNoActiveSabotage_ReturnsTrue()
	{
		// Arrange
		Terorist role = createInitializedTerorist(canActiveOther: false);
		attachMockSabotageSystem(role, anyActive: false);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenOtherSabotageActiveAndDisallowed_ReturnsFalse()
	{
		// Arrange
		Terorist role = createInitializedTerorist(canActiveOther: false);
		attachMockSabotageSystem(role, anyActive: true);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenOtherSabotageActiveAndAllowed_ReturnsTrue()
	{
		// Arrange
		Terorist role = createInitializedTerorist(canActiveOther: true);
		attachMockSabotageSystem(role, anyActive: true);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenCannotMove_ReturnsFalse()
	{
		// Arrange
		Terorist role = createInitializedTerorist(canActiveOther: true);
		attachMockSabotageSystem(role, anyActive: false);
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void UseAbility_SendsUpdateExtremeSystemTypeRpcWithSetupOp()
	{
		// Arrange
		Terorist role = createInitializedTerorist(canActiveOther: false);
		var allSystems = (Dictionary<ExtremeSystemType, IExtremeSystemType>)
			typeof(ExtremeSystemTypeManager)
				.GetField("allSystems", BindingFlags.NonPublic | BindingFlags.Instance)!
				.GetValue(ExtremeSystemTypeManager.Instance)!;
		allSystems.Remove(TeroristTeroSabotageSystem.SystemType);
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(false);
		this.rpcCommands.Clear();
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal([(byte)RPCOperator.Command.UpdateExtremeSystemType], this.rpcCommands);
		Assert.Contains((byte)TeroristTeroSabotageSystem.Ops.Setup, this.context.LastSentSystemBytes);
	}

	private static void attachMockSabotageSystem(Terorist role, bool anyActive)
	{
		Mock<SabotageSystemType> saboMock = new(IntPtr.Zero);
		saboMock.SetupGet(s => s.AnyActive).Returns(anyActive);
		FieldInfo saboField = typeof(Terorist).GetField("saboSystem", BindingFlags.NonPublic | BindingFlags.Instance)!;
		saboField.SetValue(role, saboMock.Object);
	}

	private Terorist createInitializedTerorist(bool canActiveOther)
	{
		Terorist role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Terorist.TeroristOption.CanActiveOtherSabotage, canActiveOther ? 1 : 0);
		role.Initialize();
		return role;
	}
}
