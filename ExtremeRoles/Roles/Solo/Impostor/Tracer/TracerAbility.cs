using System.Collections.Generic;

using UnityEngine;

using ExtremeRoles.Extension.Player;
using ExtremeRoles.Helper;
using ExtremeRoles.Module;
using ExtremeRoles.Roles.API.Interface.Ability;

namespace ExtremeRoles.Roles.Solo.Impostor.Tracer;

public sealed class TracerAbility(TracerStatus status) : IAbility
{
	private readonly record struct PlayerArrow(Arrow Main, TMPro.TextMeshPro Text)
	{
		public void SetActive(bool active)
		{
			this.Main.SetActive(active);
		}
		public void UpdateTarget(Vector3 position)
		{
			this.Main.UpdateTarget(position);
		}
		public void SetText(string text)
		{
			this.Text.text = text;
		}
		public void Clear()
		{
			this.Main.Clear();
		}
	}

	private readonly TracerStatus status = status;
	private readonly Dictionary<byte, PlayerArrow> arrows = [];

	public void Update(PlayerControl rolePlayer)
	{
		var rolePlayerPos = rolePlayer.GetTruePosition();
		foreach (var player in this.status.TargetPlayer)
		{
			if (player.IsAlive())
			{
				if (!this.arrows.TryGetValue(player.PlayerId, out var arrow))
				{
					arrow = createArrow();
					this.arrows.Add(player.PlayerId, arrow);
				}

				arrow.SetActive(true);

				var pos = player.GetTruePosition();
				arrow.UpdateTarget(pos);

				float magnitude = (rolePlayerPos - pos).magnitude;
				arrow.SetText(Design.ColoredString(Color.black, $"{magnitude:0.0}"));
			}
			else if (this.arrows.TryGetValue(player.PlayerId, out var arrow))
			{
				arrow.SetActive(false);
			}
		}
	}

	public void SetActive(bool active)
	{
		foreach (var arrow in this.arrows.Values)
		{
			arrow.SetActive(active);
		}
	}

	public void CleanUp()
	{
		foreach (var arrow in this.arrows.Values)
		{
			arrow.Clear();
		}
		this.arrows.Clear();
	}

	private static PlayerArrow createArrow()
	{
		var playerArrow = new Arrow(new Color32(
			byte.MaxValue,
			byte.MaxValue,
			byte.MaxValue,
			byte.MaxValue));
		var text = Object.Instantiate(
			Prefab.Text, playerArrow.Main.transform);
		text.fontSize = text.fontSizeMax = text.fontSizeMin = 3.25f;
		Object.Destroy(text.fontMaterial);
		text.fontMaterial = Object.Instantiate(
			HudManager.Instance.UseButton.buttonLabelText.fontMaterial,
			playerArrow.Main.transform);
		text.gameObject.layer = 5;
		text.alignment = TMPro.TextAlignmentOptions.Center;
		text.transform.localPosition = new Vector3(0.0f, 0.0f, -800f);
		text.transform.localScale = new Vector3(1.0f, 1.0f, 1.0f);
		text.gameObject.SetActive(true);

		return new PlayerArrow(playerArrow, text);
	}
}
