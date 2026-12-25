using System;

using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Neutral.Queen;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class QueenTests : IDisposable
{
	private readonly RoleTestContext context;

	public QueenTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Queen);
		QueenRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(QueenRole.RoleShowTag, "<b>Ⓠ</b>");
	}

	[Fact]
	public void DerivedQueenRoles_StatusesStoreParentId()
	{
		// Arrange
		QueenRole queen = new();
		queen.CreateRoleAllOption();
		queen.Initialize();

		// Act
		ServantStatus servantStatus = new(1, queen, new ExtremeRoles.Roles.Solo.Crewmate.SpecialCrew());
		KnightStatus knightStatus = new(true, 100, false);
		PawnStatus pawnStatus = new(true, 100);

		// Assert
		Assert.Equal((byte)1, servantStatus.Parent);
		Assert.NotNull(knightStatus);
		Assert.NotNull(pawnStatus);
	}
}
