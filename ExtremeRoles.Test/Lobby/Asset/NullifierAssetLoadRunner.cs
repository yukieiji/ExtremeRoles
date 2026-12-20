using ExtremeRoles.Roles;

namespace ExtremeRoles.Test.Lobby.Asset;

public sealed class NullifierAssetLoadRunner : AssetLoadRunner
{
	public override IEnumerator Run()
	{
		Log.LogInfo("----- Unit:NullifierAsset Test -----");

		LoadFromExR(ExtremeRoleId.Nullifier);
		yield break;
	}
}
