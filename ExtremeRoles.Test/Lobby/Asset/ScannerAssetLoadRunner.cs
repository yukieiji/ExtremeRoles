using ExtremeRoles.Roles;

namespace ExtremeRoles.Test.Lobby.Asset;

public sealed class ScannerAssetLoadRunner : AssetLoadRunner
{
	public override IEnumerator Run()
	{
		Log.LogInfo("----- Unit:ScannerAsset Test -----");

		LoadFromExR(ExtremeRoleId.Scanner);
		yield break;
	}
}
