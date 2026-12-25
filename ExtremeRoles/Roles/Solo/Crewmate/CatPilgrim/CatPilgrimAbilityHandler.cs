using TMPro;
using UnityEngine;

using ExtremeRoles.Helper;
using ExtremeRoles.Module;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.Behavior.Interface;
using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Extension.State;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.API.Interface.Ability;
using ExtremeRoles.Roles.Solo.Neutral.Queen;
using ExtremeRoles.Extension.Player;

#nullable enable

namespace ExtremeRoles.Roles.Solo.Crewmate.CatPilgrim;

public sealed class CatPilgrimAbilityHandler : IAbility
{
	internal const float ReadyCooldown = 0.1f;
	internal const float HauntShakeThreshold = 5.0f;
	internal const float HauntShakeAmplitude = 0.07f;
	internal readonly Vector3 HauntTimerBasePosition = new Vector3(0.0f, -1.0f, -250.0f);

	private readonly CatPilgrimStatusModel status;
	private readonly PlayerSpeedSystem speedSystem;
	private readonly PlayerReviver playerReviver;
	private TextMeshPro? killCountText;
	private TextMeshPro? hauntTimerText;
	private byte? pendingCleanBodyPlayerId;

	public CatPilgrimAbilityHandler(
		CatPilgrimStatusModel status,
		PlayerSpeedSystem speedSystem)
	{
		this.status = status;
		this.speedSystem = speedSystem;
		this.playerReviver = new PlayerReviver(status.Config.ReviveDelayTime, null);
		this.killCountText = null;
		this.hauntTimerText = null;
		this.pendingCleanBodyPlayerId = null;
	}

	internal void Update(PlayerControl rolePlayer, SingleRoleBase role)
	{
		if (rolePlayer.IsInValid() && this.status.IsBlockInfo)
		{
			hideChat();
		}

		if (!GameProgressSystem.IsTaskPhase)
		{
			return;
		}

		if (rolePlayer.Data != null &&
			!rolePlayer.Data.IsDead &&
			(!this.status.IsAwake || this.status.Phase == RevivePhase.BeforeAbilityAwake) &&
			rolePlayer.Data.Tasks != null &&
			rolePlayer.Data.Tasks.Count > 0)
		{
			float gage = Player.GetPlayerTaskGage(rolePlayer);
			if (this.status.TryAwake(gage))
			{
				role.HasOtherVision = this.status.Config.AwakeHasOtherVision;
			}

			this.status.TryPromoteToReady(gage);
		}

		if (this.status.Phase == RevivePhase.WaitingToRevive)
		{
			if (ServantRole.IsMeServantAndQueenDead(rolePlayer))
			{
				this.cancelReviver();
				this.status.Consume();
			}
			else
			{
				this.playerReviver.Update();
			}
		}
		else if (this.status.Phase == RevivePhase.Haunting)
		{
			if (rolePlayer.Data == null || rolePlayer.Data.IsDead)
			{
				this.deactivateHauntingState(role);
				this.status.Consume();
				return;
			}

			this.ensureKillCountText();
			this.updateHauntTimerText();
			if (this.status.TickHauntTimer(Time.deltaTime))
			{
				this.expireHaunting(rolePlayer, role);
			}
		}
	}

	internal void OnPlayerKilled(PlayerControl rolePlayer, SingleRoleBase role)
	{
		if (this.status.Phase == RevivePhase.BeforeAbilityAwake &&
			rolePlayer.Data != null &&
			rolePlayer.Data.Tasks != null &&
			rolePlayer.Data.Tasks.Count > 0)
		{
			this.status.TryPromoteToReady(Player.GetPlayerTaskGage(rolePlayer));
		}

		if (this.status.Phase == RevivePhase.Ready && !ServantRole.IsMeServantAndQueenDead(rolePlayer))
		{
			this.status.StartWaitingToRevive();
			RPCOperator.CleanDeadBody(rolePlayer.PlayerId);

			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if (localPlayer != null && rolePlayer.PlayerId == localPlayer.PlayerId)
			{
				Player.RpcCleanDeadBody(rolePlayer.PlayerId);
				this.playerReviver.Start(rolePlayer);
			}
		}
		else if (this.status.Phase == RevivePhase.Haunting)
		{
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if (localPlayer != null && rolePlayer.PlayerId == localPlayer.PlayerId)
			{
				this.deactivateHauntingState(role);
			}

			this.status.Consume();
			if (MeetingHud.Instance == null)
			{
				RPCOperator.CleanDeadBody(rolePlayer.PlayerId);
			}
		}
		else
		{
			this.status.Consume();
		}
	}

