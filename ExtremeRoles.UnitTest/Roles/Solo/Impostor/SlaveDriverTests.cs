using System;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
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

	public SlaveDriverTests()
	{
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.SlaveDriverHarassment);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndCreateAbility_ConfigureDefaultsAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.SlaveDriver);
		SlaveDriver role = createInitializedSlaveDriver();

		// Act
		role.CreateAbility();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.CanSeeTaskBar);
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_UseAbility_AndNameTag_MarkTargetAndPreventDuplicates()
	{
		// Arrange
		SlaveDriver role = createInitializedSlaveDriver();
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.3f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		// Act
		bool canUseFirst = role.IsAbilityUse();
		bool used = role.UseAbility();
		bool canUseAgain = role.IsAbilityUse();
		string markedTag = role.GetRolePlayerNameTag(new SpecialCrew(), 2);
		string unmarkedTag = role.GetRolePlayerNameTag(new SpecialCrew(), 3);

		// Assert
		Assert.True(canUseFirst);
		Assert.True(used);
		Assert.False(canUseAgain);
		Assert.Contains("★", markedTag);
		Assert.Equal(string.Empty, unmarkedTag);
	}

	[Fact]
	public void ResetOnMeetingStart_ReplacesCompletedTasksAndClearsEffectPlayers()
	{
		// Arrange
		SlaveDriver role = createInitializedSlaveDriver();
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.3f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();

		Mock<NetworkedPlayerInfo.TaskInfo> task = new(IntPtr.Zero);
		task.SetupGet(t => t.Complete).Returns(true);
		task.SetupGet(t => t.TypeId).Returns((byte)5);
		task.SetupGet(t => t.Id).Returns((uint)0);
		var taskListMock = RoleTestContext.CreateIl2CppListMock(task.Object);
		taskListMock.Setup(l => l.ToArray()).Returns(new Il2CppReferenceArray<NetworkedPlayerInfo.TaskInfo>([task.Object]));
		p2Info.SetupGet(i => i.Tasks).Returns(taskListMock.Object);

		Mock<NormalPlayerTask> shipTask = new(IntPtr.Zero);
		shipTask.SetupGet(t => t.Index).Returns(5);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.CommonTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>([shipTask.Object]));
		ship.SetupGet(s => s.LongTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>(0));
		ship.SetupGet(s => s.ShortTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>(0));
		this.context.SetShipStatus(ship.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		role.IsAbilityUse();
		role.UseAbility();
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);
		string tagAfterMeeting = role.GetRolePlayerNameTag(new SpecialCrew(), 2);

		// Assert
		Assert.Equal(string.Empty, tagAfterMeeting);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void HarassmentReportSerializer_PropertiesAndToString_WorkCorrectly()
	{
		// Arrange
		SlaveDriver.HarassmentReportSerializer serializer = new();

		// Act
		string text = serializer.ToString();
		serializer.Serialize(default);
		serializer.Deserialize(null!);

		// Assert
		Assert.Equal(ExtremeRoles.Module.Interface.StringSerializerType.SlaveDriverHarassment, serializer.Type);
		Assert.True(serializer.IsRpc);
		Assert.NotEmpty(text);
	}

	private static SlaveDriver createInitializedSlaveDriver()
	{
		SlaveDriver role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
