using UnityEngine;

using ExtremeRoles.Extension.Manager;
using ExtremeRoles.Helper;
using ExtremeRoles.Module;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.CustomOption.Factory;
using ExtremeRoles.Module.CustomOption.Interfaces;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using System.Diagnostics.CodeAnalysis;

#nullable enable

namespace ExtremeRoles.Roles.Solo.Crewmate;

public sealed class ItakoRole :
	MultiAssignRoleBase,
	IRoleAutoBuildAbility
{
	public enum Option
	{
		Range,
		RequiredTaskRate,
	}

	public override IOptionLoader Loader
	{
		get
		{
			if (this.OffsetInfo != null &&
				OptionManager.Instance.TryGetCategory(
					this.Tab,
					ExtremeRoleManager.GetCombRoleGroupId(this.OffsetInfo.RoleId),
					out var combCate))
			{
				return new OptionLoadWrapper(combCate, this.OffsetInfo.IdOffset);
			}

			if (OptionManager.Instance.TryGetCategory(
					this.Tab,
					ExtremeRoleManager.GetRoleGroupId(this.Core.Id),
					out var cate))
			{
				return cate;
			}

			return base.Loader;
		}
	}

	public ExtremeAbilityButton? Button { get; set; }

	private NetworkedPlayerInfo? targetBody;
	private NetworkedPlayerInfo? tmpTargetBody;
	private byte activeTargetBodyId = byte.MaxValue;

	private float range;
	private float requiredTaskRate;

	public ItakoRole() : base(
		RoleArgs.BuildCrewmate(
			ExtremeRoleId.Itako,
			ColorPalette.ItakoSkyBlue))
	{
	}

	public void CreateAbility()
	{
		this.CreateActivatingAbilityCountButton(
			"ItakoAbility",
			UnityObjectLoader.LoadFromResources(ExtremeRoleId.Itako),
			checkAbility: CheckAbility,
			abilityOff: CleanUp,
			forceAbilityOff: ForceCleanUp,
			isReduceOnActive: false);
		this.Button?.SetLabelToCrewmate();
	}

	public bool IsAbilityUse()
	{
		this.tmpTargetBody = Player.GetDeadBodyInfo(this.range);
		return IRoleAbility.IsCommonUse() && this.tmpTargetBody != null;
	}

	public bool UseAbility()
	{
		if (this.tmpTargetBody == null)
		{
			return false;
		}
		this.targetBody = this.tmpTargetBody;
		this.activeTargetBodyId = this.targetBody.PlayerId;
		return true;
	}

	public bool CheckAbility()
	{
		var check = Player.GetDeadBodyInfo(this.range);
		return check != null && check.PlayerId == this.activeTargetBodyId;
	}

	public void CleanUp()
	{
		var localPlayer = PlayerControl.LocalPlayer;
		if (this.targetBody == null || localPlayer == null)
		{
			ForceCleanUp();
			return;
		}

		byte localPlayerId = localPlayer.PlayerId;
		byte targetPlayerId = this.targetBody.PlayerId;

		if (ExtremeRoleManager.TryGetRole(targetPlayerId, out var targetRole) && 
			targetRole.IsCrewmate() &&
			this.IsCrewmate() &&
			TryGetExtractInheritedRole(targetRole, out _))
		{
			float myTaskRate = Player.GetPlayerTaskGage(localPlayer);
			if (myTaskRate < this.requiredTaskRate)
			{
				Player.RpcCleanDeadBody(targetPlayerId);
			}

			ExtremeRoleManager.RpcReplaceRole(
				localPlayerId, targetPlayerId,
				ExtremeRoleManager.ReplaceOperation.ItakoInherit);
		}
		else
		{
			Player.RpcUncheckMurderPlayer(localPlayerId, localPlayerId, byte.MaxValue);
			Player.RpcCleanDeadBody(targetPlayerId);
			Player.RpcCleanDeadBody(localPlayerId);
		}

		ForceCleanUp();
	}

	public void ForceCleanUp()
	{
		this.targetBody = null;
		this.tmpTargetBody = null;
		this.activeTargetBodyId = byte.MaxValue;
	}

	public void ResetOnMeetingStart()
	{
		ForceCleanUp();
	}

	public void ResetOnMeetingEnd(NetworkedPlayerInfo? exiledPlayer = null)
	{
		ForceCleanUp();
	}

	protected override void CreateSpecificOption(AutoParentSetOptionCategoryFactory factory)
	{
		IRoleAbility.CreateAbilityCountOption(
			factory,
			defaultAbilityCount: 1,
			maxAbilityCount: 10,
			defaultActiveTime: 3.0f);
		factory.CreateFloatOption(
			Option.Range,
			1.0f, 0.5f, 3.5f, 0.1f);
		factory.Create0To100Percentage10StepOption(
			Option.RequiredTaskRate, defaultGage: 50);
	}

	protected override void RoleSpecificInit()
	{
		var loader = this.Loader;
		this.range = loader.GetValue<Option, float>(Option.Range);
		this.requiredTaskRate = loader.GetValue<Option, int>(Option.RequiredTaskRate) / 100.0f;
	}

	public static void InheritTargetRole(byte itakoPlayerId, byte targetPlayerId)
	{
		if (ExtremeRoleManager.TryGetRole(targetPlayerId, out var targetRole) &&
			ExtremeRoleManager.TryGetSafeCastedRole<ItakoRole>(itakoPlayerId, out var itakoRole) &&
			TryGetExtractInheritedRole(targetRole, out var inheritedRole))
		{
			clonedNewRole(itakoRole, itakoPlayerId, inheritedRole);
		}
	}

	public static bool TryGetExtractInheritedRole(SingleRoleBase? targetRole, [NotNullWhen(true)] out SingleRoleBase? role)
	{
		if (targetRole is null)
		{
			role = null;
			return false;
		}

		if (targetRole is VanillaRoleWrapper vanillaWrapper)
		{
			role = vanillaWrapper;
			return true;
		}

		int intedId = (int)targetRole.Core.Id;
		if (ExtremeRoleManager.NormalRole.TryGetValue(intedId, out role) &&
			role is not null)
		{
			return true;
		}
		foreach (var combRole in ExtremeRoleManager.CombRole.Values)
		{
			role = combRole.GetRole(intedId, AmongUs.GameOptions.RoleTypes.Crewmate);
			if (role is not null)
			{
				return true;
			}
		}
		role = null;
		return false;
	}

	private static void clonedNewRole(ItakoRole multiItako, byte itakoPlayerId, SingleRoleBase inheritedRole)
	{
		// まずは全体をリセット
		IRoleSpecialReset.ResetRole(itakoPlayerId);
		
		// そのうえでイタコをアクティブ化
		multiItako.AnotherRole = null;
		multiItako.CanHasAnotherRole = false;
		multiItako.Button?.OnMeetingEnd();
		multiItako.ResetOnMeetingEnd();

		if (inheritedRole is VanillaRoleWrapper vanillaRole)
		{
			var mng = RoleManager.Instance;
			if (Player.TryGetPlayerControl(itakoPlayerId, out var itakoPlayer) && mng != null)
			{
				mng.SetRole(itakoPlayer, vanillaRole.VanilaRoleId);
			}
		}

		SingleRoleBase newRole;
		if (inheritedRole is VanillaRoleWrapper inheritedVanillaRole)
		{
			newRole = new VanillaRoleWrapper(inheritedVanillaRole.VanilaRoleId);
		}
		else
		{
			newRole = inheritedRole.Clone();
		}

		var localPlayer = PlayerControl.LocalPlayer;

		if (localPlayer != null &&
			localPlayer.PlayerId == itakoPlayerId)
		{
			if (newRole is IRoleAbility newAbility)
			{
				newAbility.CreateAbility();
				newAbility.Button?.HotKey = KeyCode.C;
			}
			var hud = HudManager.Instance;
			if (hud != null && hud.UseButton != null)
			{
				hud.ReGridButtons();
			}
		}

		newRole.SetControlId(multiItako.GameControlId);
		newRole.Initialize();

		if (newRole is MultiAssignRoleBase multiAssignRole)
		{
			multiAssignRole.AnotherRole = null;
			multiAssignRole.CanHasAnotherRole = true;
			ExtremeRoleManager.SetNewRole(itakoPlayerId, newRole);
			ExtremeRoleManager.SetNewAnothorRole(itakoPlayerId, multiItako);
		}
		else
		{
			multiItako.CanHasAnotherRole = true;
			ExtremeRoleManager.SetNewRole(itakoPlayerId, multiItako);
			ExtremeRoleManager.SetNewAnothorRole(itakoPlayerId, newRole);
		}

		if (localPlayer != null && localPlayer.PlayerId == itakoPlayerId &&
			newRole is IRoleSpecialSetUp setUp)
		{
			setUp.IntroBeginSetUp();
			setUp.IntroEndSetUp();
		}
	}
}
