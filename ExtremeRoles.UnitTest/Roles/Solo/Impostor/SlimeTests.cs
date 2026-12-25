using System;
using System.Reflection;

using Hazel;
using Moq;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SlimeTests : IDisposable
{
	private readonly RoleTestContext context;

	public SlimeTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Slime);
		Slime role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(30.0f, role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityActiveTime), 1);
		Assert.False(role.Loader.GetValue<Slime.Option, bool>(Slime.Option.SeeMorphMerlin));
	}

	[Fact]
	public void OnStartKillAndOnEndKill_TogglesIsAbilityActiveWhenImmovable()
	{
		// Arrange
		Slime role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.LocalPlayerMock.SetupGet(p => p.moveable).Returns(false);

		// Act
		bool before = role.IsAbilityActive();
		role.OnStartKill();
		bool duringKill = role.IsAbilityActive();
		role.OnEndKill();
		bool afterKill = role.IsAbilityActive();

		// Assert
		Assert.False(before);
		Assert.True(duringKill);
		Assert.False(afterKill);
	}

	[Fact]
	public void AbilityRpc_WhenRoleNotFound_DoesNotThrow()
	{
		// Arrange
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Slime.SlimeRpc.Reset)
			.Returns((byte)99);
		MessageReader reader = readerMock.Object;

		// Act
		Exception? ex = Record.Exception(() => Slime.Ability(ref reader));

		// Assert
		Assert.Null(ex);
	}
}
