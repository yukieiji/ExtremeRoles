using System;
using System.Collections.Generic;
using System.Net;

using UnityEngine;

using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal readonly record struct InputStateDto(
	MovementSnapshot Movement,
	IReadOnlyList<string> ActiveKeys,
	IReadOnlyList<int> ActiveRewiredActions);

internal sealed class GetInputStateHandler(
	IVirtualKeyboardState virtualKeyboard,
	IMovementEmulatorState movementEmulator) : IRequestHandler
{
	private readonly IVirtualKeyboardState virtualKeyboard = virtualKeyboard;
	private readonly IMovementEmulatorState movementEmulator = movementEmulator;

	public Action<HttpListenerContext> Request => this.handle;

	private void handle(HttpListenerContext context)
	{
		IReadOnlyList<int> activeKeyInts = this.virtualKeyboard.GetActiveKeys();
		var keyNames = new List<string>(activeKeyInts.Count);
		for (int i = 0; i < activeKeyInts.Count; i++)
		{
			keyNames.Add(((KeyCode)activeKeyInts[i]).ToString());
		}

		DebugApiResponse.WriteOk(
			context.Response,
			new InputStateDto(
				this.movementEmulator.GetSnapshot(),
				keyNames,
				this.virtualKeyboard.GetActiveActions()));
	}
}
