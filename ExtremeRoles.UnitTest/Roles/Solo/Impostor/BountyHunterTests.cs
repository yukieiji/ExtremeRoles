using System;
using System.Collections.Generic;
using System.Reflection;

using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class BountyHunterTests : IDisposable
{
	private static readonly FieldInfo targetIdField = typeof(BountyHunter)
		.GetField("targetId", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo defaultKillCoolField = typeof(BountyHunter)
		.GetField("defaultKillCool", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo iconsField = typeof(BountyHunter)
		.GetField("PlayerIcon", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo targetArrowField = typeof(BountyHunter)
		.GetField("targetArrow", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly MockObjectInstantiateHelper7? previousInst7Helper;

	public BountyHunterTests()
	{
		this.previousInst7Helper = MockObjectInstantiateHelper7.Instance;
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		MockObjectInstantiateHelper7.Instance = this.previousInst7Helper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.BountyHunter);
		BountyHunter role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(60.0f, role.Loader.GetValue<BountyHunter.BountyHunterOption, float>(BountyHunter.BountyHunterOption.TargetUpdateTime));
		Assert.Equal(5.0f, role.Loader.GetValue<BountyHunter.BountyHunterOption, float>(BountyHunter.BountyHunterOption.TargetKillCoolTime));
		Assert.Equal(45.0f, role.Loader.GetValue<BountyHunter.BountyHunterOption, float>(BountyHunter.BountyHunterOption.NoneTargetKillCoolTime));
		Assert.False(role.Loader.GetValue<BountyHunter.BountyHunterOption, bool>(BountyHunter.BountyHunterOption.IsShowArrow));
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenTargetMatches_SetsTargetKillCoolAndSwitchesTarget()
	{
		// Arrange
		BountyHunter role = createInitialized(showArrow: false);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		var (nextMock, _) = RoleTestContext.CreatePlayerMock(3, "Next", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(targetMock.Object);
		PlayerCache.AddPlayerControl(nextMock.Object);

		var (_, pool2) = createPoolablePlayerMock();
		var (_, pool3) = createPoolablePlayerMock();
		iconsField.SetValue(role, new Dictionary<byte, PoolablePlayer>
		{
			[2] = pool2.Object,
			[3] = pool3.Object,
		});
		FieldInfo timerTextField = typeof(BountyHunter).GetField("targetTimerText", BindingFlags.NonPublic | BindingFlags.Instance)!;
		timerTextField.SetValue(role, createTimerTextMock().Object);
		targetIdField.SetValue(role, (byte)2);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, targetMock.Object);

		// Assert
		byte newTargetId = (byte)targetIdField.GetValue(role)!;
		Assert.True(result);
		Assert.Equal(5.0f, role.KillCoolTime, 2);
		Assert.Equal((byte)3, newTargetId);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenTargetDoesNotMatch_SetsNoneTargetKillCool()
	{
		// Arrange
		BountyHunter role = createInitialized(showArrow: false);
		ExtremeRoleManager.GameRole[1] = role;
		targetIdField.SetValue(role, (byte)2);
		var (otherMock, _) = RoleTestContext.CreatePlayerMock(3, "Other", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, otherMock.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(45.0f, role.KillCoolTime, 2);
	}

	[Fact]
	public void ResetOnMeetingStart_RestoresDefaultKillCoolAndHidesArrowAndIcon()
	{
		// Arrange
		var (role, _, arrowMock, poolGo) = setupWithArrowAndTarget();
		role.KillCoolTime = 5.0f;
		role.Update(this.context.LocalPlayerMock.Object);
		poolGo.Invocations.Clear();

		// Act
		role.ResetOnMeetingStart();

		// Assert
		float expected = (float)defaultKillCoolField.GetValue(role)!;
		Assert.Equal(expected, role.KillCoolTime, 2);
		Assert.NotNull(targetArrowField.GetValue(role));
		Assert.NotNull(arrowMock.Object);
		poolGo.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void GetFullDescription_IncludesTargetPlayerName()
	{
		// Arrange
		this.context.TranslationMock
			.Setup(t => t.GetString("BountyHunterFullDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("{0}/{1}/{2}");
		BountyHunter role = createInitialized(showArrow: false);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "TargetAlice", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(targetMock.Object);
		targetIdField.SetValue(role, (byte)2);

		// Act
		string desc = role.GetFullDescription();

		// Assert
		Assert.Contains("TargetAlice", desc);
		Assert.Equal("5/45/TargetAlice", desc);
	}

	[Fact]
	public void Update_WhenTimerExpiresAndArrowEnabled_SelectsTargetUpdatesTimerTextAndArrow()
	{
		// Arrange
		var (role, timerText, arrowMock, _) = setupWithArrowAndTarget();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		byte selectedTargetId = (byte)targetIdField.GetValue(role)!;
		Assert.Equal((byte)2, selectedTargetId);
		Assert.NotEmpty(timerText.Object.text);
		Assert.Equal(new Vector3(3f, 4f, 0f), arrowMock.Object.target);
	}

	[Fact]
	public void ResetOnMeetingEnd_SelectsNewTargetAndActivatesArrow()
	{
		// Arrange
		var (role, _, arrowMock, poolGo) = setupWithArrowAndTarget();
		role.Update(this.context.LocalPlayerMock.Object);
		role.ResetOnMeetingStart();
		poolGo.Invocations.Clear();
		targetIdField.SetValue(role, byte.MaxValue);

		// Act
		role.ResetOnMeetingEnd(null);

		// Assert
		byte selectedTargetId = (byte)targetIdField.GetValue(role)!;
		Assert.Equal((byte)2, selectedTargetId);
		Assert.Equal(new Vector3(3f, 4f, 0f), arrowMock.Object.target);
		poolGo.Verify(g => g.SetActive(true), Times.Once);
	}

	private (BountyHunter role, Mock<TextMeshPro> timerText, Mock<ArrowBehaviour> arrowMock, Mock<GameObject> poolGo) setupWithArrowAndTarget()
	{
		var arrowMock = this.context.SetupArrowTemplate();
		this.context.SetProgressState(GameProgressSystem.Progress.Task);

		Mock<TextMeshPro> timerText = createTimerTextMock();
		this.context.KillButtonMock.SetupGet(b => b.cooldownTimerText).Returns(timerText.Object);

		Mock<MockObjectInstantiateHelper7> inst7 = new();
		inst7.Setup(h => h.Invoke(It.IsAny<Material>())).Returns(this.context.CrewmateLabelMaterialMock.Object);
		inst7.Setup(h => h.Invoke(It.IsAny<ArrowBehaviour>())).Returns(arrowMock.Object);
		inst7.Setup(h => h.Invoke(It.IsAny<TextMeshPro>())).Returns(timerText.Object);
		MockObjectInstantiateHelper7.Instance = inst7.Object;

		BountyHunter role = createInitialized(showArrow: true);
		var (crewMock, _) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(3f, 4f, 0f), false, false);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(crewMock.Object);

		var (poolGo, pool) = createPoolablePlayerMock();
		iconsField.SetValue(role, new Dictionary<byte, PoolablePlayer> { [2] = pool.Object });

		return (role, timerText, arrowMock, poolGo);
	}

	private BountyHunter createInitialized(bool showArrow)
	{
		BountyHunter role = new();
		role.CreateRoleAllOption();
		if (showArrow)
		{
			this.context.SetOptionSelection(role.Loader, BountyHunter.BountyHunterOption.IsShowArrow, 1);
		}
		role.Initialize();
		return role;
	}

	private static Mock<TextMeshPro> createTimerTextMock()
	{
		Mock<GameObject> go = new(IntPtr.Zero);
		go.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<Transform> tf = new(IntPtr.Zero);
		tf.SetupProperty(t => t.localPosition);
		tf.SetupProperty(t => t.localScale);
		tf.Setup(t => t.SetParent(It.IsAny<Transform>()));
		Mock<TextMeshPro> timerText = new(IntPtr.Zero);
		timerText.SetupGet(t => t.gameObject).Returns(go.Object);
		timerText.SetupGet(t => t.transform).Returns(tf.Object);
		timerText.SetupProperty(t => t.alignment);
		timerText.SetupProperty(t => t.text);
		return timerText;
	}

	private static (Mock<GameObject> poolGo, Mock<PoolablePlayer> pool) createPoolablePlayerMock()
	{
		Mock<Transform> tf = new(IntPtr.Zero);
		tf.SetupProperty(t => t.localPosition);
		tf.SetupProperty(t => t.localScale);
		tf.Setup(t => t.SetParent(It.IsAny<Transform>()));
		Mock<AspectPosition> aspect = new(IntPtr.Zero);
		Mock<GameObject> poolGo = new(IntPtr.Zero);
		poolGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		poolGo.Setup(g => g.AddComponent<AspectPosition>()).Returns(aspect.Object);
		Mock<PoolablePlayer> pool = new(IntPtr.Zero);
		pool.SetupGet(p => p.gameObject).Returns(poolGo.Object);
		pool.SetupGet(p => p.transform).Returns(tf.Object);
		return (poolGo, pool);
	}
}
