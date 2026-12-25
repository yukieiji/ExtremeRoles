using System;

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
public sealed class ArtistTests : IDisposable
{
	private readonly RoleTestContext context;

	public ArtistTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Artist);
		Artist role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Artist.ArtistOption, bool>(Artist.ArtistOption.CanUseVent));
		Assert.Equal(15, role.Loader.GetValue<Artist.ArtistOption, int>(Artist.ArtistOption.WinAreaSize));
		Assert.Equal(3.0f, role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityActiveTime), 1);
	}

	[Fact]
	public void AllReset_ResetsIsWinFalse()
	{
		// Arrange
		Artist role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		role.IsWin = true;

		// Act
		role.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(role.IsWin);
	}

	[Fact]
	public void DrawOps_WhenRoleNotFound_DoesNotThrow()
	{
		// Arrange
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)99)
			.Returns((byte)Artist.Ops.End);
		MessageReader reader = readerMock.Object;

		// Act
		Exception? ex = Record.Exception(() => Artist.DrawOps(in reader));

		// Assert
		Assert.Null(ex);
	}

	[Fact]
	public void IsAbilityUse_ReturnsExpectedValueByCommonUse()
	{
		// Arrange
		Artist role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(true);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}
}
