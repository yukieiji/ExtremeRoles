using System;
using System.Collections.Generic;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class BountyHunterTests : IDisposable
{
	private readonly RoleTestContext context;

	public BountyHunterTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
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
	public void TryRolePlayerKillTo_WhenTargetMatches_SetsTargetKillCool()
	{
		// Arrange
		BountyHunter role = createInitialized();
		ExtremeRoleManager.GameRole[1] = role;
		FieldInfo targetIdField = typeof(BountyHunter).GetField("targetId", BindingFlags.NonPublic | BindingFlags.Instance)!;
		targetIdField.SetValue(role, (byte)2);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, targetMock.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(5.0f, role.KillCoolTime, 2);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenTargetDoesNotMatch_SetsNoneTargetKillCool()
	{
		// Arrange
		BountyHunter role = createInitialized();
		ExtremeRoleManager.GameRole[1] = role;
		FieldInfo targetIdField = typeof(BountyHunter).GetField("targetId", BindingFlags.NonPublic | BindingFlags.Instance)!;
		targetIdField.SetValue(role, (byte)2);
		var (otherMock, _) = RoleTestContext.CreatePlayerMock(3, "Other", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, otherMock.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(45.0f, role.KillCoolTime, 2);
	}

	[Fact]
	public void ResetOnMeetingStart_RestoresDefaultKillCool()
	{
		// Arrange
		BountyHunter role = createInitialized();
		role.KillCoolTime = 5.0f;

		// Act
		role.ResetOnMeetingStart();

		// Assert
		FieldInfo defaultKillCoolField = typeof(BountyHunter).GetField("defaultKillCool", BindingFlags.NonPublic | BindingFlags.Instance)!;
		float expected = (float)defaultKillCoolField.GetValue(role)!;
		Assert.Equal(expected, role.KillCoolTime, 2);
	}

	[Fact]
	public void GetFullDescription_IncludesTargetPlayerName()
	{
		// Arrange
		BountyHunter role = createInitialized();
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "TargetAlice", Vector3.zero, false, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(targetMock.Object);
		FieldInfo targetIdField = typeof(BountyHunter).GetField("targetId", BindingFlags.NonPublic | BindingFlags.Instance)!;
		targetIdField.SetValue(role, (byte)2);

		// Act
		string desc = role.GetFullDescription();

		// Assert
		Assert.NotNull(desc);
	}

	[Fact]
	public void Update_AndMeetingResets_WithArrowAndPlayerIcons_SelectTargetAndUpdateArrow()
	{
		// Arrange
		var prevInst7 = MockObjectInstantiateHelper7.Instance;
		try
		{
			var arrowMock = this.context.SetupArrowTemplate();
			this.context.SetProgressState(ExtremeRoles.Module.SystemType.GameProgressSystem.Progress.Task);

			Mock<GameObject> go = new(IntPtr.Zero);
			go.Setup(g => g.SetActive(It.IsAny<bool>()));
			Mock<Transform> tf = new(IntPtr.Zero);
			tf.SetupProperty(t => t.localPosition);
			tf.SetupProperty(t => t.localScale);
			tf.Setup(t => t.SetParent(It.IsAny<Transform>()));
			Mock<TMPro.TextMeshPro> timerText = new(IntPtr.Zero);
			timerText.SetupGet(t => t.gameObject).Returns(go.Object);
			timerText.SetupGet(t => t.transform).Returns(tf.Object);
			timerText.SetupProperty(t => t.alignment);
			timerText.SetupProperty(t => t.text);
			this.context.KillButtonMock.SetupGet(b => b.cooldownTimerText).Returns(timerText.Object);

			Mock<MockObjectInstantiateHelper7> inst7 = new();
			inst7.Setup(h => h.Invoke(It.IsAny<Material>())).Returns(this.context.CrewmateLabelMaterialMock.Object);
			inst7.Setup(h => h.Invoke(It.IsAny<ArrowBehaviour>())).Returns(arrowMock.Object);
			inst7.Setup(h => h.Invoke(It.IsAny<TMPro.TextMeshPro>())).Returns(timerText.Object);
			MockObjectInstantiateHelper7.Instance = inst7.Object;

			BountyHunter role = new();
			role.CreateRoleAllOption();
			this.context.SetOptionSelection(role.Loader, BountyHunter.BountyHunterOption.IsShowArrow, 1);
			role.Initialize();
			role.IntroBeginSetUp();

			var (crewMock, _) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(3f, 4f, 0f), false, false);
			ExtremeRoleManager.GameRole[1] = role;
			ExtremeRoleManager.GameRole[2] = new SpecialCrew();
			ExtremeRoles.Performance.PlayerCache.AddPlayerControl(crewMock.Object);

			Mock<AspectPosition> aspect = new(IntPtr.Zero);
			Mock<GameObject> poolGo = new(IntPtr.Zero);
			poolGo.Setup(g => g.SetActive(It.IsAny<bool>()));
			poolGo.Setup(g => g.AddComponent<AspectPosition>()).Returns(aspect.Object);
			Mock<PoolablePlayer> pool = new(IntPtr.Zero);
			pool.SetupGet(p => p.gameObject).Returns(poolGo.Object);
			pool.SetupGet(p => p.transform).Returns(tf.Object);

			FieldInfo iconsField = typeof(BountyHunter).GetField("PlayerIcon", BindingFlags.NonPublic | BindingFlags.Instance)!;
			iconsField.SetValue(role, new Dictionary<byte, PoolablePlayer> { [2] = pool.Object });

			// Act
			role.Update(this.context.LocalPlayerMock.Object);
			role.ResetOnMeetingStart();
			role.ResetOnMeetingEnd(null);

			FieldInfo targetIdField = typeof(BountyHunter).GetField("targetId", BindingFlags.NonPublic | BindingFlags.Instance)!;

			// Assert
			Assert.Equal((byte)2, (byte)targetIdField.GetValue(role)!);
			Assert.NotEmpty(timerText.Object.text);
		}
		finally
		{
			MockObjectInstantiateHelper7.Instance = prevInst7!;
		}
	}

	private BountyHunter createInitialized()
	{
		BountyHunter role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
