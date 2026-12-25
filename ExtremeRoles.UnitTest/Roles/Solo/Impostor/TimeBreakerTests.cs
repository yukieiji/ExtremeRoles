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
public sealed class TimeBreakerTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly List<byte> rpcCommands = [];

	public TimeBreakerTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.TimeBreaker);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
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
	public void CreateRoleAllOption_AndInitialize_RegistersSystemWithOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.TimeBreaker);
		TimeBreaker role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, TimeBreaker.Opt.EffectImp, 0);
		this.context.SetOptionSelection(role.Loader, TimeBreaker.Opt.EffectMarlin, 1);
		this.context.SetOptionSelection(role.Loader, TimeBreaker.Opt.IsActiveScreen, 0);

		// Act
		role.Initialize();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<TimeBreakerTimeBreakSystem>(
			ExtremeSystemType.TimeBreakerTimeBreakSystem, out _));
	}

	[Fact]
	public void CreateAbility_InitializesButton()
	{
		// Arrange
		TimeBreaker role = createInitializedTimeBreaker();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_WhenCanMove_ReturnsTrue()
	{
		// Arrange
		TimeBreaker role = createInitializedTimeBreaker();
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(true);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenCannotMove_ReturnsFalse()
	{
		// Arrange
		TimeBreaker role = createInitializedTimeBreaker();
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void UseAbility_SendsUpdateExtremeSystemTypeRpcForTimeBreakSystem()
	{
		// Arrange
		TimeBreaker role = createInitializedTimeBreaker();
		ExtremeRoleManager.GameRole[1] = role;
		var allSystems = (Dictionary<ExtremeSystemType, IExtremeSystemType>)
			typeof(ExtremeSystemTypeManager)
				.GetField("allSystems", BindingFlags.NonPublic | BindingFlags.Instance)!
				.GetValue(ExtremeSystemTypeManager.Instance)!;
		allSystems.Remove(ExtremeSystemType.TimeBreakerTimeBreakSystem);
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(false);
		this.rpcCommands.Clear();
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal([(byte)RPCOperator.Command.UpdateExtremeSystemType], this.rpcCommands);
		Assert.Contains((byte)ExtremeSystemType.TimeBreakerTimeBreakSystem, this.context.LastSentSystemBytes);
	}

	private static TimeBreaker createInitializedTimeBreaker()
	{
		TimeBreaker role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
