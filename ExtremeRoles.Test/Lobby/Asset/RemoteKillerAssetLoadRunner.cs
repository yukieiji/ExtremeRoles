using ExtremeRoles.Roles;
using ExtremeRoles.Resources;

namespace ExtremeRoles.Test.Lobby.Asset;

public class RemoteKillerAssetLoadRunner
	: AssetLoadRunner
{
	public override IEnumerator Run()
	{
		Log.LogInfo($"----- Unit:RemoteKillerAsset Test -----");

		LoadFromExR(ExtremeRoleId.Raider);
		yield break;
	}
}
