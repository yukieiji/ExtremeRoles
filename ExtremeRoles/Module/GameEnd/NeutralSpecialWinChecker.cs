using ExtremeRoles.Module.Interface;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;

namespace ExtremeRoles.Module.GameEnd;

public sealed class NeutralSpecialWinChecker : IGameEndChecker
{
	public bool TryCheckGameEnd(out GameOverReason reason)
	{
		reason = (GameOverReason)RoleGameOverReason.UnKnown;

		foreach (var role in ExtremeRoleManager.GameRole.Values)
		{
			if (tryCheckWinRole(role, out reason))
			{
				return true;
			}

			if (role is MultiAssignRoleBase multiRole &&
				multiRole.AnotherRole is not null &&
				tryCheckWinRole(multiRole.AnotherRole, out reason))
			{
				return true;
			}
		}

		return false;
	}

	private static bool tryCheckWinRole(SingleRoleBase role, out GameOverReason reason)
	{
		reason = (GameOverReason)RoleGameOverReason.UnKnown;

		if (!(role is IRoleWinState winState && winState.IsWin && role.IsNeutral()))
		{
			return false;
		}

		IGameEndChecker.SetWinGameContorlId(role.GameControlId);

		reason = (GameOverReason)(role.Core.Id switch
		{
			ExtremeRoleId.Alice => RoleGameOverReason.AliceKilledByImposter,
			ExtremeRoleId.TaskMaster => RoleGameOverReason.TaskMasterGoHome,
			ExtremeRoleId.Jester => RoleGameOverReason.JesterMeetingFavorite,
			ExtremeRoleId.Eater => RoleGameOverReason.EaterAllEatInTheShip,
			ExtremeRoleId.Umbrer => RoleGameOverReason.UmbrerBiohazard,
			ExtremeRoleId.Hatter => RoleGameOverReason.HatterEndlessTeaTime,
			ExtremeRoleId.Artist => RoleGameOverReason.ArtistShipToArt,
			ExtremeRoleId.Punisher => RoleGameOverReason.PunisherKilledImpostor,
			ExtremeRoleId.DeepOne => RoleGameOverReason.DeepOneBecomeGod,
			_ => RoleGameOverReason.UnKnown,
		});
		return true;
	}
}
