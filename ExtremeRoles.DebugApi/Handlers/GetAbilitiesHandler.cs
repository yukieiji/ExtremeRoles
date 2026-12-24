using System;
using System.Collections.Generic;
using System.Net;

using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal readonly record struct VanillaButtonDto(
	string Name,
	bool IsActive,
	bool IsCoolingDown);

internal readonly record struct ExRAbilityButtonDto(
	string Slot,
	string RoleName,
	string ButtonText,
	string State,
	float Timer,
	float CoolTime,
	string HotKey);

internal readonly record struct DebugAbilitiesResponseDto(
	IReadOnlyList<VanillaButtonDto> VanillaButtons,
	IReadOnlyList<ExRAbilityButtonDto> ExRAbilities);

internal sealed class GetAbilitiesHandler(ILocalAbilityButtonResolver abilityResolver) : IRequestHandler
{
	private readonly ILocalAbilityButtonResolver abilityResolver = abilityResolver;

	public Action<HttpListenerContext> Request => this.handle;

	private void handle(HttpListenerContext context)
	{
		var vanilla = new List<VanillaButtonDto>();
		if (HudManager.Instance != null)
		{
			addVanilla(vanilla, "Kill", HudManager.Instance.KillButton);
			addVanilla(vanilla, "Report", HudManager.Instance.ReportButton);
			addVanilla(vanilla, "Use", HudManager.Instance.UseButton);
			addVanilla(vanilla, "Vent", HudManager.Instance.ImpostorVentButton);
			addVanilla(vanilla, "Sabotage", HudManager.Instance.SabotageButton);
			addVanilla(vanilla, "Ability", HudManager.Instance.AbilityButton);
			addVanilla(vanilla, "SecondaryAbility", HudManager.Instance.SecondaryAbilityButton);
		}

		IReadOnlyList<LocalAbilityButtonInfo> buttons = this.abilityResolver.GetAllLocalButtons();
		var exr = new List<ExRAbilityButtonDto>(buttons.Count);
		for (int i = 0; i < buttons.Count; i++)
		{
			LocalAbilityButtonInfo info = buttons[i];
			exr.Add(new ExRAbilityButtonDto(
				info.SlotName,
				info.RoleName,
				info.Button.Behavior.Graphic.Text,
				info.Button.State.ToString(),
				info.Button.Timer,
				info.Button.Behavior.CoolTime,
				info.HotKey.ToString()));
		}

		DebugApiResponse.WriteOk(context.Response, new DebugAbilitiesResponseDto(vanilla, exr));
	}

	private static void addVanilla(List<VanillaButtonDto> list, string name, ActionButton? button)
	{
		if (button == null)
		{
			return;
		}
		list.Add(new VanillaButtonDto(name, button.isActiveAndEnabled, button.isCoolingDown));
	}
}
