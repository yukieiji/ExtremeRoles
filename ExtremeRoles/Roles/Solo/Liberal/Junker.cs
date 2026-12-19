
using ExtremeRoles.Helper;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.CustomOption.Factory;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;


#nullable enable

namespace ExtremeRoles.Roles.Solo.Liberal;

public sealed class Junker : SingleRoleBase, IRoleAutoBuildAbility
{
    public enum Option
    {
        Range,
		AddMoney,
	}

	private float range;
	private float money;
	private byte tmpTargetDeadBodyId;
	private byte activeTargetDeadBodyId;

	public ExtremeAbilityButton? Button { get; set; }

    public Junker() : base(
		RoleArgs.BuildLiberalMilitant(ExtremeRoleId.Junker))
    { }

	public override string GetRoleTag()
		=> "Ju";

    public void CreateAbility()
    {
        this.CreateActivatingAbilityCountButton(
            "recycle",
			Resources.UnityObjectLoader.LoadSpriteFromResources(
			   ObjectPath.CrackerCrack),
			IsActivating,
			CleanUp,
			() => { },
			true);
    }

	public void CleanUp()
	{
		Player.RpcCleanDeadBody(this.activeTargetDeadBodyId);
		LiberalMoneyBankSystem.RpcAddMoney(
			PlayerControl.LocalPlayer.PlayerId,
			LiberalMoneyHistory.Reason.STRMISS,
			this.money);
		this.activeTargetDeadBodyId = byte.MaxValue;
	}

	public bool IsActivating()
	{
		var info = Player.GetDeadBodyInfo(this.range);
		return info != null && info.PlayerId == this.activeTargetDeadBodyId;
	}

    public bool IsAbilityUse()
    {
        this.tmpTargetDeadBodyId = byte.MaxValue;
        var info = Player.GetDeadBodyInfo(this.range);
        if (info != null)
        {
            this.tmpTargetDeadBodyId = info.PlayerId;
        }
        return IRoleAbility.IsCommonUse() && this.tmpTargetDeadBodyId != byte.MaxValue;
    }

    public void ResetOnMeetingEnd(NetworkedPlayerInfo? exiledPlayer = null)
    {
        return;
    }

    public void ResetOnMeetingStart()
    {
        return;
    }

    public bool UseAbility()
    {
		this.activeTargetDeadBodyId = this.tmpTargetDeadBodyId;
		return true;
	}

    protected override void CreateSpecificOption(
        AutoParentSetOptionCategoryFactory factory)
    {
        IRoleAbility.CreateAbilityCountOption(
            factory, 2, 5, 5.0f);

        factory.CreateFloatOption(
            Option.Range,
            0.5f, 0.25f, 5.0f, 0.25f);

		factory.CreateFloatOption(
			Option.AddMoney,
			5f, 0.5f, 25.0f, 0.5f);
	}

    protected override void RoleSpecificInit()
    {
		var loader = this.Loader;
        this.range = loader.GetValue<Option, float>(Option.Range);
		this.money = loader.GetValue<Option, float>(Option.AddMoney);

	}
}
