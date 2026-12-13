using System;
using System.Net;

using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed record AbilityActionRequestDto(string? Slot, float? SetCooldown);

internal sealed class PostAbilityHandler(
	ILocalAbilityButtonResolver abilityResolver,
	IVirtualKeyboardState virtualKeyboard) : IRequestHandler
{
	private readonly ILocalAbilityButtonResolver abilityResolver = abilityResolver;
	private readonly IVirtualKeyboardState virtualKeyboard = virtualKeyboard;

	public Action<HttpListenerContext> Request => this.handle;

	private void handle(HttpListenerContext context)
	{
		if (!DebugApiResponse.TryReadBody(context.Request, out AbilityActionRequestDto? body, out string parseError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, parseError);
			return;
		}

		if (!AbilitySlotHotKeyResolver.TryParseSlot(body?.Slot, out AbilitySlot slot, out string slotError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, slotError);
			return;
		}

		if (!ActionRequestValidators.TryValidateAbilityCooldown(body?.SetCooldown, out string cooldownError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, cooldownError);
			return;
		}

		if (!this.abilityResolver.TryGetButton(slot, out LocalAbilityButtonInfo info))
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.NotFound,
				$"Ability button not found for slot: {AbilitySlotHotKeyResolver.ToSlotName(slot)}");
			return;
		}

		if (body?.SetCooldown is not null)
		{
			info.Button.SetCooldownTimer(body.SetCooldown.Value);
			DebugApiResponse.WriteOk(
				context.Response,
				new ApiOkDto(true, $"Set cooldown of {info.SlotName} to {body.SetCooldown.Value}."));
			return;
		}

		this.virtualKeyboard.PressKey((int)info.HotKey, VirtualKeyMode.Tap, null);
		DebugApiResponse.WriteOk(
			context.Response,
			new ApiOkDto(true, $"Triggered {info.SlotName} via HotKey {info.HotKey}."));
	}
}
