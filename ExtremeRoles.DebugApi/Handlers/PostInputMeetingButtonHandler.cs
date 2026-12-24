using System;
using System.Net;

using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed record MeetingButtonRequestDto(byte TargetPlayerId, string? Action, string? ButtonName);

internal sealed class PostInputMeetingButtonHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		MeetingHud meeting = MeetingHud.Instance;
		if (meeting == null)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				"MeetingHud is not active.");
			return;
		}

		if (!DebugApiResponse.TryReadBody(context.Request, out MeetingButtonRequestDto? body, out string parseError))
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.BadRequest,
				parseError);
			return;
		}

		if (body is null)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.BadRequest,
				"Request body is required.");
			return;
		}

		PlayerVoteArea? targetArea = findPlayerVoteArea(meeting, body.TargetPlayerId);
		if (targetArea == null)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.NotFound,
				$"PlayerVoteArea for player {body.TargetPlayerId} not found.");
			return;
		}

		string action = string.IsNullOrWhiteSpace(body.Action) ? "ability" : body.Action;
		targetArea.Select();

		if (string.Equals(action, "select", StringComparison.OrdinalIgnoreCase))
		{
			DebugApiResponse.WriteOk(
				context.Response,
				new ApiOkDto(true, $"Selected PlayerVoteArea for player {body.TargetPlayerId}."));
			return;
		}

		if (targetArea.Buttons == null)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				$"PlayerVoteArea.Buttons is null for player {body.TargetPlayerId}.");
			return;
		}

		PassiveButton? button = resolveButton(targetArea, action, body.ButtonName);
		if (button == null)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.NotFound,
				$"Meeting button (action='{action}') not found on PlayerVoteArea for player {body.TargetPlayerId}.");
			return;
		}

		button.OnClick.Invoke();
		DebugApiResponse.WriteOk(
			context.Response,
			new ApiOkDto(true, $"Clicked meeting button '{button.name}' (action='{action}') on player {body.TargetPlayerId}."));
	}

	private static PlayerVoteArea? findPlayerVoteArea(MeetingHud meeting, byte targetPlayerId)
	{
		if (meeting.playerStates == null)
		{
			return null;
		}

		foreach (PlayerVoteArea area in meeting.playerStates)
		{
			if (area != null && area.PlayerId == targetPlayerId)
			{
				return area;
			}
		}

		return null;
	}

	private static PassiveButton? resolveButton(PlayerVoteArea area, string action, string? buttonName)
	{
		if (string.Equals(action, "confirm", StringComparison.OrdinalIgnoreCase))
		{
			return area.ConfirmButton != null ? area.ConfirmButton.TryCast<PassiveButton>() : null;
		}

		if (string.Equals(action, "cancel", StringComparison.OrdinalIgnoreCase))
		{
			return area.CancelButton != null ? area.CancelButton.TryCast<PassiveButton>() : null;
		}

		PassiveButton[] buttons = area.Buttons.GetComponentsInChildren<PassiveButton>(false);
		foreach (PassiveButton button in buttons)
		{
			if (button == null ||
				button == area.ConfirmButton ||
				button == area.CancelButton)
			{
				continue;
			}

			if (!string.IsNullOrWhiteSpace(buttonName) &&
				!string.Equals(button.name, buttonName, StringComparison.Ordinal))
			{
				continue;
			}

			return button;
		}

		return null;
	}
}
