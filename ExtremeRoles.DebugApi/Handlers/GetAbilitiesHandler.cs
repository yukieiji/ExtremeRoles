using System;
using System.Collections.Generic;
using System.Net;
using System.Runtime.CompilerServices;

using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;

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
	string HotKey,
	bool IsUse,
	bool IsLocked,
	bool IsAbilityActive,
	AbilityClickEventDto? LastClick,
	AbilityStateChangeDto? LastStateChange);

internal readonly record struct DebugAbilitiesResponseDto(
	IReadOnlyList<VanillaButtonDto> VanillaButtons,
	IReadOnlyList<ExRAbilityButtonDto> ExRAbilities);

internal sealed class GetAbilitiesHandler(
	ILocalAbilityButtonResolver abilityResolver,
	IAbilityEventRecorder abilityEventRecorder) : IRequestHandler
{
	private readonly ILocalAbilityButtonResolver abilityResolver = abilityResolver;
	private readonly IAbilityEventRecorder abilityEventRecorder = abilityEventRecorder;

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
		bool isLocked = ButtonLockSystem.IsAbilityButtonLock();
		var exr = new List<ExRAbilityButtonDto>(buttons.Count);
		for (int i = 0; i < buttons.Count; i++)
		{
			LocalAbilityButtonInfo info = buttons[i];
			int buttonKey = RuntimeHelpers.GetHashCode(info.Button);
			bool isUse = info.Button.Behavior is not null && info.Button.Behavior.IsUse();
			bool isAbilityActive = info.Button.IsAbilityActive();
			AbilityClickEventDto? lastClick = this.abilityEventRecorder.GetLatestClick(buttonKey);
			AbilityStateChangeDto? lastStateChange = this.abilityEventRecorder.GetLatestStateChange(buttonKey);

			exr.Add(new ExRAbilityButtonDto(
				info.SlotName,
				info.RoleName,
				info.Button.Behavior?.Graphic.Text ?? string.Empty,
				info.Button.State.ToString(),
				info.Button.Timer,
				info.Button.Behavior?.CoolTime ?? 0.0f,
				info.HotKey.ToString(),
				isUse,
				isLocked,
				isAbilityActive,
				lastClick,
				lastStateChange));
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
