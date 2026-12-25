using System;

using AmongUs.GameOptions;
using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MonikaTests : IDisposable
{
	private readonly RoleTestContext context;

	public MonikaTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Monika);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			Mock<NormalGameOptionsV12> normalOpt = new(IntPtr.Zero);
			normalOpt.SetupGet(o => o.NumEmergencyMeetings).Returns(1);
			Mock<IGameOptions> gameOpt = new(IntPtr.Zero);
			gameOpt.Setup(o => o.GetFloat(It.IsAny<FloatOptionNames>())).Returns(1.0f);
			gameOpt.Setup(o => o.GetInt(It.IsAny<Int32OptionNames>())).Returns(1);
			Mock<GameOptionsManager> optMgr = new(IntPtr.Zero);
			optMgr.SetupGet(m => m.currentNormalGameOptions).Returns(normalOpt.Object);
			optMgr.SetupGet(m => m.CurrentGameOptions).Returns(gameOpt.Object);
			Mock<MockGameOptionsManagerget_InstanceHelper> optHelper = new();
			optHelper.Setup(h => h.Invoke()).Returns(optMgr.Object);
			MockGameOptionsManagerget_InstanceHelper.Instance = optHelper.Object;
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Monika);
		Monika role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<Monika.Ops, bool>(Monika.Ops.IsSoloTeam));
		Assert.False(role.Loader.GetValue<Monika.Ops, bool>(Monika.Ops.CanUseVent));
		Assert.False(role.Loader.GetValue<Monika.Ops, bool>(Monika.Ops.CanUseSabotage));
		Assert.True(role.Loader.GetValue<Monika.Ops, bool>(Monika.Ops.UseOtherButton));
		Assert.Equal(1.3f, role.Loader.GetValue<Monika.Ops, float>(Monika.Ops.Range), 2);
	}

	[Fact]
	public void Initialize_RegistersTrashAndMeetingNumSystems()
	{
		// Arrange
		Monika role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Monika.Ops.CanSeeTrash, 1);
		this.context.SetOptionSelection(role.Loader, Monika.Ops.UseOtherButton, 1);

		// Act
		role.Initialize();

		// Assert
		Assert.True(role.IsSoloTeam);
		Assert.IsType<MonikaAbilityHandler>(role.AbilityClass);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<MonikaTrashSystem>(ExtremeSystemType.MonikaTrashSystem, out _));
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<MonikaMeetingNumSystem>(ExtremeSystemType.MonikaMeetingNumSystem, out _));
	}

	[Fact]
	public void IsAbilityUse_WhenCrewInRange_ReturnsTrue()
	{
		// Arrange
		Monika role = createInitializedMonika(useOtherButton: false);
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_WhenTargetIsCrew_SendsAddTrashSystemRpc()
	{
		// Arrange
		Monika role = createInitializedMonika(useOtherButton: false);
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		role.IsAbilityUse();
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.UpdateExtremeSystemType,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal(
			[(byte)ExtremeSystemType.MonikaTrashSystem, (byte)MonikaTrashSystem.Ops.AddTrash, (byte)2],
			this.context.LastSentSystemBytes);
	}

	[Fact]
	public void UseAbility_WhenTargetIsOtherMonika_SendsUncheckedMurderPlayerRpc()
	{
		// Arrange
		Monika role = createInitializedMonika(useOtherButton: false);
		var (_, p3Info) = RoleTestContext.CreatePlayerMock(3, "OtherMonika", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[3] = new Monika();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p3Info.Object);
		role.IsAbilityUse();
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.UncheckedMurderPlayer,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal([(byte)1, (byte)3, byte.MaxValue], this.context.WrittenBytes);
	}

	[Fact]
	public void IsAbilityUse_WhenTargetAlreadyTrashed_ReturnsFalse()
	{
		// Arrange
		Monika role = createInitializedMonika(useOtherButton: false);
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		ExtremeSystemTypeManager.Instance.TryGet<MonikaTrashSystem>(ExtremeSystemType.MonikaTrashSystem, out var trashSystem);
		addTrash(trashSystem!, 2);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenUninitialized_ReturnsFalse()
	{
		// Arrange
		Monika uninit = new();

		// Act
		bool canUse = uninit.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void UseAbility_WhenUninitialized_ReturnsFalse()
	{
		// Arrange
		Monika uninit = new();

		// Act
		bool used = uninit.UseAbility();

		// Assert
		Assert.False(used);
	}

	[Fact]
	public void IsAbilityUse_WhenNoTargetInRange_ReturnsFalse()
	{
		// Arrange
		Monika role = createInitializedMonika(useOtherButton: false);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void HookReportButton_WhenSelfReportsAndValidTargetExists_RestoresEmergenciesAndSendsReduceRpc()
	{
		// Arrange
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, otherInfo.Object);
		Monika role = createInitializedMonika(useOtherButton: true);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.LocalPlayerMock.SetupProperty(p => p.RemainingEmergencies);
		this.context.LocalPlayerMock.Object.RemainingEmergencies = 0;
		List<bool> capturedBools = [];
		Mock<MessageWriter> rpcWriter = new(IntPtr.Zero);
		rpcWriter.Setup(w => w.Write(It.IsAny<bool>())).Callback((bool b) => capturedBools.Add(b));
		this.context.ClientMock
			.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
			.Returns(rpcWriter.Object);
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		role.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.Equal(1, this.context.LocalPlayerMock.Object.RemainingEmergencies);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.UpdateExtremeSystemType,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal([(byte)ExtremeSystemType.MonikaMeetingNumSystem, (byte)2], this.context.LastSentSystemBytes);
		Assert.Equal([true], this.context.LastSentSystemBools);
	}

	[Fact]
	public void HookReportButton_WhenSelfReportsAndNoValidTarget_DoesNotRestoreEmergenciesOrSendRpc()
	{
		// Arrange
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);
		Monika role = createInitializedMonika(useOtherButton: true);
		ExtremeRoleManager.GameRole[1] = role;
		this.context.LocalPlayerMock.Object.RemainingEmergencies = 0;
		this.context.ResetRpcBuffers();

		// Act
		role.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.Equal(0, this.context.LocalPlayerMock.Object.RemainingEmergencies);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void HookReportButton_WhenOtherReports_SendsForceFalseReduceRpc()
	{
		// Arrange
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, otherInfo.Object);
		Monika role = createInitializedMonika(useOtherButton: true);
		List<bool> capturedBools = [];
		Mock<MessageWriter> rpcWriter = new(IntPtr.Zero);
		rpcWriter.Setup(w => w.Write(It.IsAny<bool>())).Callback((bool b) => capturedBools.Add(b));
		this.context.ClientMock
			.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
			.Returns(rpcWriter.Object);
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		role.HookReportButton(this.context.LocalPlayerMock.Object, otherInfo.Object);

		// Assert
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.UpdateExtremeSystemType,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal([(byte)ExtremeSystemType.MonikaMeetingNumSystem, (byte)2], this.context.LastSentSystemBytes);
		Assert.Equal([false], this.context.LastSentSystemBools);
	}

	[Fact]
	public void MonikaAbilityHandler_IsBlockKillFrom_WhenSourceNull_ReturnsFalse()
	{
		// Arrange
		MonikaTrashSystem trashSystem = new(true);
		addTrash(trashSystem, 2);
		MonikaAbilityHandler handler = new(trashSystem);

		// Act
		bool blocked = handler.IsBlockKillFrom(null);

		// Assert
		Assert.False(blocked);
	}

	[Fact]
	public void MonikaAbilityHandler_IsBlockKillFrom_WhenSourceTrashed_ReturnsTrue()
	{
		// Arrange
		MonikaTrashSystem trashSystem = new(true);
		addTrash(trashSystem, 2);
		MonikaAbilityHandler handler = new(trashSystem);

		// Act
		bool blocked = handler.IsBlockKillFrom(2);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void MonikaAbilityHandler_IsBlockKillFrom_WhenSourceNotTrashed_ReturnsFalse()
	{
		// Arrange
		MonikaTrashSystem trashSystem = new(true);
		addTrash(trashSystem, 2);
		MonikaAbilityHandler handler = new(trashSystem);

		// Act
		bool blocked = handler.IsBlockKillFrom(3);

		// Assert
		Assert.False(blocked);
	}

	[Fact]
	public void MonikaAbilityHandler_IsValidAbilitySource_WhenSourceTrashed_ReturnsFalse()
	{
		// Arrange
		MonikaTrashSystem trashSystem = new(true);
		addTrash(trashSystem, 2);
		MonikaAbilityHandler handler = new(trashSystem);

		// Act
		bool valid = handler.IsValidAbilitySource(2);

		// Assert
		Assert.False(valid);
	}

	[Fact]
	public void MonikaAbilityHandler_IsValidAbilitySource_WhenSourceNotTrashed_ReturnsTrue()
	{
		// Arrange
		MonikaTrashSystem trashSystem = new(true);
		addTrash(trashSystem, 2);
		MonikaAbilityHandler handler = new(trashSystem);

		// Act
		bool valid = handler.IsValidAbilitySource(3);

		// Assert
		Assert.True(valid);
	}

	[Fact]
	public void MonikaAbilityHandler_IsValidKillFromSource_WhenSourceTrashed_ReturnsFalse()
	{
		// Arrange
		MonikaTrashSystem trashSystem = new(true);
		addTrash(trashSystem, 2);
		MonikaAbilityHandler handler = new(trashSystem);

		// Act
		bool valid = handler.IsValidKillFromSource(2);

		// Assert
		Assert.False(valid);
	}

	[Fact]
	public void MonikaAbilityHandler_IsValidKillFromSource_WhenSourceNotTrashed_ReturnsTrue()
	{
		// Arrange
		MonikaTrashSystem trashSystem = new(true);
		addTrash(trashSystem, 2);
		MonikaAbilityHandler handler = new(trashSystem);

		// Act
		bool valid = handler.IsValidKillFromSource(3);

		// Assert
		Assert.True(valid);
	}

	private Monika createInitializedMonika(bool useOtherButton)
	{
		Monika role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Monika.Ops.CanSeeTrash, 1);
		this.context.SetOptionSelection(role.Loader, Monika.Ops.UseOtherButton, useOtherButton ? 1 : 0);
		role.Initialize();
		return role;
	}

	private void addTrash(MonikaTrashSystem trashSystem, byte playerId)
	{
		Mock<MessageReader> reader = new();
		reader.SetupSequence(r => r.ReadByte())
			.Returns((byte)MonikaTrashSystem.Ops.AddTrash)
			.Returns(playerId);
		trashSystem.UpdateSystem(this.context.LocalPlayerMock.Object, reader.Object);
	}
}
