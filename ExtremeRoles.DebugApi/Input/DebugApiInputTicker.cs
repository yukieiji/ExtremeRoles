using Microsoft.Extensions.DependencyInjection;
using UnityEngine;

using ExtremeRoles.DebugApi.Patches.Input;
using Il2CppInterop.Runtime.Attributes;

namespace ExtremeRoles.DebugApi.Input;

#nullable enable

#pragma warning disable ERA001, ERA002
internal sealed class DebugApiInputTicker : MonoBehaviour
#pragma warning restore ERA001, ERA002
{
	private InputTickerBody? body;

	[HideFromIl2Cpp]
	private InputTickerBody Body =>
		this.body ??= ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<InputTickerBody>();

	public void LateUpdate()
	{
		this.Body.OnLateUpdate(Time.deltaTime);
	}
}
