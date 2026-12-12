using System;
using System.Collections.Generic;
using System.Net;

using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.GhostRoles;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

public readonly record struct VanillaButtonDto(
	string Name,
	bool IsActive,
	bool IsCoolingDown);

public readonly record struct ExRAbilityButtonDto(
	string Slot,
	string RoleName,
	string ButtonText,
	string State,
	float Timer,
	float CoolTime,
	string HotKey);

public readonly record struct DebugAbilitiesResponseDto(
	IReadOnlyList<VanillaButtonDto> VanillaButtons,
	IReadOnlyList<ExRAbilityButtonDto> ExRAbilities);

public sealed class GetAbilitiesHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		var vanilla = new List<VanillaButtonDto>();
		if (HudManager.Instance != null)
		{
			AddVanilla(vanilla, "Kill", HudManager.Instance.KillButton);
			AddVanilla(vanilla, "Report", HudManager.Instance.ReportButton);
			AddVanilla(vanilla, "Use", HudManager.Instance.UseButton);
			AddVanilla(vanilla, "Vent", HudManager.Instance.ImpostorVentButton);
			AddVanilla(vanilla, "Sabotage", HudManager.Instance.SabotageButton);
			AddVanilla(vanilla, "Ability", HudManager.Instance.AbilityButton);
			AddVanilla(vanilla, "SecondaryAbility", HudManager.Instance.SecondaryAbilityButton);
		}

		var exr = new List<ExRAbilityButtonDto>();
		if (PlayerControl.LocalPlayer != null &&
			ExtremeRoleManager.TryGetRole(PlayerControl.LocalPlayer.PlayerId, out SingleRoleBase? role))
		{
			AddExR(exr, "PrimaryAbility", role);
			if (role is MultiAssignRoleBase multi && multi.AnotherRole is not null)
			{
				AddExR(exr, "SecondaryAbility", multi.AnotherRole);
			}
		}

		var ghost = ExtremeGhostRoleManager.GetLocalPlayerGhostRole();
		if (ghost != null && ghost.Button != null)
		{
			exr.Add(new ExRAbilityButtonDto(
				"GhostAbility",
				ghost.Name,
				ghost.Button.Behavior.Graphic.Text,
				ghost.Button.State.ToString(),
				ghost.Button.Timer,
				ghost.Button.Behavior.CoolTime,
				KeyBindingResolver.GetHotKey(ghost.Button).ToString()));
		}

		DebugApiResponse.WriteOk(context.Response, new DebugAbilitiesResponseDto(vanilla, exr));
	}

	private static void AddVanilla(List<VanillaButtonDto> list, string name, ActionButton? button)
	{
		if (button == null)
		{
			return;
		}
		list.Add(new VanillaButtonDto(name, button.isActiveAndEnabled, button.isCoolingDown));
	}

	private static void AddExR(List<ExRAbilityButtonDto> list, string slot, SingleRoleBase role)
	{
		if (role is not IRoleAbility abilityRole || abilityRole.Button == null)
		{
			return;
		}

		ExtremeAbilityButton btn = abilityRole.Button;
		list.Add(new ExRAbilityButtonDto(
			slot,
			role.RoleName,
			btn.Behavior.Graphic.Text,
			btn.State.ToString(),
			btn.Timer,
			btn.Behavior.CoolTime,
			KeyBindingResolver.GetHotKey(btn).ToString()));
	}
}
