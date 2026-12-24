using ExtremeRoles.Roles;

namespace ExtremeRoles.Test.Lobby.Asset;

public sealed class InvisibleAssetLoadRunner : AssetLoadRunner
{
	public override IEnumerator Run()
	{
		Log.LogInfo("----- Unit:InvisibleAsset Test -----");

		LoadFromExR(ExtremeRoleId.Invisible);
		yield break;
	}
}
