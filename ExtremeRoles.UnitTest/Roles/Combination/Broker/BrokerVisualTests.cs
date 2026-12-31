using System;
using System.Collections.Generic;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles.Combination.Broker;

using UnityObject = UnityEngine.Object;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination.Broker;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class BrokerVisualTests : IDisposable
{
	private static readonly FieldInfo playerIconsField = typeof(BrokerVisual)
		.GetField("playerIcons", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo shownTargetIdField = typeof(BrokerVisual)
		.GetField("shownTargetId", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo arrowUpdateTimerField = typeof(BrokerVisual)
		.GetField("arrowUpdateTimer", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo targetArrowField = typeof(BrokerVisual)
		.GetField("targetArrow", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly MockObjectDestroyHelper2? previousDestroyHelper;
	private readonly List<UnityObject> destroyedObjects = [];

	public BrokerVisualTests()
	{
		this.previousDestroyHelper = MockObjectDestroyHelper2.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.SetupArrowTemplate();
			Mock<MockObjectDestroyHelper2> destroyMock = new();
			destroyMock.Setup(d => d.Invoke(It.IsAny<UnityObject>()))
				.Callback((UnityObject obj) => this.destroyedObjects.Add(obj));
			MockObjectDestroyHelper2.Instance = destroyMock.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockObjectDestroyHelper2.Instance = this.previousDestroyHelper!;
		this.context.Dispose();
	}

	private static BrokerConfig createConfig(bool isShowArrow, float arrowUpdateCycle)
	{
		return new BrokerConfig(
			WantedRange: 2.0f,
			IsExcludeFakeImpostor: true,
			KillCoolReduceTime: 5.0f,
			AbilityCoolReduceTime: 5.0f,
			AddAbilityCount: 0,
			IsShowArrow: isShowArrow,
			ArrowUpdateCycle: arrowUpdateCycle);
	}

	private static (Mock<GameObject> poolGo, Mock<PoolablePlayer> pool, Mock<AspectPosition> aspect, List<bool> activeCalls)
		createPoolablePlayerMock(bool hasExistingAspectPosition)
	{
		List<bool> activeCalls = [];
		Mock<Transform> tf = new(IntPtr.Zero);
		tf.SetupProperty(t => t.localPosition);
		tf.SetupProperty(t => t.localScale);
		tf.Setup(t => t.SetParent(It.IsAny<Transform>()));

		Mock<AspectPosition> aspect = new(IntPtr.Zero);
		aspect.SetupProperty(a => a.Alignment);
		aspect.SetupProperty(a => a.anchorPoint);
		aspect.SetupProperty(a => a.DistanceFromEdge);
		aspect.Setup(a => a.AdjustPosition());

		Mock<GameObject> poolGo = new(IntPtr.Zero);
		poolGo.Setup(g => g.SetActive(It.IsAny<bool>())).Callback((bool value) => activeCalls.Add(value));
		poolGo.Setup(g => g.AddComponent<AspectPosition>()).Returns(aspect.Object);

		Mock<PoolablePlayer> pool = new(IntPtr.Zero);
		pool.SetupGet(p => p.gameObject).Returns(poolGo.Object);
		pool.SetupGet(p => p.transform).Returns(tf.Object);

		AspectPosition outAspect = aspect.Object;
		pool.Setup(p => p.TryGetComponent<AspectPosition>(out outAspect)).Returns(hasExistingAspectPosition);

		return (poolGo, pool, aspect, activeCalls);
	}

	[Fact]
	public void GetRolePlayerNameTag_ForCurrentTarget_ReturnsTargetTag()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 5, 2);
		BrokerVisual visual = new(new BrokerStatusModel(createConfig(false, 10.0f), system));

		// Act
		string tag = visual.GetRolePlayerNameTag(1, 5);

		// Assert
		Assert.Contains(BrokerVisual.TargetTag, tag);
	}

	[Fact]
	public void GetRolePlayerNameTag_ForNonTarget_ReturnsEmpty()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 5, 2);
		BrokerVisual visual = new(new BrokerStatusModel(createConfig(false, 10.0f), system));

		// Act
		string tag = visual.GetRolePlayerNameTag(1, 6);

		// Assert
		Assert.Equal(string.Empty, tag);
	}

	[Theory]
	[InlineData(false, 0.45f)]
	[InlineData(true, 1.15f)]
	public void Update_WithAliveTarget_ShowsIconWithExpectedOffset(bool hasBountyHunter, float expectedX)
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 2, 1);
		BrokerVisual visual = new(new BrokerStatusModel(createConfig(false, 10.0f), system));
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(3.0f, 4.0f, 0.0f), false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		var (_, pool2, aspect2, active2) = createPoolablePlayerMock(false);
		playerIconsField.SetValue(visual, new Dictionary<byte, PoolablePlayer>
		{
			[2] = pool2.Object,
		});

		// Act
		visual.Update(1, 0.1f, hasBountyHunter);

		// Assert
		Assert.Equal([true], active2);
		Assert.Equal(expectedX, aspect2.Object.DistanceFromEdge.x, precision: 4);
		Assert.Equal(0.35f, aspect2.Object.DistanceFromEdge.y, precision: 4);
	}

	[Fact]
	public void Update_WhenAspectPositionAlreadyExists_UpdatesDistanceFromEdge()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 2, 1);
		BrokerVisual visual = new(new BrokerStatusModel(createConfig(false, 10.0f), system));
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		var (_, pool2, aspect2, _) = createPoolablePlayerMock(true);
		aspect2.Object.DistanceFromEdge = new Vector3(0.45f, 0.35f, 0.0f);
		playerIconsField.SetValue(visual, new Dictionary<byte, PoolablePlayer>
		{
			[2] = pool2.Object,
		});

		// Act
		visual.Update(1, 0.1f, true);

		// Assert
		Assert.Equal(1.15f, aspect2.Object.DistanceFromEdge.x, precision: 4);
		Assert.Equal(0.35f, aspect2.Object.DistanceFromEdge.y, precision: 4);
	}

	[Fact]
	public void Update_WhenSameTargetUpdatedAgain_DoesNotCallSetActiveRedundantly()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 2, 1);
		BrokerVisual visual = new(new BrokerStatusModel(createConfig(false, 10.0f), system));
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		var (_, pool2, _, active2) = createPoolablePlayerMock(false);
		playerIconsField.SetValue(visual, new Dictionary<byte, PoolablePlayer>
		{
			[2] = pool2.Object,
		});
		visual.Update(1, 0.1f, false);

		// Act
		visual.Update(1, 0.1f, false);

		// Assert
		Assert.Equal([true], active2);
	}

	[Fact]
	public void Update_WhenIconNotRegistered_LeavesShownTargetIdNull()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 2, 1);
		BrokerVisual visual = new(new BrokerStatusModel(createConfig(false, 10.0f), system));
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p2.Object);

		// Act
		visual.Update(1, 0.1f, false);
		byte? shownId = (byte?)shownTargetIdField.GetValue(visual);

		// Assert
		Assert.Null(shownId);
	}

	[Fact]
	public void Update_WhenNoTargetSet_HidesPreviousDisplay()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 2, 1);
		BrokerVisual visual = new(new BrokerStatusModel(createConfig(false, 10.0f), system));
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		var (_, pool2, _, active2) = createPoolablePlayerMock(false);
		playerIconsField.SetValue(visual, new Dictionary<byte, PoolablePlayer>
		{
			[2] = pool2.Object,
		});
		visual.Update(1, 0.1f, false);
		system.ClearTarget(1);

		// Act
		visual.Update(1, 0.1f, false);

		// Assert
		Assert.Equal([true, false], active2);
	}

	[Fact]
	public void Update_WhenArrowCycleExpires_ResetsArrowUpdateTimer()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 2, 1);
		BrokerVisual visual = new(new BrokerStatusModel(createConfig(true, 10.0f), system));
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(1.0f, 0.0f, 0.0f), false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		visual.Update(1, 0.1f, false);

		// Act
		visual.Update(1, 10.5f, false);
		float timer = (float)arrowUpdateTimerField.GetValue(visual)!;

		// Assert
		Assert.Equal(10.0f, timer, precision: 4);
	}

	[Fact]
	public void Update_WhenTargetSwitches_HidesPreviousIconAndResetsArrowTimer()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 2, 1);
		BrokerVisual visual = new(new BrokerStatusModel(createConfig(true, 10.0f), system));
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "T1", new Vector3(1.0f, 0.0f, 0.0f), false, false);
		var (p3, _) = RoleTestContext.CreatePlayerMock(3, "T2", new Vector3(5.0f, 0.0f, 0.0f), false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		PlayerCache.AddPlayerControl(p3.Object);
		var (_, pool2, _, active2) = createPoolablePlayerMock(false);
		var (_, pool3, _, active3) = createPoolablePlayerMock(false);
		playerIconsField.SetValue(visual, new Dictionary<byte, PoolablePlayer>
		{
			[2] = pool2.Object,
			[3] = pool3.Object,
		});
		visual.Update(1, 0.1f, false);
		visual.Update(1, 2.0f, false);
		system.SetTarget(1, 3, 1);

		// Act
		visual.Update(1, 0.1f, false);
		float timerAfterSwitch = (float)arrowUpdateTimerField.GetValue(visual)!;

		// Assert
		Assert.Equal(10.0f, timerAfterSwitch, precision: 4);
		Assert.Equal([true, false], active2);
		Assert.Equal([true], active3);
	}

	[Fact]
	public void Update_WhenTargetBecomesDead_ClearsTargetAndDoesNotShowIcon()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 2, 1);
		BrokerVisual visual = new(new BrokerStatusModel(createConfig(true, 10.0f), system));
		var (deadP2, _) = RoleTestContext.CreatePlayerMock(2, "DeadTarget", Vector3.zero, true, false);
		PlayerCache.AddPlayerControl(deadP2.Object);
		var (_, pool2, _, active2) = createPoolablePlayerMock(false);
		playerIconsField.SetValue(visual, new Dictionary<byte, PoolablePlayer>
		{
			[2] = pool2.Object,
		});

		// Act
		visual.Update(1, 0.1f, false);
		bool existsAfter = system.TryGetTarget(1, out _);

		// Assert
		Assert.False(existsAfter);
		Assert.Empty(active2);
	}

	[Fact]
	public void Update_WhenTargetMissingFromCache_ClearsTarget()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 99, 1);
		BrokerVisual visual = new(new BrokerStatusModel(createConfig(false, 10.0f), system));

		// Act
		visual.Update(1, 0.1f, false);
		bool existsAfter = system.TryGetTarget(1, out _);

		// Assert
		Assert.False(existsAfter);
	}

	[Fact]
	public void OnMeetingStart_HidesIconAndResetsArrowTimer()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 2, 1);
		BrokerVisual visual = new(new BrokerStatusModel(createConfig(true, 10.0f), system));
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(1.0f, 2.0f, 0.0f), false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		var (_, pool2, _, active2) = createPoolablePlayerMock(false);
		playerIconsField.SetValue(visual, new Dictionary<byte, PoolablePlayer>
		{
			[2] = pool2.Object,
		});
		visual.Update(1, 0.1f, false);

		// Act
		visual.OnMeetingStart();
		float timerAfterStart = (float)arrowUpdateTimerField.GetValue(visual)!;

		// Assert
		Assert.Equal(0.0f, timerAfterStart, precision: 4);
		Assert.Equal([true, false], active2);
	}

	[Fact]
	public void OnMeetingEnd_ResetsArrowUpdateTimer()
	{
		// Arrange
		BrokerSystem system = new();
		BrokerVisual visual = new(new BrokerStatusModel(createConfig(true, 10.0f), system));
		arrowUpdateTimerField.SetValue(visual, 7.5f);

		// Act
		visual.OnMeetingEnd();
		float timerAfterEnd = (float)arrowUpdateTimerField.GetValue(visual)!;

		// Assert
		Assert.Equal(0.0f, timerAfterEnd, precision: 4);
	}

	[Fact]
	public void CleanUp_WithIconsAndArrow_DestroysIconObjectsAndClearsResources()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 2, 1);
		BrokerVisual visual = new(new BrokerStatusModel(createConfig(true, 10.0f), system));
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(1.0f, 2.0f, 0.0f), false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		var (poolGo2, pool2, _, active2) = createPoolablePlayerMock(false);
		playerIconsField.SetValue(visual, new Dictionary<byte, PoolablePlayer>
		{
			[2] = pool2.Object,
		});
		visual.Update(1, 0.1f, false);

		// Act
		visual.CleanUp();
		Dictionary<byte, PoolablePlayer> iconsAfterClean =
			(Dictionary<byte, PoolablePlayer>)playerIconsField.GetValue(visual)!;
		object? arrowAfterClean = targetArrowField.GetValue(visual);

		// Assert
		Assert.Equal([true, false], active2);
		Assert.Contains(poolGo2.Object, this.destroyedObjects);
		Assert.Empty(iconsAfterClean);
		Assert.Null(arrowAfterClean);
	}

	[Fact]
	public void CleanUp_WithoutArrow_DestroysIconObjectsAndClearsDictionary()
	{
		// Arrange
		BrokerSystem system = new();
		BrokerVisual visual = new(new BrokerStatusModel(createConfig(false, 10.0f), system));
		var (poolGo2, pool2, _, _) = createPoolablePlayerMock(false);
		playerIconsField.SetValue(visual, new Dictionary<byte, PoolablePlayer>
		{
			[2] = pool2.Object,
		});

		// Act
		visual.CleanUp();
		Dictionary<byte, PoolablePlayer> iconsAfterClean =
			(Dictionary<byte, PoolablePlayer>)playerIconsField.GetValue(visual)!;

		// Assert
		Assert.Contains(poolGo2.Object, this.destroyedObjects);
		Assert.Empty(iconsAfterClean);
	}
}
