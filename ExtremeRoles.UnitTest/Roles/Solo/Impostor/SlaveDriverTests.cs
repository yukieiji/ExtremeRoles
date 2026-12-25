using System;
using System.Collections.Generic;

using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SlaveDriverTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly List<byte> rpcCommands = [];
	private readonly List<byte> rpcBytes = [];

	public SlaveDriverTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.SlaveDriverHarassment);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			Mock<MessageWriter> rpcWriter = new(IntPtr.Zero);
			rpcWriter.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) => this.rpcBytes.Add(b));
			this.context.ClientMock
				.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
				.Callback((uint _, byte cmd, SendOption _, int _) => this.rpcCommands.Add(cmd))
				.Returns(rpcWriter.Object);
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.SlaveDriver);
		SlaveDriver role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<SlaveDriver.SlaveDriverOption, bool>(SlaveDriver.SlaveDriverOption.CanSeeTaskBar));
		Assert.Equal(2, role.Loader.GetValue<SlaveDriver.SlaveDriverOption, int>(SlaveDriver.SlaveDriverOption.RevartTaskNum));
	}

	[Fact]
	public void Initialize_WhenCanSeeTaskBarFalse_SetsPropertyFalse()
	{
		// Arrange
		SlaveDriver role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, SlaveDriver.SlaveDriverOption.CanSeeTaskBar, 0);

		// Act
		role.Initialize();

		// Assert
		Assert.False(role.CanSeeTaskBar);
	}

	[Fact]
	public void CreateAbility_InitializesButtonAndCanSeeTaskBarDefault()
	{
		// Arrange
		SlaveDriver role = createInitializedSlaveDriver();

		// Act
		role.CreateAbility();

		// Assert
		Assert.True(role.CanSeeTaskBar);
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_WhenNoTargetInRange_ReturnsFalse()
	{
		// Arrange
		SlaveDriver role = createInitializedSlaveDriver();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void UseAbility_MarksTargetAndBlocksDuplicateTargeting()
	{
		// Arrange
		SlaveDriver role = createInitializedSlaveDriver();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.3f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		bool canUseFirst = role.IsAbilityUse();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(canUseFirst);
		Assert.True(used);
		Assert.False(role.IsAbilityUse());
		Assert.Contains("★", role.GetRolePlayerNameTag(new SpecialCrew(), 2));
		Assert.Equal(string.Empty, role.GetRolePlayerNameTag(new SpecialCrew(), 3));
	}

	[Fact]
	public void ResetOnMeetingStart_WithCompletedTask_SendsReplaceTaskAndMeetingReporterRpcsAndClearsTag()
	{
		// Arrange
		SlaveDriver role = createInitializedSlaveDriver();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.3f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		setupCompletedTaskOnShip(p2Info, taskTypeId: 5, taskId: 0, complete: true);
		role.IsAbilityUse();
		role.UseAbility();
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Equal(string.Empty, role.GetRolePlayerNameTag(new SpecialCrew(), 2));
		Assert.Contains((byte)RPCOperator.Command.ReplaceTask, this.rpcCommands);
		Assert.Contains((byte)RPCOperator.Command.MeetingReporterRpc, this.rpcCommands);
		Assert.Contains((byte)2, this.rpcBytes);
	}

	[Fact]
	public void ResetOnMeetingStart_WithOnlyIncompleteTasks_SendsNoRpcsAndClearsTag()
	{
		// Arrange
		SlaveDriver role = createInitializedSlaveDriver();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.3f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		setupCompletedTaskOnShip(p2Info, taskTypeId: 5, taskId: 0, complete: false);
		role.IsAbilityUse();
		role.UseAbility();
		this.rpcCommands.Clear();
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Equal(string.Empty, role.GetRolePlayerNameTag(new SpecialCrew(), 2));
		Assert.Empty(this.rpcCommands);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenTargetHasNoTasksRole_SendsNoRpcs()
	{
		// Arrange
		SlaveDriver role = createInitializedSlaveDriver();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Imp", new Vector3(0.3f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new YoYo();
		setupCompletedTaskOnShip(p2Info, taskTypeId: 5, taskId: 0, complete: true);
		role.IsAbilityUse();
		role.UseAbility();
		this.rpcCommands.Clear();
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Equal(string.Empty, role.GetRolePlayerNameTag(new YoYo(), 2));
		Assert.Empty(this.rpcCommands);
	}

	[Fact]
	public void HarassmentReportSerializer_PropertiesAndToString_WorkCorrectly()
	{
		// Arrange
		SlaveDriver.HarassmentReportSerializer serializer = new();

		// Act
		string text = serializer.ToString();

		// Assert
		Assert.Equal(StringSerializerType.SlaveDriverHarassment, serializer.Type);
		Assert.True(serializer.IsRpc);
		Assert.Equal("SlaveDriverReportMessage", text);
	}

	private void setupCompletedTaskOnShip(Mock<NetworkedPlayerInfo> p2Info, byte taskTypeId, uint taskId, bool complete)
	{
		Mock<NetworkedPlayerInfo.TaskInfo> task = new(IntPtr.Zero);
		task.SetupGet(t => t.Complete).Returns(complete);
		task.SetupGet(t => t.TypeId).Returns(taskTypeId);
		task.SetupGet(t => t.Id).Returns(taskId);
		var taskListMock = RoleTestContext.CreateIl2CppListMock(task.Object);
		taskListMock.Setup(l => l.ToArray()).Returns(new Il2CppReferenceArray<NetworkedPlayerInfo.TaskInfo>([task.Object]));
		p2Info.SetupGet(i => i.Tasks).Returns(taskListMock.Object);

		Mock<NormalPlayerTask> shipTask = new(IntPtr.Zero);
		shipTask.SetupGet(t => t.Index).Returns(taskTypeId);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.CommonTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>([shipTask.Object]));
		ship.SetupGet(s => s.LongTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>(0));
		ship.SetupGet(s => s.ShortTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>(0));
		this.context.SetShipStatus(ship.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
	}

	private static SlaveDriver createInitializedSlaveDriver()
	{
		SlaveDriver role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
