using System;

using Hazel;
using Moq;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MeryTests : IDisposable
{
	private readonly RoleTestContext context;

	public MeryTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Mery);
		Mery role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(3, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(3, role.Loader.GetValue<Mery.MeryOption, int>(Mery.MeryOption.ActiveNum));
		Assert.Equal(2.0f, role.Loader.GetValue<Mery.MeryOption, float>(Mery.MeryOption.ActiveRange), 2);
	}

	[Fact]
	public void RoleSpecificInit_RegistersHostUpdateSystemAndOptions()
	{
		// Arrange
		Mery role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		Assert.Equal(3, role.ActiveNum);
		Assert.Equal(2.0f, role.ActiveRange, 2);
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<HostUpdateSystem>(ExtremeSystemType.HostUpdateSystem, out _);
		Assert.True(exists);
	}

	[Fact]
	public void AbilityRpc_WhenCampMissingOrInvalidRole_DoesNotThrow()
	{
		// Arrange
		Mery role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Mery.MeryAbility.SetCamp)
			.Returns((byte)99);
		MessageReader reader = readerMock.Object;

		// Act
		Exception? ex = Record.Exception(() => Mery.Ability(ref reader));

		// Assert
		Assert.Null(ex);
	}
}
