using System.Collections.Generic;

using UnityEngine;

using ExtremeRoles.Extension.Player;
using ExtremeRoles.Helper;
using ExtremeRoles.Module;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles.API.Interface.Visual;

using UnityObject = UnityEngine.Object;

#nullable enable

namespace ExtremeRoles.Roles.Combination.Broker;

public sealed class BrokerVisual(BrokerStatusModel status) : IVisual
{
	public const string TargetTag = "◎";

	private const float defaultIconX = 0.45f;
	private const float bountyHunterOffsetIconX = 1.15f;
	private const float defaultIconY = 0.35f;

	private readonly BrokerStatusModel status = status;

	private Dictionary<byte, PoolablePlayer> playerIcons = [];
	private Arrow? targetArrow;
	private byte? shownTargetId;
	private bool isIconActive;
	private bool isArrowActive;
	private float arrowUpdateTimer;

	public string GetRolePlayerNameTag(
		int gameControlId,
		byte targetPlayerId)
	{
		if (this.status.IsCurrentTarget(gameControlId, targetPlayerId))
		{
			return Design.ColoredString(
				Palette.ImpostorRed,
				$" {TargetTag}");
		}

		return string.Empty;
	}

	public void IntroEndSetUp()
	{
		HideDisplay();
		destroyPlayerIcons();
		this.playerIcons = Player.CreatePlayerIcon(
			scale: new Vector3(0.35f, 0.35f, 1.0f));
	}

	public void Update(
		int gameControlId,
		float deltaTime,
		bool hasBountyHunterAnotherRole)
	{
		if (!this.status.TryGetCurrentTarget(gameControlId, out BrokerSystem.WantedTarget target))
		{
			HideDisplay();
			return;
		}

		if (!Player.TryGetPlayerControl(target.TargetPlayerId, out PlayerControl? targetPlayer) ||
			targetPlayer.IsInValid())
		{
			this.status.ClearCurrentTarget(gameControlId);
			HideDisplay();
			return;
		}

		bool targetChanged =
			!this.shownTargetId.HasValue ||
			this.shownTargetId.Value != target.TargetPlayerId;

		updateIcon(target.TargetPlayerId, targetChanged, hasBountyHunterAnotherRole);

		if (this.status.Config.IsShowArrow)
		{
			updateArrow(targetPlayer, targetChanged, deltaTime);
		}
	}

	public void OnMeetingStart()
	{
		HideDisplay();
		this.arrowUpdateTimer = 0.0f;
	}

	public void OnMeetingEnd()
	{
		this.arrowUpdateTimer = 0.0f;
	}

	public void HideDisplay()
	{
		if (this.shownTargetId.HasValue &&
			this.playerIcons.TryGetValue(this.shownTargetId.Value, out PoolablePlayer? pool) &&
			pool != null)
		{
			pool.gameObject.SetActive(false);
		}

		this.shownTargetId = null;
		this.isIconActive = false;

		if (this.targetArrow != null)
		{
			this.targetArrow.SetActive(false);
		}

		this.isArrowActive = false;
	}

	public void CleanUp()
	{
		HideDisplay();

		if (this.targetArrow != null)
		{
			this.targetArrow.Clear();
			this.targetArrow = null;
		}

		destroyPlayerIcons();
	}

	private void destroyPlayerIcons()
	{
		foreach (PoolablePlayer pool in this.playerIcons.Values)
		{
			if (pool != null && pool.gameObject != null)
			{
				UnityObject.Destroy(pool.gameObject);
			}
		}

		this.playerIcons.Clear();
	}

	private void updateIcon(
		byte targetPlayerId,
		bool targetChanged,
		bool hasBountyHunterAnotherRole)
	{
		if (targetChanged &&
			this.shownTargetId.HasValue &&
			this.playerIcons.TryGetValue(this.shownTargetId.Value, out PoolablePlayer? prevPool) &&
			prevPool != null)
		{
			prevPool.gameObject.SetActive(false);
			this.isIconActive = false;
		}

		if (this.playerIcons.TryGetValue(targetPlayerId, out PoolablePlayer? pool) &&
			pool != null)
		{
			if (targetChanged || !this.isIconActive)
			{
				pool.gameObject.SetActive(true);
				this.isIconActive = true;
			}

			if (!pool.TryGetComponent<AspectPosition>(out AspectPosition aspectPosition))
			{
				aspectPosition = pool.gameObject.AddComponent<AspectPosition>();
			}

			aspectPosition.Alignment = AspectPosition.EdgeAlignments.LeftBottom;
			aspectPosition.anchorPoint = new Vector2(0.5f, 0.5f);
			aspectPosition.DistanceFromEdge = new Vector3(
				hasBountyHunterAnotherRole ? bountyHunterOffsetIconX : defaultIconX,
				defaultIconY);
			aspectPosition.AdjustPosition();
			this.shownTargetId = targetPlayerId;
		}
		else
		{
			this.shownTargetId = null;
			this.isIconActive = false;
		}
	}

	private void updateArrow(
		PlayerControl targetPlayer,
		bool targetChanged,
		float deltaTime)
	{
		this.arrowUpdateTimer -= deltaTime;

		if (targetChanged || this.targetArrow == null || this.arrowUpdateTimer <= 0.0f)
		{
			if (this.targetArrow == null)
			{
				this.targetArrow = new Arrow(Palette.ImpostorRed);
				this.isArrowActive = false;
			}

			this.targetArrow.UpdateTarget(targetPlayer.GetTruePosition());
			this.arrowUpdateTimer = this.status.Config.ArrowUpdateCycle;
		}

		if (!this.isArrowActive)
		{
			this.targetArrow.SetActive(true);
			this.isArrowActive = true;
		}

		this.targetArrow.Update();
	}
}
