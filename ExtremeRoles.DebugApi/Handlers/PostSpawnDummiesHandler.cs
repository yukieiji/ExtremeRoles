using System;
using System.Collections.Generic;
using System.Net;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

public sealed record SpawnDummiesRequestDto(
	int? Count,
	string? Prefix,
	IReadOnlyList<string>? Names);

public sealed class PostSpawnDummiesHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		if (AmongUsClient.Instance == null ||
			!AmongUsClient.Instance.AmHost ||
			LobbyBehaviour.Instance == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "Must be host in lobby to spawn dummies.");
			return;
		}

		SpawnDummiesRequestDto? body = DebugApiResponse.TryDeserializeBody<SpawnDummiesRequestDto>(context.Request);
		int spawned = 0;

		if (body?.Names is not null && body.Names.Count > 0)
		{
			for (int i = 0; i < body.Names.Count; i++)
			{
				GameSystem.SpawnDummyPlayer(body.Names[i]);
				spawned++;
			}
		}
		else
		{
			int count = Math.Clamp(body?.Count ?? 1, 1, 15);
			string prefix = string.IsNullOrWhiteSpace(body?.Prefix) ? "Dummy_" : body.Prefix;
			for (int i = 0; i < count; i++)
			{
				GameSystem.SpawnDummyPlayer($"{prefix}{i}");
				spawned++;
			}
		}

		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Spawned {spawned} dummy player(s)."));
	}
}
