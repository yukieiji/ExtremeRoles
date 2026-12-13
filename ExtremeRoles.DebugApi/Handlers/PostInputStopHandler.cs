using System;
using System.Net;

using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed class PostInputStopHandler(
	IVirtualKeyboardState virtualKeyboard,
	IMovementEmulatorState movementEmulator) : IRequestHandler
{
	private readonly IVirtualKeyboardState virtualKeyboard = virtualKeyboard;
	private readonly IMovementEmulatorState movementEmulator = movementEmulator;

	public Action<HttpListenerContext> Request => this.handle;

	private void handle(HttpListenerContext context)
	{
		this.movementEmulator.Stop();
		this.virtualKeyboard.ClearAll();
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Stopped all emulated inputs."));
	}
}
