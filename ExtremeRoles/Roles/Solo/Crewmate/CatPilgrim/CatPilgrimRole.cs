using AmongUs.GameOptions;
using UnityEngine;

using ExtremeRoles.Helper;
using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption.Factory;
using ExtremeRoles.Module.CustomOption.Implemented;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.API.Interface.Status;

#nullable enable

namespace ExtremeRoles.Roles.Solo.Crewmate.CatPilgrim;

public sealed class CatPilgrimRole :
	SingleRoleBase,
	IRoleAwake<RoleTypes>,
	IRoleUpdate,
	IRoleResetMeeting,
	IRoleOnRevive,
	IRoleSpecialReset,
	ITryKillTo
{
	public enum Option
	{
		AwakeTaskGage,
		AbilityAwakeTaskGage,
		ReviveDelayTime,
		ActiveTime,
		MoveSpeed,
		KillCount,
		KillRange,
		ReviveHasOtherVision,
		ReviveVision,
		ReviveApplyEnvironmentVisionEffect,
	}

	public override bool IsAssignGhostRole => false;

	public override bool CanKill
	{
		get => this.status is not null && this.status.CanKill;
		set
		{
		}
	}

	public bool IsAwake => GameSystem.IsLobby || (this.status is not null && this.status.IsAwake);

	public RoleTypes NoneAwakeRole => RoleTypes.Crewmate;

	public override IStatusModel? Status => this.status;

	private CatPilgrimStatusModel? status;
	private CatPilgrimAbilityHandler? ability;

	public CatPilgrimRole() : base(
		RoleArgs.BuildCrewmate(
			ExtremeRoleId.CatPilgrim,
			ColorPalette.CatPilgrimCream))
	{
	}

	public string GetFakeOptionString() => string.Empty;

	public void Update(PlayerControl rolePlayer)
	{
		this.ability?.Update(rolePlayer, this);
	}

	public override void RolePlayerKilledAction(PlayerControl rolePlayer, PlayerControl killerPlayer)
	{
		this.ability?.OnPlayerKilled(rolePlayer, this);
	}

	public override void ExiledAction(PlayerControl rolePlayer)
	{
		this.ability?.OnPlayerExiled(this);
	}

	public void ReviveAction(PlayerControl player)
	{
		this.ability?.OnRevive(player, this);
	}

	public bool TryRolePlayerKillTo(PlayerControl rolePlayer, PlayerControl targetPlayer)
	{
		return this.ability is not null && this.ability.TryKillTo();
	}

	public void ResetOnMeetingStart()
	{

		this.ability?.ResetOnMeetingStart(PlayerControl.LocalPlayer, this);
	}

	public void ResetOnMeetingEnd(NetworkedPlayerInfo? exiledPlayer)
	{
		this.ability?.ResetOnMeetingEnd();
	}

	public void AllReset(PlayerControl rolePlayer)
	{
		this.ability?.AllReset(rolePlayer, this);
	}

	public override string GetColoredRoleName(bool isTruthColor)
	{
		if (isTruthColor || this.IsAwake)
		{
			return base.GetColoredRoleName(isTruthColor);
		}

		return Design.ColoredString(
			Palette.White,
			Tr.GetString(RoleTypes.Crewmate.ToString()));
	}

	public override string GetFullDescription()
		=> this.IsAwake ?
		Tr.GetString($"{this.Core.Id}FullDescription") :
		Tr.GetString($"{RoleTypes.Crewmate}FullDescription");

	public override string GetImportantText(bool isContainFakeTask)
		=> this.IsAwake ?
			base.GetImportantText(isContainFakeTask) :
			Design.ColoredString(
			Palette.White,
			$"{this.GetColoredRoleName(false)}: {Tr.GetString("crewImportantText")}");

	public override string GetIntroDescription()
		=> this.IsAwake ?
			base.GetIntroDescription() :
			Design.ColoredString(
				Palette.CrewmateBlue,
				PlayerControl.LocalPlayer.Data.Role.Blurb);

	public override Color GetNameColor(bool isTruthColor)
		=> isTruthColor || this.IsAwake ? base.GetNameColor(isTruthColor) : Palette.White;

	public override bool IsBlockShowMeetingRoleInfo()
		=> this.status is not null && this.status.IsBlockInfo;

	public override bool IsBlockShowPlayingRoleInfo()
		=> this.status is not null && this.status.IsBlockInfo;

	protected override void CreateSpecificOption(AutoParentSetOptionCategoryFactory factory)
	{
		factory.CreateIntOption(
			Option.AwakeTaskGage,
			50, 0, 100, 10,
			format: OptionUnit.Percentage);
		factory.CreateIntOption(
			Option.AbilityAwakeTaskGage,
			70, 0, 100, 10,
			format: OptionUnit.Percentage);
		factory.CreateFloatOption(
			Option.ReviveDelayTime,
			10.0f, 1.0f, 60.0f, 0.5f,
			format: OptionUnit.Second);
		factory.CreateFloatOption(
			Option.ActiveTime,
			10.0f, 1.0f, 60.0f, 0.5f,
			format: OptionUnit.Second);
		factory.CreateFloatOption(
			Option.MoveSpeed,
			1.5f, 1.0f, 3.0f, 0.1f,
			format: OptionUnit.Multiplier);
		factory.CreateIntOption(
			Option.KillCount,
			1, 1, GameSystem.VanillaMaxPlayerNum - 1, 1,
			format: OptionUnit.Shot);
		factory.CreateSelectionOption(
			Option.KillRange,
			OptionCreator.Range);

		var reviveVisionOpt = factory.CreateBoolOption(
			Option.ReviveHasOtherVision,
			false);
		var reviveVisionActive = new ParentActive(reviveVisionOpt);
		factory.CreateFloatOption(
			Option.ReviveVision,
			2.0f, 0.25f, 5.0f, 0.25f,
			reviveVisionActive,
			format: OptionUnit.Multiplier);
		factory.CreateBoolOption(
			Option.ReviveApplyEnvironmentVisionEffect,
			true,
			reviveVisionActive);
	}

	protected override void RoleSpecificInit()
	{
		var loader = this.Loader;
		var config = new CatPilgrimConfig(
			AwakeTaskGage: loader.GetValue<Option, int>(Option.AwakeTaskGage) / 100.0f,
			AbilityAwakeTaskGage: loader.GetValue<Option, int>(Option.AbilityAwakeTaskGage) / 100.0f,
			ReviveDelayTime: loader.GetValue<Option, float>(Option.ReviveDelayTime),
			ActiveTime: loader.GetValue<Option, float>(Option.ActiveTime),
			MoveSpeed: loader.GetValue<Option, float>(Option.MoveSpeed),
			MaxKillCount: loader.GetValue<Option, int>(Option.KillCount),
			KillRange: loader.GetValue<Option, int>(Option.KillRange),
			AwakeHasOtherVision: this.HasOtherVision,
			ReviveHasOtherVision: loader.GetValue<Option, bool>(Option.ReviveHasOtherVision),
			ReviveVision: loader.GetValue<Option, float>(Option.ReviveVision),
			ReviveApplyEnvironmentVisionEffect: loader.GetValue<Option, bool>(Option.ReviveApplyEnvironmentVisionEffect));

		this.status = new CatPilgrimStatusModel(config);
		this.ability = new CatPilgrimAbilityHandler(this.status, PlayerSpeedSystem.Get());
		this.AbilityClass = this.ability;
		this.HasOtherVision = this.status.IsAwake && config.AwakeHasOtherVision;
	}
}