	internal void OnPlayerExiled(SingleRoleBase role)
	{
		this.cancelReviver();
		this.deactivateHauntingState(role);
		this.status.Consume();
	}

	internal void OnRevive(PlayerControl revivePlayer, SingleRoleBase role)
	{
		this.status.StartHaunting();
		ResetLocalPlayerCooldowns();

		PlayerControl localPlayer = PlayerControl.LocalPlayer;
		if (localPlayer != null && revivePlayer.PlayerId == localPlayer.PlayerId)
		{
			role.HasOtherKillCool = true;
			role.KillCoolTime = ReadyCooldown;
			role.HasOtherKillRange = true;
			role.KillRange = this.status.Config.KillRange;

			if (this.status.Config.ReviveHasOtherVision)
			{
				role.HasOtherVision = true;
				role.Vision = this.status.Config.ReviveVision;
				role.IsApplyEnvironmentVision = this.status.Config.ReviveApplyEnvironmentVisionEffect;
			}

			this.speedSystem.UpdateSelfSpeed(this.status.Config.MoveSpeed);
			revivePlayer.killTimer = ReadyCooldown;
			this.ensureKillCountText();
			this.updateHauntTimerText();
		}
	}

	internal bool TryKillTo()
	{
		if (!this.status.TryConsumeKill())
		{
			return false;
		}

		this.updateKillCountText();
		if (!this.status.CanKill)
		{
			this.hideKillCountText();
			if (HudManager.Instance != null && HudManager.Instance.KillButton != null)
			{
				HudManager.Instance.KillButton.SetDisabled();
			}
		}

		return true;
	}

	internal void ResetOnMeetingStart(PlayerControl? localPlayer, SingleRoleBase role)
	{
		if (this.status.Phase == RevivePhase.WaitingToRevive)
		{
			this.cancelReviver();
			this.status.Consume();
		}
		else if (this.status.Phase == RevivePhase.Haunting)
		{
			this.deactivateHauntingState(role);
			this.status.Consume();

			if (localPlayer != null && localPlayer.Data != null && !localPlayer.Data.IsDead)
			{
				byte id = localPlayer.PlayerId;
				this.pendingCleanBodyPlayerId = id;
				Player.RpcUncheckMurderPlayer(id, id, byte.MinValue);
				ExtremeRolesPlugin.ShipState.RpcReplaceDeadReason(id, ExtremeShipStatus.PlayerStatus.Dead);
			}
		}
	}

	internal void ResetOnMeetingEnd()
	{
		if (this.pendingCleanBodyPlayerId.HasValue)
		{
			this.pendingCleanBodyPlayerId = null;
		}
	}

	internal void AllReset(PlayerControl rolePlayer, SingleRoleBase role)
	{
		this.cancelReviver();

		PlayerControl localPlayer = PlayerControl.LocalPlayer;
		if (localPlayer != null && rolePlayer != null && rolePlayer.PlayerId == localPlayer.PlayerId)
		{
			this.deactivateHauntingState(role);
		}

		this.status.Consume();
	}

	internal static void ResetLocalPlayerCooldowns()
	{
		PlayerControl localPlayer = PlayerControl.LocalPlayer;
		if (localPlayer.IsInValid())
		{
			return;
		}

		SingleRoleBase localRole = ExtremeRoleManager.GetLocalPlayerRole();
		if (localRole.CanKill())
		{
			localPlayer.killTimer = ReadyCooldown;
		}

		var (ability1, ability2) = ExtremeRoleManager.GetInterfaceCastedLocalRole<IRoleAbility>();
		if (ability1 != null && ability1.Button != null)
		{
			ability1.Button.SetCooldownTimer(ReadyCooldown);
		}

		if (ability2 != null && ability2.Button != null)
		{
			ability2.Button.SetCooldownTimer(ReadyCooldown);
		}
	}

