using System;
using System.Net;

using ExtremeRoles.DebugApi.State;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

public sealed record JoinLobbyRequestDto(string? Ip);

public sealed class PostJoinLobbyHandler(LobbyNavigationController controller) : IRequestHandler
{
	private readonly LobbyNavigationController controller = controller;

	public Action<HttpListenerContext> Request => Handle;

	private void Handle(HttpListenerContext context)
	{
		JoinLobbyRequestDto? body = DebugApiResponse.TryDeserializeBody<JoinLobbyRequestDto>(context.Request);
		string ip = string.IsNullOrWhiteSpace(body?.Ip) ? "127.0.0.1" : body.Ip;

		var (started, message) = this.controller.RequestJoinLocalLobby(ip);
		if (!started)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, message);
			return;
		}

		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, message));
	}
}
