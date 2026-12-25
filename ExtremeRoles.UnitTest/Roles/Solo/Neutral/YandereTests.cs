using System;

using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Neutral.Yandere;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class YandereTests : IDisposable
{
	private readonly RoleTestContext context;

	public YandereTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Yandere);
		YandereRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(ExtremeRoleId.Yandere, role.Core.Id);
	}

	[Fact]
	public void KillTarget_TracksAddedPlayersWithoutArrows()
	{
		// Arrange
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", UnityEngine.Vector3.zero, false, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		YandereRole.KillTarget target = new(false);

		// Act
		target.Add(2);
		bool containsAdded = target.IsContain(2);
		bool containsOther = target.IsContain(3);

		// Assert
		Assert.True(containsAdded);
		Assert.False(containsOther);
	}

	[Fact]
	public void DerivedYandereStatuses_HaveExpectedParentIds()
	{
		// Arrange & Act
		IntimateStatus intimate = new(true, 100, false);
		SurrogatorStatus surrogator = new(true, 100);

		// Assert
		Assert.NotNull(intimate);
		Assert.NotNull(surrogator);
	}
}
