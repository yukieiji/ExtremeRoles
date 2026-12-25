using System;
using System.Reflection;

using Hazel;
using Moq;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MinerTests : IDisposable
{
	private readonly RoleTestContext context;

	public MinerTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Miner);
		Miner role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Miner.MinerOption, bool>(Miner.MinerOption.LinkingAllVent));
		Assert.Equal(2.0f, role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityActiveTime), 1);
		Assert.Equal(1.8f, role.Loader.GetValue<Miner.MinerOption, float>(Miner.MinerOption.MineKillRange), 1);
		Assert.True(role.Loader.GetValue<Miner.MinerOption, bool>(Miner.MinerOption.ShowKillLog));
	}

	[Fact]
	public void RpcHandle_WhenRoleNotFound_DoesNotThrow()
	{
		// Arrange
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Miner.MinerRpc.RemoveMine)
			.Returns((byte)99);
		readerMock.Setup(r => r.ReadInt32()).Returns(0);
		MessageReader reader = readerMock.Object;

		// Act
		Exception? ex = Record.Exception(() => Miner.RpcHandle(ref reader));

		// Assert
		Assert.Null(ex);
	}

	[Fact]
	public void ResetOnMeetingStart_AndAllReset_WhenEmpty_DoNotThrow()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		Exception? ex = Record.Exception(() =>
		{
			role.ResetOnMeetingStart();
			role.AllReset(this.context.LocalPlayerMock.Object);
		});

		// Assert
		Assert.Null(ex);
	}
}
