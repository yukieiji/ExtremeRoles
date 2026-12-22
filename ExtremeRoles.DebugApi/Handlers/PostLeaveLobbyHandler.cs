using System;
using System.Net;

using UnityEngine;

using ExtremeRoles.DebugApi.State;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed class PostLeaveLobbyHandler(IDebugApiLogger logger) : IRequestHandler
{
	private readonly IDebugApiLogger logger = logger;

	public Action<HttpListenerContext> Request => this.handle;

	private void handle(HttpListenerContext context)
	{
		if (LobbyBehaviour.Instance == null || ShipStatus.Instance != null)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				"Must be in lobby to leave.");
			return;
		}

		OptionsMenuBehaviour? optionsMenu = UnityEngine.Object.FindObjectOfType<OptionsMenuBehaviour>(true);
		if (optionsMenu == null || optionsMenu.gameObject == null)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				"OptionsMenuBehaviour not found.");
			return;
		}

		bool openedMenu = false;
		if (!optionsMenu.gameObject.activeInHierarchy)
		{
			optionsMenu.Open();
			openedMenu = true;
		}

		PassiveButton? leaveButton = findLeaveGameButton(optionsMenu);
		if (leaveButton == null ||
			!leaveButton.gameObject.activeInHierarchy ||
			!leaveButton.isActiveAndEnabled ||
			leaveButton.OnClick == null)
		{
			if (openedMenu)
			{
				optionsMenu.Close();
			}

			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				"Active LeaveGameButton not found.");
			return;
		}

		this.logger.LogInfo("Invoking OptionsMenuBehaviour LeaveGameButton.OnClick.");
		leaveButton.OnClick.Invoke();
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "LeaveGameButton clicked."));
	}

	private static PassiveButton? findLeaveGameButton(OptionsMenuBehaviour optionsMenu)
	{
		foreach (Transform child in optionsMenu.GetComponentsInChildren<Transform>(true))
		{
			if (child == null || child.name != "LeaveGameButton")
			{
				continue;
			}

			if (child.TryGetComponent<PassiveButton>(out PassiveButton? button) && button != null)
			{
				return button;
			}
		}

		return null;
	}
}
