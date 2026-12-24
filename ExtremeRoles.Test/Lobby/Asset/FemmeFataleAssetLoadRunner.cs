using ExtremeRoles.Roles;

namespace ExtremeRoles.Test.Lobby.Asset;

public sealed class FemmeFataleAssetLoadRunner : AssetLoadRunner
{
	public override IEnumerator Run()
	{
		Log.LogInfo("----- Unit:FemmeFataleAsset Test -----");

		LoadFromExR(ExtremeRoleId.FemmeFatale);
		yield break;
	}
}
