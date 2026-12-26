using System;
using System.Collections.Generic;
using System.Reflection;

using Hazel;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class PsychoKillerTests : IDisposable
{
	private static readonly FieldInfo timerField = typeof(PsychoKiller)
		.GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly MockMathfPowHelper? previousPowHelper;
	private readonly List<byte> rpcCommands = [];
	private readonly List<byte> rpcBytes = [];

	public PsychoKillerTests()
	{
		this.previousPowHelper = MockMathfPowHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
			this.context.TranslationMock
				.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
				.Returns((string id, string def, Il2CppSystem.Object[] _) => id.Contains("FullDescription") ? "{0}" : (!string.IsNullOrEmpty(def) ? def : id));
			Mock<MessageWriter> rpcWriter = new(IntPtr.Zero);
			rpcWriter.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) => this.rpcBytes.Add(b));
			this.context.ClientMock
				.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
				.Callback((uint _, byte cmd, SendOption _, int _) => this.rpcCommands.Add(cmd))
				.Returns(rpcWriter.Object);
			Mock<MockMathfPowHelper> powHelper = new();
			powHelper.Setup(h => h.Invoke(It.IsAny<float>(), It.IsAny<float>())).Returns((float f, float p) => MathF.Pow(f, p));
			MockMathfPowHelper.Instance = powHelper.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockMathfPowHelper.Instance = this.previousPowHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void TryRolePlayerKillTo_FirstKill_ReducesKillCoolByReduceRate()
	{
		// Arrange
		PsychoKiller role = createInitializedPsycho(combResetMeeting: true, hasSelfTimer: false);
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		float initialCool = role.KillCoolTime;

		// Act
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);

		// Assert
		float expectedCool = initialCool * 0.95f;
		Assert.Equal(expectedCool, role.KillCoolTime, 3);
		Assert.Contains("1", role.GetFullDescription());
	}

	[Fact]
	public void TryRolePlayerKillTo_AtCombMax_ClampsAndDoesNotReduceFurther()
	{
		// Arrange
		PsychoKiller role = createInitializedPsycho(combResetMeeting: true, hasSelfTimer: false);
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		float coolAtMax = role.KillCoolTime;

		// Act
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);

		// Assert
		Assert.Equal(coolAtMax, role.KillCoolTime, 3);
		Assert.Contains("2", role.GetFullDescription());
	}

	[Fact]
	public void ResetOnMeetingStart_WhenCombResetEnabled_ResetsCombAndKillCool()
	{
		// Arrange
		PsychoKiller role = createInitializedPsycho(combResetMeeting: true, hasSelfTimer: false);
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		float initialCool = role.KillCoolTime;
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Equal(initialCool, role.KillCoolTime, 3);
		Assert.Contains("0", role.GetFullDescription());
	}

	[Fact]
	public void ResetOnMeetingStart_WhenCombResetDisabled_PreservesComb()
	{
		// Arrange
		PsychoKiller role = createInitializedPsycho(combResetMeeting: false, hasSelfTimer: false);
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Contains("1", role.GetFullDescription());
	}

	[Fact]
	public void Update_WithSelfTimerNotStarted_HidesTimerTextAndSendsNoRpc()
	{
		// Arrange
		PsychoKiller role = createInitializedPsycho(combResetMeeting: true, hasSelfTimer: true, forceRestart: true);
		Mock<TextMeshPro> timerText = new(IntPtr.Zero);
		Mock<GameObject> timerGo = new(IntPtr.Zero);
		timerText.SetupGet(t => t.gameObject).Returns(timerGo.Object);
		typeof(PsychoKiller).GetField("timerText", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(role, timerText.Object);
		this.rpcCommands.Clear();
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Empty(this.rpcCommands);
		timerGo.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void Update_WithSelfTimerExpired_SendsSelfKillMurderRpc()
	{
		// Arrange
		PsychoKiller role = createInitializedPsycho(combResetMeeting: true, hasSelfTimer: true, forceRestart: true);
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		timerField.SetValue(role, 0.0f);
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal([(byte)RPCOperator.Command.UncheckedMurderPlayer], this.rpcCommands);
		Assert.Equal([(byte)1, (byte)1, byte.MaxValue], this.rpcBytes);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenForceRestartEnabled_StartsSelfTimer()
	{
		// Arrange
		PsychoKiller role = createInitializedPsycho(combResetMeeting: true, hasSelfTimer: true, forceRestart: true);
		role.ResetOnMeetingEnd(null);
		timerField.SetValue(role, 0.0f);
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal([(byte)RPCOperator.Command.UncheckedMurderPlayer], this.rpcCommands);
		Assert.Equal([(byte)1, (byte)1, byte.MaxValue], this.rpcBytes);
	}

	private PsychoKiller createInitializedPsycho(bool combResetMeeting, bool hasSelfTimer, bool forceRestart = false)
	{
		PsychoKiller role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, ExtremeRoles.Roles.API.KillerCommonOption.HasOtherKillCool, 1);
		this.context.SetOptionSelection(role.Loader, PsychoKiller.PsychoKillerOption.CombResetWhenMeeting, combResetMeeting ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, PsychoKiller.PsychoKillerOption.HasSelfKillTimer, hasSelfTimer ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, PsychoKiller.PsychoKillerOption.IsForceRestartWhenMeetingEnd, forceRestart ? 1 : 0);
		role.Initialize();
		return role;
	}
}
