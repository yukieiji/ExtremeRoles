using ExtremeRoles.Roles;

namespace ExtremeRoles.Test.Lobby.Asset;

public sealed class JunkerAssetLoadRunner : AssetLoadRunner
{
	public override IEnumerator Run()
	{
		Log.LogInfo("----- Unit:JunkerAsset Test -----");

		LoadFromExR(ExtremeRoleId.Junker);
		yield break;
	}
}