	internal static Vector3 CalculateHauntTimerPosition(
		float remainingTime,
		Vector3 basePos,
		float offsetX,
		float offsetY)
	{
		if (remainingTime > HauntShakeThreshold)
		{
			return basePos;
		}

		return new Vector3(
			basePos.x + offsetX,
			basePos.y + offsetY,
			basePos.z);
	}

	private void expireHaunting(PlayerControl rolePlayer, SingleRoleBase role)
	{
		byte id = rolePlayer.PlayerId;
		this.deactivateHauntingState(role);
		this.status.Consume();
		Player.RpcUncheckMurderPlayer(id, id, byte.MinValue);
		Player.RpcCleanDeadBody(id);
		ExtremeRolesPlugin.ShipState.RpcReplaceDeadReason(id, ExtremeShipStatus.PlayerStatus.Dead);
	}

	private void cancelReviver()
	{
		this.playerReviver.Reset();
		this.playerReviver.Release();
	}

	private void deactivateHauntingState(SingleRoleBase role)
	{
		this.speedSystem.UpdateSelfSpeed(0.0f);
		this.hideKillCountText();
		this.hideHauntTimerText();
		role.HasOtherKillCool = false;
		role.HasOtherKillRange = false;
	}

	private void ensureKillCountText()
	{
		if (!this.status.CanKill)
		{
			return;
		}

		if (this.killCountText == null && HudManager.Instance != null && HudManager.Instance.KillButton != null)
		{
			this.killCountText = ICountBehavior.CreateCountText(HudManager.Instance.KillButton);
			this.killCountText.name = ExtremeAbilityButton.AditionalInfoName;
		}

		this.updateKillCountText();
		if (this.killCountText != null)
		{
			this.killCountText.gameObject.SetActive(true);
		}
	}

	private void updateKillCountText()
	{
		if (this.killCountText != null)
		{
			this.killCountText.text = Tr.GetString(
				ICountBehavior.DefaultButtonCountText,
				this.status.RemainingKillCount);
		}
	}

	private void hideKillCountText()
	{
		if (this.killCountText != null)
		{
			this.killCountText.gameObject.SetActive(false);
		}
	}

	private void updateHauntTimerText()
	{
		if (this.hauntTimerText == null &&
			HudManager.Instance != null &&
			HudManager.Instance.KillButton != null &&
			Camera.main != null)
		{
			this.hauntTimerText = Object.Instantiate(
				HudManager.Instance.KillButton.cooldownTimerText,
				Camera.main.transform,
				false);
			this.hauntTimerText.enableWordWrapping = false;
			this.hauntTimerText.transform.localPosition = HauntTimerBasePosition;
		}

		if (this.hauntTimerText == null)
		{
			return;
		}

		float remaining = this.status.RemainingHauntTime;
		this.hauntTimerText.gameObject.SetActive(true);
		this.hauntTimerText.text = string.Format(
			Tr.GetString("catPilgrimHauntTimer"),
			Mathf.CeilToInt(remaining));

		float offsetX = UnityEngine.Random.Range(-HauntShakeAmplitude, HauntShakeAmplitude);
		float offsetY = UnityEngine.Random.Range(-HauntShakeAmplitude, HauntShakeAmplitude);
		this.hauntTimerText.transform.localPosition = CalculateHauntTimerPosition(
			remaining,
			HauntTimerBasePosition,
			offsetX,
			offsetY);
	}

	private void hideHauntTimerText()
	{
		if (this.hauntTimerText != null)
		{
			this.hauntTimerText.gameObject.SetActive(false);
		}
	}

	private static void hideChat()
	{
		if (HudManager.Instance != null && HudManager.Instance.Chat != null)
		{
			HudManager.Instance.Chat.gameObject.SetActive(false);
		}
	}
}
