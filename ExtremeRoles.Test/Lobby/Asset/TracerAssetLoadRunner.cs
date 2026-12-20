using ExtremeRoles.Roles;

namespace ExtremeRoles.Test.Lobby.Asset;

public sealed class TracerAssetLoadRunner : AssetLoadRunner
{
	public override IEnumerator Run()
	{
		Log.LogInfo("----- Unit:TracerAsset Test -----");

		LoadFromExR(ExtremeRoleId.Tracer);
		yield break;
	}
}
