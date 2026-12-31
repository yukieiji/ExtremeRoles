using UnityEngine;

using ExtremeRoles.Extension.Player;
using ExtremeRoles.Helper;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.CustomMonoBehaviour;
using ExtremeRoles.Module.CustomOption.Factory;
using ExtremeRoles.Module.CustomOption.Implemented;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.API.Interface.Status;
using ExtremeRoles.Roles.API.Interface.Visual;

#nullable enable

namespace ExtremeRoles.Roles.Combination.Broker;

public sealed class BrokerRole :
	MultiAssignRoleBase,
	IRoleAutoBuildAbility,
	IRoleUpdate,
	IRoleSpecialSetUp,
	IRoleMurderPlayerHook,
	IRoleSpecialReset
{
	public enum Option
	{
		WantedRange,
		IsExcludeFakeImpostor,
		KillCoolReduceTime,
		AbilityCoolReduceTime,
		AddAbilityCount,
		IsShowArrow,
		ArrowUpdateCycle,
	}

	public override IStatusModel? Status => this.status;

	public override IVisual? Visual => this.visual;

	public ExtremeAbilityButton? Button { get; set; }

	private BrokerStatusModel? status;
	private BrokerAbilityHandler? ability;
	private BrokerVisual? visual;
	private PlayerControl? tmpTarget;

	public BrokerRole() : base(
		RoleArgs.BuildImpostor(ExtremeRoleId.Broker),
		OptionTab.CombinationTab)
	{
	}

	public void CreateAbility()
	{
		this.CreateAbilityCountButton(
			"BrokerWanted",
			UnityObjectLoader.LoadFromResources(ExtremeRoleId.Broker));
	}

	public bool IsAbilityUse()
	{
		if (!IRoleAbility.IsCommonUse() || this.ability is null)
		{
			this.tmpTarget = null;
			return false;
		}

		if (!this.ability.TryFindTarget(
				this.GameControlId,
				PlayerControl.LocalPlayer,
				this,
				out this.tmpTarget))
		{
			return false;
		}

		if (this.Button is not null && this.Button.IsAbilityReady())
		{
			PlayerOutLine.SetOutline(this.tmpTarget, this.GetNameColor());
		}

		return true;
	}

	public bool UseAbility()
	{
		PlayerControl localPlayer = PlayerControl.LocalPlayer;
		if (this.ability is null || localPlayer == null || this.tmpTarget == null)
		{
			return false;
		}

		PlayerControl target = this.tmpTarget;
		this.tmpTarget = null;
		return this.ability.ExecuteWanted(
			this.GameControlId,
			localPlayer,
			target);
	}

	public void Update(PlayerControl rolePlayer)
	{
		if (!GameProgressSystem.IsTaskPhase ||
			Minigame.Instance != null ||
			rolePlayer.IsInValid())
		{
			this.visual?.HideDisplay();
			return;
		}

		bool hasBountyHunter =
			this.AnotherRole is not null &&
			this.AnotherRole.Core.Id == ExtremeRoleId.BountyHunter;
		this.visual?.Update(this.GameControlId, Time.deltaTime, hasBountyHunter);
	}

	public void IntroBeginSetUp()
	{
	}

	public void IntroEndSetUp()
	{
		this.visual?.IntroEndSetUp();
	}

	public void ResetOnMeetingStart()
	{
		this.tmpTarget = null;
		this.visual?.OnMeetingStart();
	}

	public void ResetOnMeetingEnd(NetworkedPlayerInfo? exiledPlayer = null)
	{
		this.ability?.OnMeetingEnd(this.GameControlId, exiledPlayer);
		this.visual?.OnMeetingEnd();
	}

	public void HookMurderPlayer(PlayerControl source, PlayerControl target)
	{
		PlayerControl localPlayer = PlayerControl.LocalPlayer;
		if (localPlayer == null || this.ability is null)
		{
			return;
		}

		if (this.ability.OnMurderPlayer(this.GameControlId, localPlayer, source, target))
		{
			this.visual?.HideDisplay();
		}
	}

	public override void RolePlayerKilledAction(PlayerControl rolePlayer, PlayerControl killerPlayer)
	{
		hideIfLocalPlayer(rolePlayer);
	}

	public override void ExiledAction(PlayerControl rolePlayer)
	{
		hideIfLocalPlayer(rolePlayer);
	}

	public void AllReset(PlayerControl rolePlayer)
	{
		this.tmpTarget = null;
		this.visual?.CleanUp();
	}

	public override string GetRolePlayerNameTag(
		SingleRoleBase targetRole,
		byte targetPlayerId)
	{
		string baseTag = base.GetRolePlayerNameTag(targetRole, targetPlayerId);
		string brokerTag = this.visual is not null
			? this.visual.GetRolePlayerNameTag(this.GameControlId, targetPlayerId)
			: string.Empty;
		return string.Concat(baseTag, brokerTag);
	}

	public override bool IsSameTeam(SingleRoleBase targetRole)
	{
		if (targetRole.Core.Id == ExtremeRoleId.Broker &&
			this.IsSameControlId(targetRole))
		{
			return true;
		}

		return base.IsSameTeam(targetRole);
	}

	public override string GetFullDescription()
	{
		string targetName = getCurrentTargetName();
		return string.Concat(
			base.GetFullDescription(),
			$"\n{Tr.GetString("BrokerCurrentTarget")}: {targetName}");
	}

	protected override void CreateSpecificOption(
		AutoParentSetOptionCategoryFactory factory)
	{
		IRoleAbility.CreateAbilityCountOption(factory, 3, 15);

		factory.CreateFloatOption(
			Option.WantedRange,
			1.5f,
			0.5f,
			5.0f,
			0.25f);

		factory.CreateBoolOption(
			Option.IsExcludeFakeImpostor,
			true);

		factory.CreateFloatOption(
			Option.KillCoolReduceTime,
			5.0f,
			0.0f,
			60.0f,
			0.5f,
			format: OptionUnit.Second);

		factory.CreateFloatOption(
			Option.AbilityCoolReduceTime,
			5.0f,
			0.0f,
			60.0f,
			0.5f,
			format: OptionUnit.Second);

		factory.CreateIntOption(
			Option.AddAbilityCount,
			0,
			0,
			5,
			1,
			format: OptionUnit.Shot);

		var arrowOption = factory.CreateBoolOption(
			Option.IsShowArrow,
			false);

		factory.CreateFloatOption(
			Option.ArrowUpdateCycle,
			10.0f,
			1.0f,
			120.0f,
			0.5f,
			new ParentActive(arrowOption),
			format: OptionUnit.Second);
	}

	protected override void RoleSpecificInit()
	{
		var loader = this.Loader;
		BrokerConfig config = new(
			WantedRange: loader.GetValue<Option, float>(Option.WantedRange),
			IsExcludeFakeImpostor: loader.GetValue<Option, bool>(Option.IsExcludeFakeImpostor),
			KillCoolReduceTime: loader.GetValue<Option, float>(Option.KillCoolReduceTime),
			AbilityCoolReduceTime: loader.GetValue<Option, float>(Option.AbilityCoolReduceTime),
			AddAbilityCount: loader.GetValue<Option, int>(Option.AddAbilityCount),
			IsShowArrow: loader.GetValue<Option, bool>(Option.IsShowArrow),
			ArrowUpdateCycle: loader.GetValue<Option, float>(Option.ArrowUpdateCycle));

		BrokerSystem system = BrokerSystem.GetOrRegister();
		this.status = new BrokerStatusModel(config, system);
		this.ability = new BrokerAbilityHandler(this.status);
		this.visual = new BrokerVisual(this.status);
		this.AbilityClass = this.ability;
		this.tmpTarget = null;
	}

	private void hideIfLocalPlayer(PlayerControl rolePlayer)
	{
		PlayerControl localPlayer = PlayerControl.LocalPlayer;
		if (localPlayer != null &&
			rolePlayer != null &&
			rolePlayer.PlayerId == localPlayer.PlayerId)
		{
			this.tmpTarget = null;
			this.visual?.HideDisplay();
		}
	}

	private string getCurrentTargetName()
	{
		if (this.status is not null &&
			this.status.TryGetCurrentTarget(this.GameControlId, out BrokerSystem.WantedTarget target) &&
			Player.TryGetPlayerControl(target.TargetPlayerId, out PlayerControl? targetPlayer) &&
			targetPlayer.IsAlive() &&
			targetPlayer.Data != null)
		{
			return targetPlayer.Data.PlayerName;
		}

		return Tr.GetString("BrokerNoTarget");
	}
}
