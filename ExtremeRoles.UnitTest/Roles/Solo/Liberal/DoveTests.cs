using System;

using Microsoft.Extensions.DependencyInjection;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles.Solo.Liberal;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Liberal;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class DoveTests : IDisposable
{
	private readonly RoleTestContext context;

	public DoveTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void Update_Exiled_AndKilledActions_DelegateToHandlerAndReturnDoTag()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		ExtremeSystemTypeManager.Instance.CreateOrGet(
			LiberalMoneyBankSystem.SystemType, () => new LiberalMoneyBankSystem(option));
		Dove role = new(new DoveCommonAbilityHandler(option), option);
		role.CreateRoleAllOption();
		role.Initialize();
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);
		Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>> emptyTasks =
			RoleTestContext.CreateIl2CppListMock<NetworkedPlayerInfo.TaskInfo>();
		this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks).Returns(emptyTasks.Object);

		// Act
		string tag = role.GetRoleTag();
		role.Update(this.context.LocalPlayerMock.Object);
		role.ExiledAction(this.context.LocalPlayerMock.Object);
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		Assert.Equal("Do", tag);
	}
}
