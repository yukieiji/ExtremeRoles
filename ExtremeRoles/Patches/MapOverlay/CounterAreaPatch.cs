using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine;

using ExtremeRoles.Core.Abstract;
using ExtremeRoles.Performance.Il2Cpp;

#nullable enable

namespace ExtremeRoles.Patches.MapOverlay;

public sealed class CounterAreaUpdatePatchBody(
	IGameRuntime runtime,
	MapCountOverlayUpdatePatchBody countOverlayUpdatePatchBody)
{
	private readonly IGameRuntime _runtime = runtime;
	private readonly MapCountOverlayUpdatePatchBody _countOverlayUpdatePatchBody = countOverlayUpdatePatchBody;

	public void Postfix(CounterArea __instance)
	{
		if (!_runtime.TryGetGameContext(out var ctx) ||
			ctx.Roles.All.Count == 0) // <= ここは後でRoleAssignStateに置き換える
		{
			return;
		}

		var pool = __instance.pool.Get<PoolableBehavior>();
		if (!pool.TryGetComponent<SpriteRenderer>(out var defaultRenderer))
		{
			return;
		}

		var defaultMat = Object.Instantiate(defaultRenderer.material);
		pool.OwnerPool.Reclaim(pool);

		if (!_countOverlayUpdatePatchBody.PlayerColors.TryGetValue(__instance.RoomType, out int[]? colors) ||
			colors is null ||
			colors.Length == 0)
		{
			foreach (PoolableBehavior icon in __instance.myIcons.GetFastEnumerator())
			{
				if (icon.TryGetComponent<SpriteRenderer>(out var renderer))
				{
					renderer.material = defaultMat;
				}
			}
			return;
		}
		for (int i = 0; i < __instance.myIcons.Count; i++)
		{
			PoolableBehavior icon = __instance.myIcons[i];
			if (icon.TryGetComponent<SpriteRenderer>(out var renderer) &&
				colors.Length > i)
			{
				renderer.material = Object.Instantiate(defaultMat);
				PlayerMaterial.SetColors(colors[i], renderer);
			}
			else
			{
				renderer.material = defaultMat;
			}
		}
	}
}

[HarmonyPatch(typeof(CounterArea), nameof(CounterArea.UpdateCount))]
public static class CounterAreaUpdateCountPatch
{
	private static CounterAreaUpdatePatchBody? body;

	private static CounterAreaUpdatePatchBody getBody()
	{
		if (body is null)
		{
			body = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<CounterAreaUpdatePatchBody>();
		}
		return body;
	}

	public static void Postfix(CounterArea __instance)
	{
		getBody().Postfix(__instance);
	}
}
