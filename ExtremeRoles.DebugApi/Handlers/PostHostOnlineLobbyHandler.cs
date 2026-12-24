using System;
using System.Net;

using InnerNet;

using ExtremeRoles.DebugApi.State;
using ExtremeRoles.Extension.Manager;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed class PostHostOnlineLobbyHandler(IDebugApiLogger logger) : IRequestHandler
{
	private readonly IDebugApiLogger logger = logger;

	public Action<HttpListenerContext> Request => this.handle;

	private void handle(HttpListenerContext context)
	{
		AmongUsClient client = AmongUsClient.Instance;
		if (client == null || !ServerManager.InstanceExists)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				"AmongUsClient or ServerManager is not available.");
			return;
		}

		if (LobbyBehaviour.Instance != null)
		{
			DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Already in lobby."));
			return;
		}

		if (ShipStatus.Instance != null)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				"Cannot host lobby while in game.");
			return;
		}

		if (client.mode is not MatchMakerModes.None)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				$"Client is already in mode: {client.mode}.");
			return;
		}

		ServerManager serverManager = ServerManager.Instance;
		if (serverManager == null || serverManager.AvailableRegions == null)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				"ServerManager.AvailableRegions is not available.");
			return;
		}

		IRegionInfo? tokyoRegion = null;
		foreach (IRegionInfo region in serverManager.AvailableRegions)
		{
			if (region != null &&
				region.Name == IRegionInfoExtension.ExROfficialServerTokyoManinName &&
				region.TranslateName == StringNames.NoTranslation)
			{
				tokyoRegion = region;
				break;
			}
		}

		if (tokyoRegion == null)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				"ExROfficialTokyo region not found.");
			return;
		}

		serverManager.SetRegion(tokyoRegion);
		client.NetworkMode = NetworkModes.OnlineGame;
		this.logger.LogInfo($"Creating online game on region: {tokyoRegion.Name}");
		client.StartCoroutine(client.CoCreateOnlineGame());

		DebugApiResponse.WriteOk(
			context.Response,
			new ApiOkDto(true, $"Creating online lobby on {tokyoRegion.Name}."));
	}
}
