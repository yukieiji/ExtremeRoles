using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

using UnityEngine;

using ExtremeRoles.Extension.Player;
using ExtremeRoles.Helper;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Resources;
using ExtremeRoles.Performance;
using ExtremeRoles.Module.CustomMonoBehaviour.Minigames;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.CustomOption.Factory;

namespace ExtremeRoles.Roles.Solo.Impostor;

public sealed class Magician : SingleRoleBase, IRoleAutoBuildAbility
{

    public ExtremeAbilityButton Button { get; set; }

    public enum MagicianOption
    {
        TeleportTargetRate,
        DupeTeleportTargetTo,
        IncludeRolePlayer,
        IncludeSpawnPoint
    }

	private AbilityParameter parameter;

	public readonly record struct AbilityParameter(
		float TeleportTargetRate,
		bool DupeTeleportTarget,
		bool IncludeRolePlayer,
		bool IncludeSpawnPoint);

    public Magician() : base(
		RoleArgs.BuildImpostor(ExtremeRoleId.Magician))
    { }

    public void CreateAbility()
    {
        this.CreateAbilityCountButton(
            "juggling",
			Resources.UnityObjectLoader.LoadSpriteFromResources(
				ObjectPath.MagicianJuggling));
    }

    public bool IsAbilityUse() => IRoleAbility.IsCommonUse();

    public void ResetOnMeetingEnd(NetworkedPlayerInfo exiledPlayer = null)
    {
        return;
    }

    public void ResetOnMeetingStart()
    {
        return;
    }

	public bool UseAbility()
		=> UseAbility(this.parameter);

	public static bool UseAbility(AbilityParameter param)
	{
		// まずはテレポート先とかにも設定できるプレヤーを取得
		PlayerControl[] validPlayer = PlayerCache.AllPlayerControl
			.Where(x =>
				x.IsAlive() &&
				!x.inVent && // ベント入ってない
				x.moveable &&  // 移動できる状態か
				!x.inMovingPlat && // なんか乗ってないか
				(PlayerControl.LocalPlayer.PlayerId != x.PlayerId || param.IncludeRolePlayer))
			.ToArray();

		PlayerControl[] teleportPlayer = validPlayer
			.OrderBy(x => RandomGenerator.Instance.Next())
			.Take((int)Math.Ceiling(validPlayer.Length * param.TeleportTargetRate))
			.ToArray();

		// テレポートする人が存在しない場合
		if (teleportPlayer.Length == 0)
		{
			return false;
		}

		IEnumerable<Vector2> targetPos = validPlayer
			.Select(x => new Vector2(x.transform.position.x, x.transform.position.y))
			.Where(item => !ExtremeSpawnSelectorMinigame.IsCloseWaitPos(item));

		byte randomPlayer = teleportPlayer[0].PlayerId;

		if (param.IncludeSpawnPoint)
		{
			Map.AddSpawnPoint(targetPos, randomPlayer);
		}

		if (!targetPos.Any())
		{
			return false;
		}

		if (param.DupeTeleportTarget)
		{
			int size = targetPos.Count();
			foreach (PlayerControl player in teleportPlayer)
			{
				Player.RpcUncheckSnap(player.PlayerId, targetPos.ElementAt(
					RandomGenerator.Instance.Next(size)));
			}
		}
		else
		{
			PlayerControl[] shuffledPlayers = teleportPlayer
				.OrderBy(x => RandomGenerator.Instance.Next())
				.ToArray();
			int index = 0;
			foreach (Vector2 pos in targetPos)
			{
				if (index >= shuffledPlayers.Length)
				{
					break;
				}
				Player.RpcUncheckSnap(shuffledPlayers[index].PlayerId, pos);
				++index;
			}
		}
		return true;
	}

    protected override void CreateSpecificOption(AutoParentSetOptionCategoryFactory factory)
    {
        IRoleAbility.CreateAbilityCountOption(factory, 1, 10);

        factory.CreateIntOption(
            MagicianOption.TeleportTargetRate,
            100, 10, 100, 10,
            format: OptionUnit.Percentage);
        factory.CreateBoolOption(
            MagicianOption.DupeTeleportTargetTo,
            true);
        factory.CreateBoolOption(
            MagicianOption.IncludeSpawnPoint,
            false);
        factory.CreateBoolOption(
            MagicianOption.IncludeRolePlayer,
            false);
    }

    protected override void RoleSpecificInit()
    {
        var cate = this.Loader;

		this.parameter = new AbilityParameter(
			(float)cate.GetValue<MagicianOption, int>(MagicianOption.TeleportTargetRate) / 100.0f,
			cate.GetValue<MagicianOption, bool>(MagicianOption.DupeTeleportTargetTo),
			cate.GetValue<MagicianOption, bool>(MagicianOption.IncludeRolePlayer),
			cate.GetValue<MagicianOption, bool>(MagicianOption.IncludeSpawnPoint)
		);
    }
}
