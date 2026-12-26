using System;
using System.Collections.Generic;

using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ThiefTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjects;
	private readonly MockPhysics2DOverlapCircleAllHelper? previousOverlap;
	private readonly MockPhysicsHelpersAnythingBetweenHelper? previousAnythingBetween;
	private readonly List<byte> rpcCommands = [];

	public ThiefTests()
	{
		this.previousFindObjects = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.previousOverlap = MockPhysics2DOverlapCircleAllHelper.Instance;
		this.previousAnythingBetween = MockPhysicsHelpersAnythingBetweenHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Thief);
			Mock<MessageWriter> dummyRpcWriter = new(IntPtr.Zero);
			this.context.ClientMock
				.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
				.Callback((uint _, byte cmd, SendOption _, int _) => this.rpcCommands.Add(cmd))
				.Returns(dummyRpcWriter.Object);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockPhysicsHelpersAnythingBetweenHelper.Instance = this.previousAnythingBetween!;
		MockPhysics2DOverlapCircleAllHelper.Instance = this.previousOverlap!;
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjects!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Thief);
		Thief role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(2, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(30, role.Loader.GetValue<Thief.ThiefOption, int>(Thief.ThiefOption.SetTimeOffset));
		Assert.Equal(5, role.Loader.GetValue<Thief.ThiefOption, int>(Thief.ThiefOption.SetNum));
		Assert.Equal(6, role.Loader.GetValue<Thief.ThiefOption, int>(Thief.ThiefOption.PickUpTimeOffset));
		Assert.True(role.Loader.GetValue<Thief.ThiefOption, bool>(Thief.ThiefOption.IsAddEffect));
	}

	[Fact]
	public void RoleSpecificInit_RegistersThiefMeetingTimeStealSystem()
	{
		// Arrange
		Thief role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<ThiefMeetingTimeStealSystem>(ExtremeSystemType.ThiefMeetingTimeChange, out _);
		Assert.True(exists);
	}

	[Fact]
	public void CreateAbility_InitializesButton()
	{
		// Arrange
		Thief role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_WhenNoDeadBodies_ReturnsFalse()
	{
		// Arrange
		Thief role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		setNoDeadBodies();

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsAbilityUse_WhenDeadBodyInRange_ReturnsTrue()
	{
		// Arrange
		Thief role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		setupDeadBody(2);

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void CheckAbility_WhenTargetBodyMatches_ReturnsTrue()
	{
		// Arrange
		Thief role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		setupDeadBody(2);
		role.IsAbilityUse();
		role.UseAbility();

		// Act
		bool matches = role.CheckAbility();

		// Assert
		Assert.True(matches);
	}

	[Fact]
	public void CheckAbility_WhenTargetBodyChanges_ReturnsFalse()
	{
		// Arrange
		Thief role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var deadBody = setupDeadBody(2);
		role.IsAbilityUse();
		role.UseAbility();
		deadBody.SetupGet(b => b.ParentId).Returns((byte)3);

		// Act
		bool matches = role.CheckAbility();

		// Assert
		Assert.False(matches);
	}

	[Fact]
	public void CleanUp_WhenAddEffectFalseAndHost_UpdatesMeetingTimeOffsetAndSendsNoEffectRpc()
	{
		// Arrange
		Thief role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Thief.ThiefOption.IsAddEffect, 0);
		role.Initialize();
		ExtremeSystemTypeManager.Instance.TryGet<ModdedMeetingTimeSystem>(ExtremeSystemType.ModdedMeetingTimeSystem, out var meetingTimeSystem);
		int initialOffset = meetingTimeSystem!.PermOffset;
		int expectedOffset = initialOffset - role.Loader.GetValue<Thief.ThiefOption, int>(Thief.ThiefOption.SetTimeOffset);
		this.rpcCommands.Clear();
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal(expectedOffset, meetingTimeSystem.PermOffset);
		Assert.DoesNotContain((byte)RPCOperator.Command.ThiefAddDeadbodyEffect, this.rpcCommands);
		Assert.Empty(this.rpcCommands);
	}

	[Fact]
	public void CleanUp_WhenAddEffectFalseAndNonHost_SendsSystemUpdateWithoutEffectRpc()
	{
		// Arrange
		Thief role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Thief.ThiefOption.IsAddEffect, 0);
		role.Initialize();
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(false);
		this.rpcCommands.Clear();
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal([(byte)RPCOperator.Command.UpdateExtremeSystemType], this.rpcCommands);
		Assert.DoesNotContain((byte)RPCOperator.Command.ThiefAddDeadbodyEffect, this.rpcCommands);
		Assert.Contains((byte)ThiefMeetingTimeStealSystem.Ops.Set, this.context.LastSentSystemBytes);
	}

	[Fact]
	public void ForceCleanUp_ClearsTargetBodyReference()
	{
		// Arrange
		Thief role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		setupDeadBody(2);
		role.IsAbilityUse();
		System.Reflection.FieldInfo targetBodyField = typeof(Thief)
			.GetField("targetBody", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;

		// Act
		role.ForceCleanUp();

		// Assert
		Assert.Null(targetBodyField.GetValue(role));
	}

	private Mock<DeadBody> setupDeadBody(byte parentId)
	{
		var (_, bodyInfo) = RoleTestContext.CreatePlayerMock(parentId, "DeadBody", Vector3.zero, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, bodyInfo.Object);

		Mock<DeadBody> deadBody = new(IntPtr.Zero);
		deadBody.SetupGet(b => b.ParentId).Returns(parentId);
		deadBody.SetupGet(b => b.TruePosition).Returns(Vector2.zero);
		Mock<Collider2D> collider = new(IntPtr.Zero);
		collider.Setup(c => c.CompareTag("DeadBody")).Returns(true);
		collider.Setup(c => c.GetComponent<DeadBody>()).Returns(deadBody.Object);
		Mock<MockPhysics2DOverlapCircleAllHelper> overlap = new();
		overlap.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
			.Returns(new Il2CppReferenceArray<Collider2D>([collider.Object]));
		MockPhysics2DOverlapCircleAllHelper.Instance = overlap.Object;
		Mock<MockPhysicsHelpersAnythingBetweenHelper> between = new();
		between.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>(), It.IsAny<int>(), It.IsAny<bool>()))
			.Returns(false);
		MockPhysicsHelpersAnythingBetweenHelper.Instance = between.Object;
		return deadBody;
	}

	private static void setNoDeadBodies()
	{
		Mock<MockPhysics2DOverlapCircleAllHelper> overlap = new();
		overlap.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
			.Returns(new Il2CppReferenceArray<Collider2D>(0));
		MockPhysics2DOverlapCircleAllHelper.Instance = overlap.Object;
	}
}
