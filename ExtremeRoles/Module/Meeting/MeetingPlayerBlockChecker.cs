using ExtremeRoles.Module.SystemType.Roles;

#nullable enable

namespace ExtremeRoles.Module.Meeting;

public static class MeetingPlayerBlockChecker
{
	public static bool IsBlocked(byte playerId)
	{
		if (MonikaTrashSystem.TryGet(out var monikaSystem) &&
			monikaSystem.InvalidPlayer(playerId))
		{
			return true;
		}

		if (BlackmailerSystem.TryGet(out var blackmailerSystem) &&
			blackmailerSystem.IsBlackmailed(playerId))
		{
			return true;
		}

		return false;
	}

	public static bool IsBlocked(PlayerControl? player)
	{
		return player != null && IsBlocked(player.PlayerId);
	}

	public static bool IsBlocked(PlayerVoteArea? pva)
	{
		return pva != null && IsBlocked(pva.PlayerId);
	}
}
