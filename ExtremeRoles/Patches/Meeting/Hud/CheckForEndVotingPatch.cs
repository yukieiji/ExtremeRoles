using System.Collections.Generic;
using System.Linq;
using System.Text;

using HarmonyLib;

using ExtremeRoles.GameMode;
using ExtremeRoles.Helper;
using ExtremeRoles.Module.Meeting;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.OnemanMeetingSystem;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;

namespace ExtremeRoles.Patches.Meeting.Hud;

#nullable enable

file record struct ExiledInfo(NetworkedPlayerInfo? Target, bool IsOverruled=false, ushort Nonce=0);

[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.CheckForEndVoting))]
public static class MeetingHudCheckForEndVotingPatch
{
	private readonly record struct ExiledPlayer(byte PlayerId = byte.MaxValue, int VoteNum = int.MinValue);

	public static bool Prefix(MeetingHud __instance)
	{
		if (!GameProgressSystem.IsGameNow)
		{ 
			return true;
		}

		Logging.Debug(" ----- MeetingHud.CheckForEndVoting Prefix ----- ");
		if (OnemanMeetingSystemManager.TryGetActiveSystem(out var system))
		{
			system.OverrideMeetingHudCheckForEndVoting(__instance);
		}
		else
		{
			normalMeetingVote(__instance);
		}

		return false;
	}

	private static void addVoteModRole(
		IRoleVoteModifier? role, byte rolePlayerId,
		ref SortedList<int, (IRoleVoteModifier, byte)> voteModifier)
	{
		if (role is null)
		{
			return;
		}

		int order = role.Order;
		// 同じ役職は同じ優先度になるので次の優先度になるようにセット
		while (voteModifier.ContainsKey(order))
		{
			++order;
		}
		voteModifier.Add(order, (role, rolePlayerId));
	}

	private static IReadOnlyDictionary<byte, int> calculateVote(MeetingHud instance)
	{

		RPCOperator.Call(RPCOperator.Command.CloseMeetingVoteButton);
		RPCOperator.CloseMeetingButton();

		int size = instance.playerStates.Count;
		var voteResult = new Dictionary<byte, int>(size);
		var voteTarget = new Dictionary<byte, byte>(size);

		var voteModifier = new SortedList<int, (IRoleVoteModifier, byte)>();

		foreach (var playerVoteArea in instance.playerStates)
		{
			byte playerId = playerVoteArea.PlayerId;

			// 切断されたプレイヤーは残っている状態で役職を持たない状態になるのでキーチェックはしておく
			if (ExtremeRoleManager.GameRole.ContainsKey(playerId))
			{
				// 投票をいじる役職か？
				var (voteModRole, voteAnotherRole) =
					ExtremeRoleManager.GetInterfaceCastedRole<IRoleVoteModifier>(playerId);
				addVoteModRole(voteModRole, playerId, ref voteModifier);
				addVoteModRole(voteAnotherRole, playerId, ref voteModifier);
			}

			// 投票先を全格納
			byte votedForId = playerVoteArea.VotedForId;
			voteTarget.Add(playerId, votedForId);

			if (votedForId != PlayerVoteArea.DeadVote &&
				votedForId != PlayerVoteArea.HasNotVoted &&
				votedForId != PlayerVoteArea.MissedVote)
			{
				int currentVotes;
				if (voteResult.TryGetValue(votedForId, out currentVotes))
				{
					voteResult[votedForId] = currentVotes + 1;
				}
				else
				{
					voteResult[votedForId] = 1;
				}
			}
		}

		foreach (var (role, playerId) in voteModifier.Values)
		{
			role.ModifiedVote(playerId, ref voteTarget, ref voteResult);
		}

		var result = VoteSwapSystem.Swap(voteResult);

		return result;
	}

	internal static bool IsAllPlayerVoted(IEnumerable<PlayerVoteArea> playerStates)
	{
		foreach (var ps in playerStates)
		{
			if (ps == null)
			{
				continue;
			}

			if (!(
					ps.AmDead ||
					ps.DidVote ||
					MeetingPlayerBlockChecker.IsBlocked(ps)
				))
			{
				return false;
			}
		}

		return true;
	}

	private static void normalMeetingVote(MeetingHud instance)
	{
		if (!IsAllPlayerVoted(instance.playerStates))
		{
			return;
		}

		var logger = ExtremeRolesPlugin.Logger;
		logger.LogInfo(" ----- Voteing is End ----- ");

		var voteResult = calculateVote(instance);

		bool isTie = true;
		var result = new ExiledPlayer();
		foreach (var (playerId, voteNum) in voteResult)
		{
			if (voteNum > result.VoteNum)
			{
				result = new ExiledPlayer(playerId, voteNum);
				isTie = false;
			}
			else if (voteNum == result.VoteNum)
			{
				isTie = true;
			}
		}

		var exiledInfo = instance.TryGetWinningOverrule(out var judgeOverrule, out var me, out var judgeTarget) ? 
			new ExiledInfo(
				ExtremeRoleManager.TryGetRole(judgeOverrule.OverruledPlayerId, out var role) && (
					role.IsImpostor() 
					|| 
					(
						ExtremeGameModeManager.Instance.ShipOption.Meeting.OverruleSuccessIsNeutral &&
						role.IsNeutral()
					)
				) ? 
					GameData.Instance.GetPlayerById(judgeOverrule.OverruledPlayerId) : me,
				true, judgeOverrule.OverruleNonce) :
			new ExiledInfo(GameData.Instance.AllPlayers.ToArray().FirstOrDefault(
				(NetworkedPlayerInfo v) => !isTie && v.PlayerId == result.PlayerId));

		if (exiledInfo.Target != null)
		{
			var builder = new StringBuilder();
			builder
				.AppendLine("--- Exiled Player Info ---")
				.Append(" - PlayerId:").Append(result.PlayerId).AppendLine()
				.Append(" - PlayerName:").AppendLine(exiledInfo.Target.PlayerName)
				.Append(" - IsDead:").Append(exiledInfo.Target.IsDead).AppendLine()
				.Append(" - VoteNum:").Append(result.VoteNum)
				.Append(" - IsOverruled:").Append(exiledInfo.IsOverruled)
				.Append(" - Nonce:").Append(exiledInfo.Nonce);
			logger.LogInfo(builder.ToString());
		}
		else
		{
			logger.LogInfo("Exiled Player is None!!");
		}

		var array = instance.playerStates.Select(
			x => new MeetingHud.VoterState
			{
				VoterId = x.PlayerId,
				VotedForId = x.VotedForId
			}).ToArray();

		instance.RpcVotingComplete(array, exiledInfo.Target, isTie, exiledInfo.IsOverruled, exiledInfo.Nonce);
	}
}
