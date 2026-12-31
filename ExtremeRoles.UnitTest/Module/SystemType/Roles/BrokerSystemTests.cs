using System;
using System.Collections.Generic;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination.Broker;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.UnitTest.Roles;

#nullable enable

namespace ExtremeRoles.UnitTest.Module.SystemType.Roles;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class BrokerSystemTests : IDisposable
{
	private readonly RoleTestContext context;

	public BrokerSystemTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	private static BrokerRole createBrokerRole(int gameControlId)
	{
		BrokerRole role = new();
		role.SetControlId(gameControlId);
		return role;
	}

	[Fact]
	public void GetOrRegister_RegistersAndReturnsBrokerSystem()
	{
		// Act
		BrokerSystem registered = BrokerSystem.GetOrRegister();

		// Assert
		Assert.NotNull(registered);
		Assert.IsType<BrokerSystem>(registered);
	}

	[Fact]
	public void SetTarget_OverwritesSameControlIdAndKeepsOtherControlIdsIndependent()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 2, 10);
		system.SetTarget(2, 5, 20);

		// Act
		system.SetTarget(1, 3, 11);
		bool foundGroup1 = system.TryGetTarget(1, out BrokerSystem.WantedTarget group1Target);
		bool foundGroup2 = system.TryGetTarget(2, out BrokerSystem.WantedTarget group2Target);
		bool isOldTarget = system.IsTarget(1, 2);
		bool isNewTarget = system.IsTarget(1, 3);

		// Assert
		Assert.True(foundGroup1);
		Assert.Equal((byte)3, group1Target.TargetPlayerId);
		Assert.Equal((byte)11, group1Target.AssignerPlayerId);
		Assert.True(foundGroup2);
		Assert.Equal((byte)5, group2Target.TargetPlayerId);
		Assert.Equal((byte)20, group2Target.AssignerPlayerId);
		Assert.False(isOldTarget);
		Assert.True(isNewTarget);
	}

	[Fact]
	public void ClearTarget_RemovesOnlySpecifiedControlId()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 2, 10);
		system.SetTarget(2, 3, 20);

		// Act
		system.ClearTarget(1);
		bool group1Exists = system.TryGetTarget(1, out _);
		bool group2Exists = system.TryGetTarget(2, out BrokerSystem.WantedTarget group2Target);

		// Assert
		Assert.False(group1Exists);
		Assert.True(group2Exists);
		Assert.Equal((byte)3, group2Target.TargetPlayerId);
	}

	[Fact]
	public void IsTarget_WhenControlIdNotRegistered_ReturnsFalse()
	{
		// Arrange
		BrokerSystem system = new();

		// Act
		bool result = system.IsTarget(99, 5);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void RpcSetTarget_AsHost_UpdatesLocalSystemAndWritesMinimalPayload()
	{
		// Arrange
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(true);
		ExtremeRoleManager.GameRole[1] = createBrokerRole(12);
		BrokerSystem system = BrokerSystem.GetOrRegister();

		// Act
		system.RpcSetTarget(12, 8);
		bool hasTarget = system.TryGetTarget(12, out BrokerSystem.WantedTarget target);
		byte[] setBytes = [.. this.context.LastSentSystemBytes];
		int[] setPacked = [.. this.context.LastSentSystemPackedInts];
		bool isDirty = system.IsDirty;

		// Assert
		Assert.True(hasTarget);
		Assert.Equal((byte)8, target.TargetPlayerId);
		Assert.Equal((byte)1, target.AssignerPlayerId);
		Assert.True(isDirty);
		Assert.Equal([(byte)ExtremeSystemType.BrokerSystem, (byte)BrokerSystem.Ops.SetTarget, (byte)8], setBytes);
		Assert.Equal([12], setPacked);
	}

	[Fact]
	public void RpcClearTarget_AsHost_RemovesLocalTargetAndWritesMinimalPayload()
	{
		// Arrange
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(true);
		ExtremeRoleManager.GameRole[1] = createBrokerRole(12);
		BrokerSystem system = BrokerSystem.GetOrRegister();
		system.SetTarget(12, 8, 1);

		// Act
		system.RpcClearTarget(12);
		bool hasTarget = system.TryGetTarget(12, out _);
		byte[] clearBytes = [.. this.context.LastSentSystemBytes];
		int[] clearPacked = [.. this.context.LastSentSystemPackedInts];
		bool isDirty = system.IsDirty;

		// Assert
		Assert.False(hasTarget);
		Assert.True(isDirty);
		Assert.Equal([(byte)ExtremeSystemType.BrokerSystem, (byte)BrokerSystem.Ops.ClearTarget], clearBytes);
		Assert.Equal([12], clearPacked);
	}

	[Fact]
	public void UpdateSystem_WhenPlayerIsNull_DoesNothingAndStaysClean()
	{
		// Arrange
		BrokerSystem system = new();
		Mock<MessageReader> reader = new();

		// Act
		system.UpdateSystem(null!, reader.Object);
		bool isDirty = system.IsDirty;

		// Assert
		Assert.False(isDirty);
	}

	[Fact]
	public void UpdateSystem_SetTarget_BySameGroupBroker_StoresSenderAsAssignerAndMarksDirty()
	{
		// Arrange
		BrokerSystem system = new();
		var (sender, _) = RoleTestContext.CreatePlayerMock(4, "BrokerSender", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[4] = createBrokerRole(42);
		Mock<MessageReader> reader = new();
		reader.SetupSequence(r => r.ReadByte())
			.Returns((byte)BrokerSystem.Ops.SetTarget)
			.Returns((byte)7);
		reader.SetupSequence(r => r.ReadPackedInt32())
			.Returns(42);

		// Act
		system.UpdateSystem(sender.Object, reader.Object);
		bool found = system.TryGetTarget(42, out BrokerSystem.WantedTarget setTarget);
		bool isDirty = system.IsDirty;

		// Assert
		Assert.True(found);
		Assert.Equal((byte)7, setTarget.TargetPlayerId);
		Assert.Equal((byte)4, setTarget.AssignerPlayerId);
		Assert.True(isDirty);
	}

	[Fact]
	public void UpdateSystem_SetTarget_ByNonBroker_IsRejected()
	{
		// Arrange
		BrokerSystem system = new();
		var (sender, _) = RoleTestContext.CreatePlayerMock(4, "Crew", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[4] = new SpecialCrew();
		Mock<MessageReader> reader = new();
		reader.SetupSequence(r => r.ReadByte())
			.Returns((byte)BrokerSystem.Ops.SetTarget)
			.Returns((byte)7);
		reader.SetupSequence(r => r.ReadPackedInt32())
			.Returns(42);

		// Act
		system.UpdateSystem(sender.Object, reader.Object);
		bool found = system.TryGetTarget(42, out _);
		bool isDirty = system.IsDirty;

		// Assert
		Assert.False(found);
		Assert.False(isDirty);
	}

	[Fact]
	public void UpdateSystem_SetTarget_ByOtherGroupBroker_IsRejected()
	{
		// Arrange
		BrokerSystem system = new();
		var (sender, _) = RoleTestContext.CreatePlayerMock(4, "OtherBroker", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[4] = createBrokerRole(99);
		Mock<MessageReader> reader = new();
		reader.SetupSequence(r => r.ReadByte())
			.Returns((byte)BrokerSystem.Ops.SetTarget)
			.Returns((byte)7);
		reader.SetupSequence(r => r.ReadPackedInt32())
			.Returns(42);

		// Act
		system.UpdateSystem(sender.Object, reader.Object);
		bool found = system.TryGetTarget(42, out _);
		bool isDirty = system.IsDirty;

		// Assert
		Assert.False(found);
		Assert.False(isDirty);
	}

	[Fact]
	public void UpdateSystem_ClearTarget_BySameGroupBrokerWhenExists_RemovesAndMarksDirty()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(42, 7, 4);
		var (sender, _) = RoleTestContext.CreatePlayerMock(4, "BrokerSender", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[4] = createBrokerRole(42);
		Mock<MessageReader> reader = new();
		reader.SetupSequence(r => r.ReadByte())
			.Returns((byte)BrokerSystem.Ops.ClearTarget);
		reader.SetupSequence(r => r.ReadPackedInt32())
			.Returns(42);

		// Act
		system.UpdateSystem(sender.Object, reader.Object);
		bool found = system.TryGetTarget(42, out _);
		bool isDirty = system.IsDirty;

		// Assert
		Assert.False(found);
		Assert.True(isDirty);
	}

	[Fact]
	public void UpdateSystem_ClearTarget_BySameGroupBrokerWhenAbsent_StaysClean()
	{
		// Arrange
		BrokerSystem system = new();
		var (sender, _) = RoleTestContext.CreatePlayerMock(4, "BrokerSender", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[4] = createBrokerRole(42);
		Mock<MessageReader> reader = new();
		reader.SetupSequence(r => r.ReadByte())
			.Returns((byte)BrokerSystem.Ops.ClearTarget);
		reader.SetupSequence(r => r.ReadPackedInt32())
			.Returns(42);

		// Act
		system.UpdateSystem(sender.Object, reader.Object);
		bool isDirty = system.IsDirty;

		// Assert
		Assert.False(isDirty);
	}

	[Fact]
	public void UpdateSystem_ClearTarget_ByUnauthorizedSender_IsRejected()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(42, 7, 4);
		var (sender, _) = RoleTestContext.CreatePlayerMock(5, "OtherBroker", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[5] = createBrokerRole(99);
		Mock<MessageReader> reader = new();
		reader.SetupSequence(r => r.ReadByte())
			.Returns((byte)BrokerSystem.Ops.ClearTarget);
		reader.SetupSequence(r => r.ReadPackedInt32())
			.Returns(42);

		// Act
		system.UpdateSystem(sender.Object, reader.Object);
		bool found = system.TryGetTarget(42, out _);
		bool isDirty = system.IsDirty;

		// Assert
		Assert.True(found);
		Assert.False(isDirty);
	}

	[Fact]
	public void UpdateSystem_UnknownOp_DoesNotModifyExistingTarget()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(10, 4, 2);
		Mock<MessageReader> unknownReader = new();
		unknownReader.SetupSequence(r => r.ReadByte()).Returns((byte)255);

		// Act
		system.UpdateSystem(this.context.LocalPlayerMock.Object, unknownReader.Object);
		bool exists = system.TryGetTarget(10, out BrokerSystem.WantedTarget target);
		bool isDirty = system.IsDirty;

		// Assert
		Assert.True(exists);
		Assert.Equal((byte)4, target.TargetPlayerId);
		Assert.False(isDirty);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Serialize_AndMarkClean_WritesAllEntriesAndSetsDirtyToInitialState(bool initialState)
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 5, 2);
		system.SetTarget(3, 8, 4);
		List<int> packed = [];
		List<byte> bytes = [];
		Mock<MessageWriter> writer = new(IntPtr.Zero);
		writer.Setup(w => w.WritePacked(It.IsAny<int>())).Callback((int v) => packed.Add(v));
		writer.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) => bytes.Add(b));

		// Act
		system.Serialize(writer.Object, initialState);
		bool dirtyAfterSerialize = system.IsDirty;
		system.MarkClean();
		bool dirtyAfterClean = system.IsDirty;

		// Assert
		Assert.Equal([2, 1, 3], packed);
		Assert.Equal([(byte)5, (byte)2, (byte)8, (byte)4], bytes);
		Assert.Equal(initialState, dirtyAfterSerialize);
		Assert.False(dirtyAfterClean);
	}

	[Fact]
	public void Deserialize_ReplacesExistingTargetsWithStreamedEntries()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(99, 1, 2);
		Mock<MessageReader> reader = new();
		reader.SetupSequence(r => r.ReadPackedInt32())
			.Returns(2)
			.Returns(1)
			.Returns(3);
		reader.SetupSequence(r => r.ReadByte())
			.Returns((byte)5)
			.Returns((byte)2)
			.Returns((byte)8)
			.Returns((byte)4);

		// Act
		system.Deserialize(reader.Object, false);
		bool oldExists = system.TryGetTarget(99, out _);
		bool found1 = system.TryGetTarget(1, out BrokerSystem.WantedTarget t1);
		bool found3 = system.TryGetTarget(3, out BrokerSystem.WantedTarget t3);

		// Assert
		Assert.False(oldExists);
		Assert.True(found1);
		Assert.Equal((byte)5, t1.TargetPlayerId);
		Assert.Equal((byte)2, t1.AssignerPlayerId);
		Assert.True(found3);
		Assert.Equal((byte)8, t3.TargetPlayerId);
		Assert.Equal((byte)4, t3.AssignerPlayerId);
	}

	[Fact]
	public void Reset_MeetingStart_PreservesTargetsEvenOnHost()
	{
		// Arrange
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(true);
		BrokerSystem system = new();
		system.SetTarget(1, 5, 2);

		// Act
		system.Reset(ResetTiming.MeetingStart, null);
		bool stillExists = system.TryGetTarget(1, out _);
		bool isDirty = system.IsDirty;

		// Assert
		Assert.True(stillExists);
		Assert.False(isDirty);
	}

	[Fact]
	public void Reset_MeetingEnd_AsNonHost_DoesNotModifyTargets()
	{
		// Arrange
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(false);
		BrokerSystem system = new();
		system.SetTarget(1, 5, 2);

		// Act
		system.Reset(ResetTiming.MeetingEnd, null);
		bool stillExists = system.TryGetTarget(1, out _);
		bool isDirty = system.IsDirty;

		// Assert
		Assert.True(stillExists);
		Assert.False(isDirty);
	}

	[Theory]
	[InlineData(ResetTiming.MeetingEnd)]
	[InlineData(ResetTiming.ExiledEnd)]
	public void Reset_AsHost_RemovesDeadOrMissingTargetsAndKeepsAliveTargets(ResetTiming timing)
	{
		// Arrange
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(true);
		var (alive, _) = RoleTestContext.CreatePlayerMock(5, "Alive", Vector3.zero, false, false);
		var (dead, _) = RoleTestContext.CreatePlayerMock(6, "Dead", Vector3.zero, true, false);
		PlayerCache.AddPlayerControl(alive.Object);
		PlayerCache.AddPlayerControl(dead.Object);
		BrokerSystem system = new();
		system.SetTarget(1, 5, 2);
		system.SetTarget(2, 6, 3);
		system.SetTarget(3, 99, 4);

		// Act
		system.Reset(timing, null);
		bool aliveExists = system.TryGetTarget(1, out _);
		bool deadExists = system.TryGetTarget(2, out _);
		bool missingExists = system.TryGetTarget(3, out _);
		bool isDirty = system.IsDirty;

		// Assert
		Assert.True(aliveExists);
		Assert.False(deadExists);
		Assert.False(missingExists);
		Assert.True(isDirty);
	}

	[Fact]
	public void Reset_MeetingEndAsHost_WhenAllTargetsAlive_StaysClean()
	{
		// Arrange
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(true);
		var (alive, _) = RoleTestContext.CreatePlayerMock(5, "Alive", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(alive.Object);
		BrokerSystem system = new();
		system.SetTarget(1, 5, 2);

		// Act
		system.Reset(ResetTiming.MeetingEnd, null);
		bool aliveExists = system.TryGetTarget(1, out _);
		bool isDirty = system.IsDirty;

		// Assert
		Assert.True(aliveExists);
		Assert.False(isDirty);
	}
}
