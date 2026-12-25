using System;
using System.Reflection;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SummonerTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjects;

	public SummonerTests()
	{
		this.previousFindObjects = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjects!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Summoner);
		Summoner role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(3, role.Loader.GetValue<Summoner.Option, int>(Summoner.Option.MarkingCount));
		Assert.Equal(2.5f, role.Loader.GetValue<Summoner.Option, float>(Summoner.Option.Range));
		Assert.Equal(3, role.Loader.GetValue<Summoner.Option, int>(Summoner.Option.SummonCount));
	}

	[Fact]
	public void GetRolePlayerNameTag_ReturnsMarkerOnlyForSummonTarget()
	{
		// Arrange
		Summoner role = createInitialized();
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		FieldInfo summonTargetField = typeof(Summoner).GetField("summonTarget", BindingFlags.NonPublic | BindingFlags.Instance)!;
		summonTargetField.SetValue(role, targetMock.Object);
		SpecialImpostor otherRole = new();

		// Act
		string targetTag = role.GetRolePlayerNameTag(otherRole, 2);
		string otherTag = role.GetRolePlayerNameTag(otherRole, 3);

		// Assert
		Assert.Contains("◀", targetTag);
		Assert.Equal(string.Empty, otherTag);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenTargetIsDeadOrExiled_ClearsSummonTarget()
	{
		// Arrange
		Summoner role = createInitialized();
		FieldInfo summonTargetField = typeof(Summoner).GetField("summonTarget", BindingFlags.NonPublic | BindingFlags.Instance)!;
		var (deadTarget, _) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		summonTargetField.SetValue(role, deadTarget.Object);

		// Act
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.Null(summonTargetField.GetValue(role));

		// Arrange (alive target exiled)
		var (aliveTarget, aliveInfo) = RoleTestContext.CreatePlayerMock(3, "Exiled", Vector3.zero, false, false);
		summonTargetField.SetValue(role, aliveTarget.Object);

		// Act
		role.ResetOnMeetingEnd(aliveInfo.Object);

		// Assert
		Assert.Null(summonTargetField.GetValue(role));
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenTargetAliveAndNotExiled_KeepsSummonTarget()
	{
		// Arrange
		Summoner role = createInitialized();
		FieldInfo summonTargetField = typeof(Summoner).GetField("summonTarget", BindingFlags.NonPublic | BindingFlags.Instance)!;
		var (aliveTarget, _) = RoleTestContext.CreatePlayerMock(3, "Alive", Vector3.zero, false, false);
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(4, "Other", Vector3.zero, false, false);
		summonTargetField.SetValue(role, aliveTarget.Object);

		// Act
		role.ResetOnMeetingEnd(otherInfo.Object);

		// Assert
		Assert.Same(aliveTarget.Object, summonTargetField.GetValue(role));
	}

	[Fact]
	public void RpcOps_WhenAliveTargetExists_SnapsBothPlayersToTargetPosition()
	{
		// Arrange
		Mock<CustomNetworkTransform> roleNetTransform = new(IntPtr.Zero);
		Mock<CustomNetworkTransform> targetNetTransform = new(IntPtr.Zero);
		var (rolePlayerMock, roleInfoMock) = RoleTestContext.CreatePlayerMock(10, "Summoner", Vector3.zero, false, false);
		var (targetMock, targetInfoMock) = RoleTestContext.CreatePlayerMock(11, "Target", Vector3.zero, false, false);
		rolePlayerMock.SetupGet(p => p.NetTransform).Returns(roleNetTransform.Object);
		targetMock.SetupGet(p => p.NetTransform).Returns(targetNetTransform.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(rolePlayerMock.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(targetMock.Object);

		// Act
		Summoner.RpcOps(10, 11, 3.0f, 4.0f, false);

		// Assert
		roleNetTransform.Verify(t => t.SnapTo(It.IsAny<Vector2>()), Times.Once);
		targetNetTransform.Verify(t => t.SnapTo(It.IsAny<Vector2>()), Times.Once);
	}

	[Fact]
	public void RpcOps_WhenDeadBodyExists_MovesMatchingDeadBody()
	{
		// Arrange
		Mock<CustomNetworkTransform> roleNetTransform = new(IntPtr.Zero);
		var (rolePlayerMock, _) = RoleTestContext.CreatePlayerMock(10, "Summoner", Vector3.zero, false, false);
		var (_, targetInfoMock) = RoleTestContext.CreatePlayerMock(11, "Dead", Vector3.zero, true, false);
		rolePlayerMock.SetupGet(p => p.NetTransform).Returns(roleNetTransform.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(rolePlayerMock.Object);
		this.context.SetupGameData(targetInfoMock.Object);

		Mock<Transform> bodyTransform = new(IntPtr.Zero);
		bodyTransform.SetupProperty(t => t.position);
		Mock<DeadBody> bodyMock = new(IntPtr.Zero);
		bodyMock.SetupGet(b => b.ParentId).Returns((byte)11);
		bodyMock.SetupGet(b => b.transform).Returns(bodyTransform.Object);

		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(x => x.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>([bodyMock.Object]));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;

		// Act
		Summoner.RpcOps(10, 11, 5.0f, 6.0f, true);

		// Assert
		Assert.Equal(5.0f, bodyTransform.Object.position.x, 3);
		Assert.Equal(6.0f, bodyTransform.Object.position.y, 3);
	}

	[Fact]
	public void ButtonSetter_WhenNotMultiModal_ThrowsArgumentException()
	{
		// Arrange
		Summoner role = createInitialized();

		// Act
		Exception? ex = Record.Exception(() => role.Button = null);

		// Assert
		Assert.IsType<ArgumentException>(ex);
	}

	[Fact]
	public void PrivateMarkingSummon_AndRpcOpsEdgeCases_CoverBranches()
	{
		// Arrange
		Summoner role = createInitialized();
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		Mock<CustomNetworkTransform> nt = new(IntPtr.Zero);
		p2.SetupGet(p => p.NetTransform).Returns(nt.Object);
		this.context.LocalPlayerMock.SetupGet(p => p.NetTransform).Returns(nt.Object);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);

		MethodInfo isUseMarking = typeof(Summoner).GetMethod("isUseMarking", BindingFlags.NonPublic | BindingFlags.Instance)!;
		MethodInfo isUseSummon = typeof(Summoner).GetMethod("isUseSummon", BindingFlags.NonPublic | BindingFlags.Instance)!;
		MethodInfo marking = typeof(Summoner).GetMethod("marking", BindingFlags.NonPublic | BindingFlags.Instance)!;
		MethodInfo summon = typeof(Summoner).GetMethod("summon", BindingFlags.NonPublic | BindingFlags.Instance)!;
		FieldInfo summonTargetField = typeof(Summoner).GetField("summonTarget", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Act
		bool markOk = (bool)isUseMarking.Invoke(role, null)!;
		bool summonBefore = (bool)isUseSummon.Invoke(role, null)!;
		bool markWithoutBtn = (bool)marking.Invoke(role, null)!;
		bool summonWithoutTarget = (bool)summon.Invoke(role, null)!;

		summonTargetField.SetValue(role, p2.Object);
		bool markSameTarget = (bool)isUseMarking.Invoke(role, null)!;
		bool summonReady = (bool)isUseSummon.Invoke(role, null)!;
		p2.SetupGet(p => p.inVent).Returns(true);
		bool summonInVent = (bool)summon.Invoke(role, null)!;
		p2.SetupGet(p => p.inVent).Returns(false);
		this.context.ResetRpcBuffers();
		bool summonOk = (bool)summon.Invoke(role, null)!;
		Summoner.RpcOps(99, 2, 0f, 0f, false);
		Summoner.RpcOps(1, 99, 0f, 0f, false);
		role.ResetOnMeetingStart();

		// Assert
		Assert.True(markOk);
		Assert.False(summonBefore);
		Assert.False(markWithoutBtn);
		Assert.False(summonWithoutTarget);
		Assert.False(markSameTarget);
		Assert.True(summonReady);
		Assert.False(summonInVent);
		Assert.True(summonOk);
		Assert.Equal(string.Empty, role.GetFakeOptionString());
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	private static Summoner createInitialized()
	{
		Summoner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
