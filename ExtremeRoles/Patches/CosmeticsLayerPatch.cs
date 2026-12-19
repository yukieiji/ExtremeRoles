using HarmonyLib;
using Il2CppSystem;

namespace ExtremeRoles.Patches;

[HarmonyPatch(typeof(CosmeticsLayer), nameof(CosmeticsLayer.SetSkin), typeof(SkinData), typeof(int), typeof(Action))]
public static class CosmeticsLayerSetSkinPatch
{
	public static bool Prefix(CosmeticsLayer __instance)
	{
		return
			__instance != null &&
			__instance.skin != null &&
			__instance.currentBodySprite != null &&
			__instance.currentBodySprite.BodySprite != null;
	}
}