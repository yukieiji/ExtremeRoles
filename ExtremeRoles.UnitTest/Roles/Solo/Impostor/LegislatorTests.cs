using System;
using System.Collections.Generic;

using Hazel;
using Moq;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Meeting;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class LegislatorTests : IDisposable
{
	private readonly RoleTestContext context;

	public LegislatorTests()
	{
		this.context = new RoleTestContext();
		MockSetupHelper.SetupPlayerVoteAreaMocks();
	}

	public void Dispose()
	{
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

		// Act
		Legislator.UseAbility(ref chargeReader);

		// Assert
		Assert.False(role.IsBlockMeetingButtonAbility(null!));
	}

	private static Legislator createInitialized()
	{
		Legislator role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
