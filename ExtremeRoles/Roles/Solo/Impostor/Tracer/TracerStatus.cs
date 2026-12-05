using ExtremeRoles.Roles.API.Interface.Status;
using System.Collections.Generic;

namespace ExtremeRoles.Roles.Solo.Impostor.Tracer;

public sealed class TracerStatus(float range, bool useMeetingButton, bool effectOnAdmin) : IStatusModel
{
	public bool UseMeetingButton { get; } = useMeetingButton;
	public float Range { get; } = range;
	public bool EffectOnAdmin { get; } = effectOnAdmin;

	private readonly List<PlayerControl> targetPlayer = [];
	private readonly HashSet<byte> targetPlayerId = [];
	
	public IReadOnlyList<PlayerControl> TargetPlayer => this.targetPlayer;

	public bool IsTargetPlayer(byte playerId) => this.targetPlayerId.Contains(playerId);

	public void AddTargetPlayer(byte playerId)
	{
		if (Helper.Player.TryGetPlayerControl(playerId, out PlayerControl player))
		{
			this.targetPlayer.Add(player);
			this.targetPlayerId.Add(playerId);
		}
	}

	public void AddTargetPlayer(PlayerControl player)
	{
		this.targetPlayer.Add(player);
		this.targetPlayerId.Add(player.PlayerId);
	}

	public void RemoveTargetPlayer(byte playerId)
	{
		this.targetPlayer.RemoveAll(p => p.PlayerId == playerId);
		this.targetPlayerId.Remove(playerId);
	}
}
