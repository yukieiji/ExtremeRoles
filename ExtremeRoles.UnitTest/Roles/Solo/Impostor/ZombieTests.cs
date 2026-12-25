using System;
using System.Reflection;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ZombieTests : IDisposable
{
	private readonly RoleTestContext context;

	public ZombieTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Zombie);
		Zombie role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1, role.Loader.GetValue<Zombie.ZombieOption, int>(Zombie.ZombieOption.AwakeKillCount));
		Assert.Equal(2, role.Loader.GetValue<Zombie.ZombieOption, int>(Zombie.ZombieOption.ResurrectKillCount));
		Assert.False(role.Loader.GetValue<Zombie.ZombieOption, bool>(Zombie.ZombieOption.CanResurrectOnExil));
		Assert.False(role.IsAssignGhostRole);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenKillCountMeetsAwake_AwakesAndRestoresVision()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Zombie role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (victimMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		Assert.False(role.IsAwake);

		// Act
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);

		// Assert
		Assert.True(role.IsAwake);
	}

	[Fact]
	public void RpcAbility_UseResurrect_MarksResurrected()
	{
		// Arrange
		Zombie role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Zombie.ZombieRpcOps.UseResurrect)
			.Returns((byte)1);
		MessageReader reader = readerMock.Object;

		// Act
		Zombie.RpcAbility(ref reader);

		// Assert
		FieldInfo isResurrectedField = typeof(Zombie).GetField("isResurrected", BindingFlags.NonPublic | BindingFlags.Instance)!;
		Assert.True((bool)isResurrectedField.GetValue(role)!);
		Assert.False(role.IsBlockShowMeetingRoleInfo());
	}

	[Fact]
	public void GetDisplayInfo_RespectsAwakeState()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Zombie role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		string asleepName = role.GetColoredRoleName(false);
		Color asleepColor = role.GetNameColor(false);
		string truthName = role.GetColoredRoleName(true);

		// Assert
		Assert.Contains("Impostor", asleepName);
		Assert.Equal(Palette.ImpostorRed, asleepColor);
		Assert.Contains("Zombie", truthName);
	}
}
