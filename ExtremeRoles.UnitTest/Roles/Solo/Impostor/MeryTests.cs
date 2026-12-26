using System;
using System.Collections.Generic;
using System.Reflection;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MeryTests : IDisposable
{
	private static readonly FieldInfo updateObjectField = typeof(HostUpdateSystem)
		.GetField("updateObject", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;

	public MeryTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Mery);
		}
		catch
		{
			Dispose();
			throw;
		}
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
	public void CreateAbility_CreatesButton()
	{
		// Arrange
		Mery role = createInitializedMery();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_WhenAliveAndCanMove_ReturnsTrue()
	{
		// Arrange
		Mery role = createInitializedMery();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_SendsSetCampRpcWithExpectedPayload()
	{
		// Arrange
		Mery role = createInitializedMery();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(1.25f, 2.5f));
		detachHostUpdateSystem();
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		byte[] expectedBytes = [(byte)Mery.MeryAbility.SetCamp, (byte)1];
		Assert.True(used);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
		Assert.Equal(2, this.context.WrittenFloats.Count);
		Assert.Equal(1.25f, this.context.WrittenFloats[0], 3);
		Assert.Equal(2.5f, this.context.WrittenFloats[1], 3);
	}

	[Fact]
	public void AbilityRpc_SetCamp_WhenRoleMissing_DoesNotAddCamp()
	{
		// Arrange
		createInitializedMery();
		ExtremeSystemTypeManager.Instance.TryGet<HostUpdateSystem>(ExtremeSystemType.HostUpdateSystem, out var system);
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Mery.MeryAbility.SetCamp)
			.Returns((byte)99);
		readerMock.SetupSequence(r => r.ReadSingle()).Returns(1.0f).Returns(2.0f);
		MessageReader reader = readerMock.Object;

		// Act
		Mery.Ability(ref reader);

		// Assert
		List<IUpdatableObject> items = (List<IUpdatableObject>)updateObjectField.GetValue(system)!;
		Assert.Empty(items);
	}

	[Fact]
	public void AbilityRpc_ActiveCamp_WhenTargetIsNotCamp_LeavesItemInSystem()
	{
		// Arrange
		createInitializedMery();
		ExtremeSystemTypeManager.Instance.TryGet<HostUpdateSystem>(ExtremeSystemType.HostUpdateSystem, out var system);
		Mock<IUpdatableObject> nonCamp = new();
		system!.Add(nonCamp.Object);
		Mock<MessageReader> readerMock = new();
		readerMock.Setup(r => r.ReadByte()).Returns((byte)Mery.MeryAbility.ActiveCamp);
		readerMock.Setup(r => r.ReadInt32()).Returns(0);
		MessageReader reader = readerMock.Object;

		// Act
		Mery.Ability(ref reader);

		// Assert
		List<IUpdatableObject> items = (List<IUpdatableObject>)updateObjectField.GetValue(system)!;
		Assert.Single(items);
		Assert.Same(nonCamp.Object, items[0]);
	}

	[Fact]
	public void AbilityRpc_UnknownAbilityType_DoesNotModifySystemOrSendRpc()
	{
		// Arrange
		createInitializedMery();
		ExtremeSystemTypeManager.Instance.TryGet<HostUpdateSystem>(ExtremeSystemType.HostUpdateSystem, out var system);
		Mock<MessageReader> readerMock = new();
		readerMock.Setup(r => r.ReadByte()).Returns((byte)99);
		MessageReader reader = readerMock.Object;
		this.context.ResetRpcBuffers();

		// Act
		Mery.Ability(ref reader);

		// Assert
		List<IUpdatableObject> items = (List<IUpdatableObject>)updateObjectField.GetValue(system)!;
		Assert.Empty(items);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	private static void detachHostUpdateSystem()
	{
		Dictionary<ExtremeSystemType, IExtremeSystemType> allSystems = (Dictionary<ExtremeSystemType, IExtremeSystemType>)
			typeof(ExtremeSystemTypeManager)
				.GetField("allSystems", BindingFlags.NonPublic | BindingFlags.Instance)!
				.GetValue(ExtremeSystemTypeManager.Instance)!;
		allSystems.Remove(ExtremeSystemType.HostUpdateSystem);
	}

	private static Mery createInitializedMery()
	{
		Mery role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
