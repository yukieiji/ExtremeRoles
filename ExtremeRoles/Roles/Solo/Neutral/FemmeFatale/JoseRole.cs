using System;
using UnityEngine;

using ExtremeRoles.Helper;
using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption.Factory;
using ExtremeRoles.Module.CustomOption.Interfaces;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.API.Interface.Status;
using ExtremeRoles.Roles.API.Extension.State;

#nullable enable

namespace ExtremeRoles.Roles.Solo.Neutral.FemmeFatale;

public sealed class JoseRole :
	MultiAssignRoleBase,
	IRoleMurderPlayerHook,
	IRoleUpdate,
	IRoleResetMeeting
{
	public override IOptionLoader Loader { get; }
	public override IStatusModel Status => statusModel;
	private readonly JoseStatusModel statusModel;

	public JoseRole(
		byte josePlayerId,
		byte femmeFatalePlayerId,
		FemmeFataleRole femmeFatale,
		SingleRoleBase baseRole) :
		base(
			new RoleArgs(
				new RoleCore(ExtremeRoleId.Jose, baseRole.Core.Team, ColorPalette.FemmeFataleCrimson),
				createJoseRoleProp(baseRole)))
	{
		this.Loader = femmeFatale.Loader;
		this.statusModel = new JoseStatusModel(josePlayerId, femmeFatalePlayerId, femmeFatale);
		SetControlId(femmeFatale.GameControlId);

		this.HasOtherVision = baseRole.HasOtherVision;
		this.Vision = baseRole.Vision;
		this.IsApplyEnvironmentVision = baseRole.IsApplyEnvironmentVision;

		this.HasOtherKillCool = baseRole.HasOtherKillCool;
		this.KillCoolTime = baseRole.KillCoolTime;
		this.HasOtherKillRange = baseRole.HasOtherKillRange;
		this.KillRange = baseRole.KillRange;
	}

	public void HookMurderPlayer(
		PlayerControl source, PlayerControl target)
	{
		if (source.PlayerId == PlayerControl.LocalPlayer.PlayerId &&
			source.PlayerId != target.PlayerId)
		{
			this.statusModel.OnKill();
		}
	}

	public void ResetOnMeetingEnd(NetworkedPlayerInfo? exiledPlayer = null)
	{
		this.statusModel.OnMeetingEnd();
	}

	public void ResetOnMeetingStart()
	{
		this.statusModel.OnMeetingStart();
	}

	public void Update(PlayerControl rolePlayer)
	{
		this.statusModel.Update(rolePlayer, Time.deltaTime);
	}

	public static void RemoveJose(byte targetPlayerId)
	{
		if (!ExtremeRoleManager.TryGetRole(targetPlayerId, out var currentRole))
		{
			return;
		}

		if (targetPlayerId == PlayerControl.LocalPlayer.PlayerId)
		{
			if (currentRole is JoseRole jr)
			{
				jr.statusModel.Cleanup();
			}
			else if (currentRole is MultiAssignRoleBase multiJr && multiJr.AnotherRole is JoseRole anotherJr)
			{
				anotherJr.statusModel.Cleanup();
			}
		}

		if (currentRole is JoseRole joseRole)
		{
			if (joseRole.AnotherRole != null)
			{
				ExtremeRoleManager.SetNewRole(targetPlayerId, joseRole.AnotherRole);
			}
		}
		else if (currentRole is MultiAssignRoleBase multiRole && multiRole.AnotherRole is JoseRole)
		{
			multiRole.AnotherRole = null;
			multiRole.CanHasAnotherRole = true;
			ExtremeRoleManager.SetNewRole(targetPlayerId, multiRole);
		}
	}

	private static RoleProp createJoseRoleProp(SingleRoleBase role)
	{
		var prop = RoleProp.None;
		if (role.IsNeutral())
		{
			prop |= RoleProp.HasTask;
		}
		if (role.IsImpostor())
		{
			prop |= RoleProp.CanKill;
		}
		if (role.HasTask())
		{
			prop |= RoleProp.HasTask;
		}
		return prop;
	}

	protected override void CreateSpecificOption(AutoParentSetOptionCategoryFactory factory)
	{
		throw new Exception("Don't call this class method!!");
	}

	protected override void RoleSpecificInit()
	{
		throw new Exception("Don't call this class method!!");
	}
}
