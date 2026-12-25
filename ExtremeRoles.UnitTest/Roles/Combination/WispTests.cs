using System;
using System.Collections.Generic;

using Xunit;

using ExtremeRoles.GhostRoles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Combination;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class WispTests : IDisposable
{
	private readonly RoleTestContext context;

	public WispTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void Initialize_LoadsOptionsFromKidsCategory()
	{
		// Arrange
		Kids manager = new();
		manager.CreateRoleAllOption();
		Wisp wisp = Assert.IsType<Wisp>(manager.CombGhostRole[ExtremeRoleId.Delinquent]);

		// Act
		wisp.Initialize();

		// Assert
		Assert.Equal(ExtremeGhostRoleId.Wisp, wisp.Id);
		Assert.Equal(ExtremeRoleType.Neutral, wisp.Team);
	}

	[Fact]
	public void IsWin_WhenSystemIsNotInitialized_ReturnsFalse()
	{
		// Arrange
		Wisp wisp = new();

		// Act
		bool isWin = wisp.IsWin(GameOverReason.CrewmatesByVote, this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.False(isWin);
	}

	[Fact]
	public void GetRoleFilter_ReturnsEmptySet()
	{
		// Arrange
		Wisp wisp = new();

		// Act
		HashSet<ExtremeRoleId> filter = wisp.GetRoleFilter();

		// Assert
		Assert.Empty(filter);
	}
}
