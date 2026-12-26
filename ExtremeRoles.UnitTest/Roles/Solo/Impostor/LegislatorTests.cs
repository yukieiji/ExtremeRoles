using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using Hazel;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Meeting;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class LegislatorTests : IDisposable
{
	private static readonly FieldInfo meetingVoteTextField = typeof(Legislator)
		.GetField("meetingVoteText", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo voteCheckMarkField = typeof(Legislator)
		.GetField("voteCheckMark", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly MockObjectInstantiateHelper5? previousInstantiate5Helper;
	private readonly InnerNet.MockPlayerIdop_ImplicitHelper? previousPlayerIdToByte;
	private readonly InnerNet.MockPlayerIdop_ImplicitHelper2? previousByteToPlayerId;

	public LegislatorTests()
	{
		this.previousInstantiate5Helper = MockObjectInstantiateHelper5.Instance;
		this.previousPlayerIdToByte = InnerNet.MockPlayerIdop_ImplicitHelper.Instance;
		this.previousByteToPlayerId = InnerNet.MockPlayerIdop_ImplicitHelper2.Instance;
		this.context = new RoleTestContext();
		try
		{
			Mock<InnerNet.MockPlayerIdop_ImplicitHelper> idToByte = new();
			idToByte.Setup(h => h.Invoke(It.IsAny<InnerNet.PlayerId>())).Returns((InnerNet.PlayerId id) => id.Value);
			InnerNet.MockPlayerIdop_ImplicitHelper.Instance = idToByte.Object;
			Mock<InnerNet.MockPlayerIdop_ImplicitHelper2> byteToId = new();
			byteToId.Setup(h => h.Invoke(It.IsAny<byte>())).Returns(createPlayerId);
			InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = byteToId.Object;
			this.context.AddCachedSprite(ObjectPath.CaptainSpecialVote);
			this.context.AddCachedSprite(ObjectPath.CaptainSpecialVoteCheck);
			MockSetupHelper.SetupPlayerVoteAreaMocks();

			Mock<MockObjectInstantiateHelper5> inst5 = new();
			inst5.Setup(h => h.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>()))
				.Returns((UnityEngine.Object orig, Transform _) => orig);
			MockObjectInstantiateHelper5.Instance = inst5.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		InnerNet.MockPlayerIdop_ImplicitHelper.Instance = this.previousPlayerIdToByte!;
		InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = this.previousByteToPlayerId!;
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
	public void IsBlockMeetingButtonAbility_WhenBelowOneVote_ReturnsTrue()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(null!);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void ChargeVote_AtOneVote_UnlocksMeetingButton()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);

		// Act
		role.ChargeVote(5);

		// Assert
		bool blocked = role.IsBlockMeetingButtonAbility(null!);
		Assert.False(blocked);
	}

	[Fact]
	public void ModifiedVote_WhenNoTargetSetAndIncludeSkipFalse_ChargesOnlyValidOtherVotes()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
		ExtremeRoleManager.GameRole[1] = role;
		Dictionary<byte, byte> voteTarget = new() { [1] = 2 };
		Dictionary<byte, int> voteResult = new() { [2] = 3, [PlayerVoteArea.SkippedVote] = 2 };
		this.context.ResetRpcBuffers();

		// Act
		role.ModifiedVote(1, ref voteTarget, ref voteResult);

		// Assert
		byte[] expectedBytes = [(byte)Legislator.AbilityType.ChargeVote, (byte)1];
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
		Assert.True(role.IsBlockMeetingButtonAbility(null!));
	}

	[Fact]
	public void ModifiedVote_WhenIncludeSkipTrue_IncludesSkipVotesInCharge()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: true);
		ExtremeRoleManager.GameRole[1] = role;
		Dictionary<byte, byte> voteTarget = new() { [1] = 2 };
		Dictionary<byte, int> voteResult = new() { [2] = 3, [PlayerVoteArea.SkippedVote] = 2 };
		this.context.ResetRpcBuffers();

		// Act
		role.ModifiedVote(1, ref voteTarget, ref voteResult);

		// Assert
		byte[] expectedBytes = [(byte)Legislator.AbilityType.ChargeVote, (byte)1];
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
		Assert.False(role.IsBlockMeetingButtonAbility(null!));
	}

	[Fact]
	public void ModifiedVote_WhenLocalVoteInvalid_DoesNotChargeVote()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
		Dictionary<byte, byte> voteTarget = new() { [1] = PlayerVoteArea.SkippedVote };
		Dictionary<byte, int> voteResult = new() { [2] = 5 };
		this.context.ResetRpcBuffers();

		// Act
		role.ModifiedVote(1, ref voteTarget, ref voteResult);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
		Assert.True(role.IsBlockMeetingButtonAbility(null!));
	}

	[Fact]
	public void ModifiedVote_WhenLocalVoteMissing_DoesNotChargeVote()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
		Dictionary<byte, byte> voteTarget = [];
		Dictionary<byte, int> voteResult = new() { [2] = 5 };
		this.context.ResetRpcBuffers();

		// Act
		role.ModifiedVote(1, ref voteTarget, ref voteResult);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
		Assert.True(role.IsBlockMeetingButtonAbility(null!));
	}

	[Fact]
	public void ModifiedVote_WhenTargetSet_RemovesChargedVotesFromTarget()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
		role.ChargeVote(10);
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
		Legislator role = createInitialized(includeSkip: false);
		role.ChargeVote(15);
		role.SetTargetVote(2);
		Dictionary<byte, byte> voteTarget = new() { [1] = 2 };
		Dictionary<byte, int> voteResult = new() { [2] = 2 };

		// Act
		role.ModifiedVote(1, ref voteTarget, ref voteResult);

		// Assert
		Assert.False(voteResult.ContainsKey(2));
	}

	[Fact]
	public void ModifiedVote_WhenTargetMissingFromResult_ReturnsUnchanged()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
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
	public void ResetModifier_WhenTargetWasSet_ResetsChargeToDefaultAndClearsTarget()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
		role.ChargeVote(10);
		role.SetTargetVote(2);

		// Act
		role.ResetModifier();

		// Assert
		Assert.True(role.IsBlockMeetingButtonAbility(null!));
	}

	[Fact]
	public void UseAbilityRpc_ChargeVote_ChargesVotes()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
		ExtremeRoleManager.GameRole[1] = role;
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Legislator.AbilityType.ChargeVote)
			.Returns((byte)1);
		readerMock.Setup(r => r.ReadInt32()).Returns(5);
		MessageReader reader = readerMock.Object;

		// Act
		Legislator.UseAbility(ref reader);

		// Assert
		Assert.False(role.IsBlockMeetingButtonAbility(null!));
		Assert.Equal((int)IRoleVoteModifier.ModOrder.LegislatorSpecialVote, role.Order);
		Assert.Equal(string.Empty, role.GetFakeOptionString());
		Assert.NotNull(role.AbilityImage);
	}

	[Fact]
	public void UseAbilityRpc_SetVoteTarget_SetsRemoveTarget()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
		role.ChargeVote(10);
		ExtremeRoleManager.GameRole[1] = role;
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Legislator.AbilityType.SetVoteTarget)
			.Returns((byte)1)
			.Returns((byte)2);
		MessageReader reader = readerMock.Object;

		// Act
		Legislator.UseAbility(ref reader);

		// Assert
		Dictionary<byte, byte> voteTarget = new() { [1] = 2 };
		Dictionary<byte, int> voteResult = new() { [2] = 3 };
		role.ModifiedVote(1, ref voteTarget, ref voteResult);
		Assert.Equal(1, voteResult[2]);
	}

	[Fact]
	public void UseAbilityRpc_UnknownType_LeavesStateUnchanged()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
		ExtremeRoleManager.GameRole[1] = role;
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)99)
			.Returns((byte)1);
		MessageReader reader = readerMock.Object;

		// Act
		Legislator.UseAbility(ref reader);

		// Assert
		Assert.True(role.IsBlockMeetingButtonAbility(null!));
	}

	[Fact]
	public void UseAbilityRpc_MissingRole_LeavesRegisteredRoleUnchanged()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
		ExtremeRoleManager.GameRole[1] = role;
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Legislator.AbilityType.ChargeVote)
			.Returns((byte)99);
		MessageReader reader = readerMock.Object;

		// Act
		Legislator.UseAbility(ref reader);

		// Assert
		Assert.True(role.IsBlockMeetingButtonAbility(null!));
	}

	[Fact]
	public void GetModdedVoteInfo_WhenNoTarget_ReturnsEmpty()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
		VoteInfoCollector collector = new();
		collector.AddRange([new VoteInfo(2, 3, 2)]);

		// Act
		List<VoteInfo> result = [.. role.GetModdedVoteInfo(collector, this.context.LocalPlayerInfoMock.Object)];

		// Assert
		Assert.Empty(result);
	}

	[Fact]
	public void GetModdedVoteInfo_WhenTargetSet_RemovesExpectedVoteCount()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
		VoteInfoCollector collector = new();
		collector.AddRange([
			new VoteInfo(2, 3, 2),
			new VoteInfo(4, 3, 2),
			new VoteInfo(5, 6, 1),
			new VoteInfo(7, 3, 2),
		]);
		role.ChargeVote(15);
		role.SetTargetVote(3);

		// Act
		List<VoteInfo> removed = [.. role.GetModdedVoteInfo(collector, this.context.LocalPlayerInfoMock.Object)];

		// Assert
		Assert.Equal(-3, removed.Sum(v => v.Count));
	}

	[Fact]
	public void CreateAbilityAction_WhenUninitialized_DoesNotSendRpc()
	{
		// Arrange
		Legislator uninit = new();
		var (pva, _, _) = createPlayerVoteAreaMock(2);
		Action action = uninit.CreateAbilityAction(pva.Object);
		this.context.ResetRpcBuffers();

		// Act
		action();

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void CreateAbilityAction_WhenInitialized_SendsSetVoteTargetRpcAndCreatesCheckMark()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
		var (pva, _, _) = createPlayerVoteAreaMock(2);
		Action action = role.CreateAbilityAction(pva.Object);
		this.context.ResetRpcBuffers();

		// Act
		action();

		// Assert
		byte[] expectedBytes = [(byte)Legislator.AbilityType.SetVoteTarget, (byte)1, (byte)2];
		Dictionary<byte, SpriteRenderer> marks = (Dictionary<byte, SpriteRenderer>)voteCheckMarkField.GetValue(role)!;
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
		Assert.True(marks.ContainsKey(2));
	}

	[Fact]
	public void CreateAbilityAction_WhenCalledAgain_ReusesExistingCheckMark()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
		var (pva, _, _) = createPlayerVoteAreaMock(2);
		Action action = role.CreateAbilityAction(pva.Object);
		action();
		Dictionary<byte, SpriteRenderer> marksBefore = (Dictionary<byte, SpriteRenderer>)voteCheckMarkField.GetValue(role)!;
		SpriteRenderer firstMark = marksBefore[2];
		this.context.ResetRpcBuffers();

		// Act
		action();

		// Assert
		Dictionary<byte, SpriteRenderer> marksAfter = (Dictionary<byte, SpriteRenderer>)voteCheckMarkField.GetValue(role)!;
		Assert.Same(firstMark, marksAfter[2]);
		Assert.Equal(1, this.context.StartRpcCallCount);
	}

	[Fact]
	public void Update_WhenNoMeetingHud_DoesNotCreateVoteText()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
		this.context.SetMeetingHud(null);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Null(meetingVoteTextField.GetValue(role));
	}

	[Fact]
	public void Update_WhenMeetingHudPresent_CreatesAndUpdatesVoteText()
	{
		// Arrange
		Legislator role = createInitialized(includeSkip: false);
		role.ChargeVote(5);
		var (_, go, tf) = createPlayerVoteAreaMock(2);
		Mock<TextMeshPro> taskText = new(IntPtr.Zero);
		taskText.SetupGet(t => t.gameObject).Returns(go.Object);
		taskText.SetupGet(t => t.transform).Returns(tf.Object);
		taskText.SetupProperty(t => t.alignment);
		taskText.SetupProperty(t => t.color);
		taskText.SetupProperty(t => t.text);
		Mock<TaskPanelBehaviour> panel = new(IntPtr.Zero);
		panel.SetupGet(p => p.taskText).Returns(taskText.Object);
		this.context.HudMock.SetupGet(h => h.TaskPanel).Returns(panel.Object);
		Mock<MeetingHud> meeting = new(IntPtr.Zero);
		meeting.SetupGet(m => m.transform).Returns(tf.Object);
		this.context.SetMeetingHud(meeting.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.NotNull(meetingVoteTextField.GetValue(role));
		Assert.Equal("legislatorVoteStatus", taskText.Object.text);
	}

	private static (Mock<PlayerVoteArea> pva, Mock<GameObject> go, Mock<Transform> tf) createPlayerVoteAreaMock(byte playerId)
	{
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
		pva.SetupGet(p => p.PlayerId).Returns(createPlayerId(playerId));
		pva.SetupGet(p => p.Background).Returns(bg.Object);
		pva.SetupGet(p => p.LevelNumberText).Returns(levelText.Object);
		return (pva, go, tf);
	}

	private static InnerNet.PlayerId createPlayerId(byte id)
	{
		object boxed = (InnerNet.PlayerId)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(InnerNet.PlayerId));
		typeof(InnerNet.PlayerId).GetField("Value", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(boxed, id);
		return (InnerNet.PlayerId)boxed;
	}

	private Legislator createInitialized(bool includeSkip)
	{
		Legislator role = new();
		role.CreateRoleAllOption();
		if (includeSkip)
		{
			this.context.SetOptionSelection(role.Loader, Legislator.Option.IncludeSkipVote, 1);
		}
		role.Initialize();
		return role;
	}
}
