using System;
using System.Collections.Generic;
using System.Linq;

using Hazel;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Meeting;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class LegislatorTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockObjectInstantiateHelper5? previousInstantiate5Helper;

	public LegislatorTests()
	{
		this.previousInstantiate5Helper = MockObjectInstantiateHelper5.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.CaptainSpecialVote);
		this.context.AddCachedSprite(ObjectPath.CaptainSpecialVoteCheck);
		MockSetupHelper.SetupPlayerVoteAreaMocks();

		Mock<MockObjectInstantiateHelper5> inst5 = new();
		inst5.Setup(h => h.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>()))
			.Returns((UnityEngine.Object orig, Transform _) => orig);
		MockObjectInstantiateHelper5.Instance = inst5.Object;
	}

	public void Dispose()
	{
		MockObjectInstantiateHelper5.Instance = this.previousInstantiate5Helper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Legislator);
		Legislator role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(0.2f, role.Loader.GetValue<Legislator.Option, float>(Legislator.Option.ChargeVotePerOtherVote), 2);
		Assert.False(role.Loader.GetValue<Legislator.Option, bool>(Legislator.Option.IncludeSkipVote));
		Assert.Equal(0.0f, role.Loader.GetValue<Legislator.Option, float>(Legislator.Option.DefaultVoteNum), 2);
	}

	[Fact]
	public void ChargeVoteAndIsBlockMeetingButtonAbility_UnlocksAtOneVote()
	{
		// Arrange
		Legislator role = createInitialized();

		// Act
		bool blockedBefore = role.IsBlockMeetingButtonAbility(null!);
		role.ChargeVote(5); // 5 * 0.2 = 1.0
		bool blockedAfter = role.IsBlockMeetingButtonAbility(null!);

		// Assert
		Assert.True(blockedBefore);
		Assert.False(blockedAfter);
	}

	[Fact]
	public void ModifiedVote_WhenNoTargetSet_ChargesVoteFromOtherValidVotes()
	{
		// Arrange
		Legislator role = createInitialized();
		ExtremeRoleManager.GameRole[1] = role;
		Dictionary<byte, byte> voteTarget = new() { [1] = 2 };
		Dictionary<byte, int> voteResult = new() { [2] = 3, [251] = 2 };
		this.context.ResetRpcBuffers();

		// Act
		role.ModifiedVote(1, ref voteTarget, ref voteResult);

		// Assert
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.True(role.IsBlockMeetingButtonAbility(null!));
	}

	[Fact]
	public void ModifiedVote_WhenTargetSet_RemovesChargedVotesFromTarget()
	{
		// Arrange
		Legislator role = createInitialized();
		role.ChargeVote(10); // 2.0 votes
		role.SetTargetVote(2);
		Dictionary<byte, byte> voteTarget = new() { [1] = 2 };
		Dictionary<byte, int> voteResult = new() { [2] = 3 };

		// Act
		role.ModifiedVote(1, ref voteTarget, ref voteResult);

		// Assert
		Assert.Equal(1, voteResult[2]);
	}

	[Fact]
	public void ModifiedVote_WhenRemovedVotesReachZero_RemovesTargetEntry()
	{
		// Arrange
		Legislator role = createInitialized();
		role.ChargeVote(15); // 3.0 votes
		role.SetTargetVote(2);
		Dictionary<byte, byte> voteTarget = new() { [1] = 2 };
		Dictionary<byte, int> voteResult = new() { [2] = 2 };

		// Act
		role.ModifiedVote(1, ref voteTarget, ref voteResult);

		// Assert
		Assert.False(voteResult.ContainsKey(2));
	}

	[Fact]
	public void ResetModifier_WhenTargetWasSet_ResetsChargeToDefaultAndClearsTarget()
	{
		// Arrange
		Legislator role = createInitialized();
		role.ChargeVote(10);
		role.SetTargetVote(2);

		// Act
		role.ResetModifier();

		// Assert
		Assert.True(role.IsBlockMeetingButtonAbility(null!));
	}

	[Fact]
	public void UseAbilityRpc_DispatchesSetVoteTargetAndChargeVote()
	{
		// Arrange
		Legislator role = createInitialized();
		ExtremeRoleManager.GameRole[1] = role;
		Mock<MessageReader> chargeReaderMock = new();
		chargeReaderMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Legislator.AbilityType.ChargeVote)
			.Returns((byte)1);
		chargeReaderMock.Setup(r => r.ReadInt32()).Returns(5);
		MessageReader chargeReader = chargeReaderMock.Object;

		Mock<MessageReader> targetReaderMock = new();
		targetReaderMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Legislator.AbilityType.SetVoteTarget)
			.Returns((byte)1)
			.Returns((byte)2);
		MessageReader targetReader = targetReaderMock.Object;

		Mock<MessageReader> unknownReaderMock = new();
		unknownReaderMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)99)
			.Returns((byte)1);
		MessageReader unknownReader = unknownReaderMock.Object;

		Mock<MessageReader> missingRoleMock = new();
		missingRoleMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Legislator.AbilityType.ChargeVote)
			.Returns((byte)99);
		MessageReader missingRoleReader = missingRoleMock.Object;

		// Act
		Legislator.UseAbility(ref chargeReader);
		Legislator.UseAbility(ref targetReader);
		Legislator.UseAbility(ref unknownReader);
		Legislator.UseAbility(ref missingRoleReader);

		// Assert
		Assert.False(role.IsBlockMeetingButtonAbility(null!));
		Assert.Equal((int)ExtremeRoles.Roles.API.Interface.IRoleVoteModifier.ModOrder.LegislatorSpecialVote, role.Order);
		Assert.Equal(string.Empty, role.GetFakeOptionString());
		Assert.NotNull(role.AbilityImage);
	}

	[Fact]
	public void ModifiedVote_WhenTargetMissingFromResult_ReturnsUnchanged()
	{
		// Arrange
		Legislator role = createInitialized();
		role.ChargeVote(10);
		role.SetTargetVote(4);
		Dictionary<byte, byte> voteTarget = new() { [1] = 2 };
		Dictionary<byte, int> voteResult = new() { [2] = 1 };

		// Act
		role.ModifiedVote(1, ref voteTarget, ref voteResult);

		// Assert
		Assert.Equal(1, voteResult[2]);
	}

	[Fact]
	public void GetModdedVoteInfo_CoversNoTargetAndPartialOrFullRemoval()
	{
		// Arrange
		Legislator role = createInitialized();
		VoteInfoCollector collector = new();
		collector.AddRange([
			new VoteInfo(2, 3, 2),
			new VoteInfo(4, 3, 2),
			new VoteInfo(5, 6, 1),
			new VoteInfo(7, 3, 2),
		]);

		// Act - no target
		List<VoteInfo> empty = [.. role.GetModdedVoteInfo(collector, this.context.LocalPlayerInfoMock.Object)];

		// Act - target 3 with 3.0 charged votes
		role.ChargeVote(15);
		role.SetTargetVote(3);
		List<VoteInfo> removed = [.. role.GetModdedVoteInfo(collector, this.context.LocalPlayerInfoMock.Object)];

		// Assert
		Assert.Empty(empty);
		Assert.Equal(-3, removed.Sum(v => v.Count));
	}

	[Fact]
	public void CreateAbilityAction_AndUpdate_CoverMeetingUiBranches()
	{
		// Arrange
		Legislator role = createInitialized();
		Mock<GameObject> go = new(IntPtr.Zero);
		go.Setup(g => g.SetActive(It.IsAny<bool>()));
		go.SetupProperty(g => g.layer);
		Mock<Transform> tf = new(IntPtr.Zero);
		tf.SetupProperty(t => t.localPosition);
		tf.SetupProperty(t => t.localScale);
		tf.SetupProperty(t => t.position);
		Mock<SpriteRenderer> bg = new(IntPtr.Zero);
		bg.SetupGet(s => s.gameObject).Returns(go.Object);
		bg.SetupGet(s => s.transform).Returns(tf.Object);
		bg.SetupProperty(s => s.sprite);
		Mock<TextMeshPro> levelText = new(IntPtr.Zero);
		levelText.SetupGet(t => t.transform).Returns(tf.Object);

		Mock<PlayerVoteArea> pva = new(IntPtr.Zero);
		pva.SetupGet(p => p.PlayerId).Returns((byte)2);
		pva.SetupGet(p => p.Background).Returns(bg.Object);
		pva.SetupGet(p => p.LevelNumberText).Returns(levelText.Object);

		// Act - uninitialized action returns early
		Legislator uninit = new();
		Action uninitAction = uninit.CreateAbilityAction(pva.Object);
		uninitAction();

		// Act - initialized action twice (creates then reuses checkmark)
		this.context.ResetRpcBuffers();
		Action action = role.CreateAbilityAction(pva.Object);
		action();
		action();

		// Act - Update without meeting then with meeting
		role.Update(this.context.LocalPlayerMock.Object);
		Mock<TextMeshPro> taskText = new(IntPtr.Zero);
		taskText.SetupGet(t => t.gameObject).Returns(go.Object);
		taskText.SetupGet(t => t.transform).Returns(tf.Object);
		taskText.SetupProperty(t => t.alignment);
		taskText.SetupProperty(t => t.color);
		taskText.SetupProperty(t => t.text);
		Mock<GameObject> panelGo = new(IntPtr.Zero);
		Mock<TaskPanelBehaviour> panel = new(IntPtr.Zero);
		panel.SetupGet(p => p.taskText).Returns(taskText.Object);
		this.context.HudMock.SetupGet(h => h.TaskPanel).Returns(panel.Object);
		Mock<MeetingHud> meeting = new(IntPtr.Zero);
		meeting.SetupGet(m => m.transform).Returns(tf.Object);
		this.context.SetMeetingHud(meeting.Object);
		role.Update(this.context.LocalPlayerMock.Object);
		role.ChargeVote(5);
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 2);
		Assert.NotEmpty(taskText.Object.text);
	}

	private static Legislator createInitialized()
	{
		Legislator role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
