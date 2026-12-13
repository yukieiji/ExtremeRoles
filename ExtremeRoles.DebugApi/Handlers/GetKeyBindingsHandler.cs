using System;
using System.Net;

using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed class GetKeyBindingsHandler(IKeyBindingResolver keyBindingResolver) : IRequestHandler
{
	private readonly IKeyBindingResolver keyBindingResolver = keyBindingResolver;

	public Action<HttpListenerContext> Request => this.handle;

	private void handle(HttpListenerContext context)
	{
		DebugApiResponse.WriteOk(context.Response, this.keyBindingResolver.GetSnapshot());
	}
}
