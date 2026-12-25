using System;
using System.Reflection;

using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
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

	public PsychoKillerTests()
	{
		this.previousPowHelper = MockMathfPowHelper.Instance;
		this.context = new RoleTestContext();
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		this.context.TranslationMock
			.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns((string id, string def, Il2CppSystem.Object[] _) => id.Contains("FullDescription") ? "{0}" : (!string.IsNullOrEmpty(def) ? def : id));
		Mock<MockMathfPowHelper> powHelper = new();
		powHelper.Setup(h => h.Invoke(It.IsAny<float>(), It.IsAny<float>())).Returns((float f, float p) => MathF.Pow(f, p));
		MockMathfPowHelper.Instance = powHelper.Object;
	}

	public void Dispose()
	{
		MockMathfPowHelper.Instance = this.previousPowHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void TryRolePlayerKillTo_ReducesKillCoolAndClampsAtCombMax()
	{
		// Arrange
		PsychoKiller role = createInitializedPsycho(combResetMeeting: true, hasSelfTimer: false);
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		float initialCool = role.KillCoolTime;

		// Act
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		float coolAfter1 = role.KillCoolTime;
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		float coolAfter2 = role.KillCoolTime;
		string desc2 = role.GetFullDescription();

		// Comb max is 2 so 3rd kill doesn't reduce further
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		float coolAfter3 = role.KillCoolTime;

		// Meeting reset resets comb & killCool
		role.ResetOnMeetingStart();
		string descAfterReset = role.GetFullDescription();

		// Assert
		Assert.True(coolAfter1 < initialCool);
		Assert.True(coolAfter2 < coolAfter1);
		Assert.Equal(coolAfter2, coolAfter3, 3);
		Assert.Equal(initialCool, role.KillCoolTime, 3);
		Assert.Contains("2", desc2);
		Assert.Contains("0", descAfterReset);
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
		string desc = role.GetFullDescription();

		// Assert
		Assert.Contains("1", desc);
	}

	[Fact]
	public void Update_WithSelfTimer_CountsDownAndSelfKillsAtZero()
	{
		// Arrange
		PsychoKiller role = createInitializedPsycho(combResetMeeting: true, hasSelfTimer: true, forceRestart: true);
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		Mock<TextMeshPro> combText = new(IntPtr.Zero);
		Mock<GameObject> combGo = new(IntPtr.Zero);
		combText.SetupGet(t => t.gameObject).Returns(combGo.Object);
		Mock<TextMeshPro> timerText = new(IntPtr.Zero);
		Mock<GameObject> timerGo = new(IntPtr.Zero);
		timerText.SetupGet(t => t.gameObject).Returns(timerGo.Object);
		typeof(PsychoKiller).GetField("combCountText", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(role, combText.Object);
		typeof(PsychoKiller).GetField("timerText", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(role, timerText.Object);

		// Not started -> hides timerText
		role.Update(this.context.LocalPlayerMock.Object);

		// Start via kill, then expire timer
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		timerField.SetValue(role, 0.0f);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.Contains((byte)1, this.context.WrittenBytes);
		timerGo.Verify(g => g.SetActive(false), Times.Once);
		timerGo.Verify(g => g.SetActive(true), Times.Once);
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
