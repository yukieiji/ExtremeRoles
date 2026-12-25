using System;
using System.Collections.Generic;

using Microsoft.Extensions.DependencyInjection;
using Xunit;

using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Liberal;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Liberal;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class LeaderTests : IDisposable
{
	private readonly RoleTestContext context;

	public LeaderTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void GetRoleTag_FormatsCurrentAndWinMoney()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		LiberalMoneyBankSystem bank = ExtremeSystemTypeManager.Instance.CreateOrGet(
			LiberalMoneyBankSystem.SystemType, () => new LiberalMoneyBankSystem(option));
		LeaderVisual visual = new(bank);
		LeaderCoreOption coreOption = new(option);
		LeaderStatus status = new();
		Leader role = new(visual, coreOption, option, status);

		// Act
		string tag = role.GetRoleTag();

		// Assert
		Assert.Contains($"0/{bank.WinMoney}", tag);
		Assert.Equal(114514, role.Order);
	}

	[Fact]
	public void LeaderAbilityHandler_RespectsBlockKillAndOtherLiberal()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		LeaderCoreOption coreOption = new(option);
		LeaderStatus status = new();
		LeaderAbilityHandler handler = new(coreOption, status);

		// Act
		bool validAbilitySource = handler.IsValidAbilitySource(2);

		// Assert
		Assert.False(validAbilitySource);
	}
}
