using ExtremeRoles.Core.Abstract;
using ExtremeRoles.Helper;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor.Tracer;
using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Generic;
using UnityEngine;



#nullable enable

namespace ExtremeRoles.Patches.MapOverlay;

public interface ICountMapBehavior
{
	void Update(CounterArea counterArea);
}

public class ZeroCountMapBehavior : ICountMapBehavior
{
	public void Update(CounterArea counterArea)
	{
		counterArea.UpdateCount(0);
	}
}

public sealed class DefaultCountMapBehavior(
	IModLogger logger,
	MapCountOverlay __instance,
	AdminDummySystem? system,
	IPlayerColorContainer? playerColor) : ICountMapBehavior
{
	private readonly IModLogger _logger = logger;
	private readonly MapCountOverlay __instance = __instance;
	private readonly AdminDummySystem? _system = system;
	private readonly IPlayerColorContainer? _playerColor = playerColor;

	public void Update(CounterArea counterArea)
	{
		if (!(ShipStatusCache.KeyedRoom.TryGetValue(
				counterArea.RoomType,
				out PlainShipRoom? plainShipRoom) &&
			plainShipRoom != null &&
			plainShipRoom.roomArea != null
		))
		{
			_logger.LogTrace($"Couldn't find counter for: {counterArea.RoomType}");
			return;
		}

		int hitNum = plainShipRoom.roomArea.OverlapCollider(__instance.filter, __instance.buffer);
		int showNum = 0;

		HashSet<byte> alreadyShowPlayerIds = new HashSet<byte>(hitNum);

		for (int j = 0; j < hitNum; j++)
		{
			Collider2D collider2D = __instance.buffer[j];
			if (collider2D.CompareTag("DeadBody") && __instance.includeDeadBodies)
			{
				if (collider2D.TryGetComponent<DeadBody>(out var deadBody) &&
					alreadyShowPlayerIds.Add(deadBody.ParentId))
				{
					showNum++;
					this._playerColor?.Add(deadBody);
				}
			}
			else if (!collider2D.isTrigger)
			{
				if (collider2D.TryGetComponent<PlayerControl>(out var playerControl) &&
					playerControl.Data != null &&
					!playerControl.Data.Disconnected &&
					!playerControl.Data.IsDead &&
					(__instance.showLivePlayerPosition || !playerControl.AmOwner) &&
					alreadyShowPlayerIds.Add(playerControl.PlayerId))
				{
					showNum++;
					this._playerColor?.Add(playerControl);
				}
			}
		}
		if (_system is not null &&
			_system.TryGet(counterArea.RoomType, out var dummyColor) &&
			dummyColor.Count != 0)
		{
			this._playerColor?.Add(dummyColor);
			showNum += dummyColor.Count;
		}

		this._playerColor?.Flash(counterArea.RoomType);
		counterArea.UpdateCount(showNum);
	}
}

public sealed class DummyCountMapBehavior(
	AdminDummySystem system,
	IPlayerColorContainer? playerColor
) : ICountMapBehavior
{
	private readonly AdminDummySystem _system = system;
	private readonly IPlayerColorContainer? _playerColor = playerColor;

	public void Update(CounterArea counterArea)
	{
		if (_system.TryGet(counterArea.RoomType, out var overrideDummyColor))
		{
			_playerColor?.Flash(counterArea.RoomType, overrideDummyColor);
			counterArea.UpdateCount(overrideDummyColor.Count);
		}
		else
		{
			counterArea.UpdateCount(0);
		}
	}
}

public interface IPlayerColorContainer
{
	public void Add(DeadBody deadBody);
	public void Add(PlayerControl player);
	public void Add(IReadOnlyList<int> colors);
	public void Flash(SystemTypes roomType);
	public void Flash(SystemTypes roomType, IReadOnlyList<int> colorIds);
}

public sealed class AwakeSupervisorPlayerColorContainer(Dictionary<SystemTypes, IReadOnlyList<int>> colors) : IPlayerColorContainer
{
	private readonly Dictionary<SystemTypes, IReadOnlyList<int>> _playerColors = colors;
	private readonly List<int> _colorIds = [];

	public void Add(DeadBody deadBody)
	{
		NetworkedPlayerInfo playerInfo = GameData.Instance.GetPlayerById(deadBody.ParentId);
		if (playerInfo != null)
		{
			this._colorIds.Add(playerInfo.DefaultOutfit.ColorId);
		}
	}
	public void Add(PlayerControl player)
	{
		this._colorIds.Add(player.Data.DefaultOutfit.ColorId);
	}
	public void Add(IReadOnlyList<int> colors)
	{
		this._colorIds.AddRange(colors);
	}

	public void Flash(SystemTypes roomType)
	{
		this._playerColors.Add(roomType, this._colorIds);
		this._colorIds.Clear();
	}

	public void Flash(SystemTypes roomType, IReadOnlyList<int> colorIds)
	{
		this.Add(colorIds);
		this.Flash(roomType);
	}
}

public sealed class TracerPlayerColorContainer(
	TracerStatus tracerStatus,
	Dictionary<SystemTypes, IReadOnlyList<int>> colors) : IPlayerColorContainer
{
	private readonly Dictionary<SystemTypes, IReadOnlyList<int>> _playerColors = colors;
	private List<int> targetPlayerColorId = [];

	public void Add(DeadBody deadBody)
	{
	}

	public void Add(PlayerControl player)
	{
		if (tracerStatus.IsAdminTargetPlayer(player))
		{
			this.targetPlayerColorId.Add(player.Data.DefaultOutfit.ColorId);
		}
	}

	public void Add(IReadOnlyList<int> colors)
	{
	}

	public void Flash(SystemTypes roomType)
	{
		if (this.targetPlayerColorId.Count > 0)
		{
			this._playerColors.Add(roomType, this.targetPlayerColorId);
		}
	}

	public void Flash(SystemTypes roomType, IReadOnlyList<int> colorIds)
	{
	}
}

public class MapCountOverlayUpdatePatchBody(IModLogger logger, IGameRuntime runtime)
{
	private readonly IModLogger _logger = logger;
	private readonly IGameRuntime _runtime = runtime;


	public IReadOnlyDictionary<SystemTypes, IReadOnlyList<int>> PlayerColors => _playerColors;
	private readonly Dictionary<SystemTypes, IReadOnlyList<int>> _playerColors = [];


	private float? _adminTimer = null;
	private TMPro.TextMeshPro? _timerText;

	private readonly IReadOnlySet<ExtremeRoleId> adminUseRole = new HashSet<ExtremeRoleId>()
	{
		ExtremeRoleId.Supervisor,
		ExtremeRoleId.Traitor,
		ExtremeRoleId.Doll
	};

	public static MapCountOverlayUpdatePatchBody Instance
	{
		get
		{
			if (_instance is null)
			{
				_instance = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<MapCountOverlayUpdatePatchBody>();
			}
			return _instance;
		}
	}
	private static MapCountOverlayUpdatePatchBody? _instance;

	public bool IsAbilityUse()
		=> IRoleAbility.IsLocalPlayerAbilityUse(adminUseRole);

	public void Initialize()
	{
		if (_timerText != null)
		{
			Object.Destroy(_timerText);
		}
		_adminTimer = null;
	}

	public bool Prefix(MapCountOverlay __instance)
	{
		if (!_runtime.TryGetGameContext(out var ctx) || 
			ctx.Roles.All.Count == 0) // <= ここは後でRoleAssignStateに置き換える
		{
			return true;
		}
		Override(__instance, ctx);
		return false;
	}

	private void Override(MapCountOverlay __instance, IGameContext ctx)
	{
		__instance.timer += Time.deltaTime;
		if (__instance.timer < 0.1f)
		{
			return;
		}

		__instance.timer = 0f;
		_playerColors.Clear();

		if (PlayerTask.PlayerHasTaskOfType<IHudOverrideTask>(PlayerControl.LocalPlayer))
		{
			HudOverrideTaskActiveMapCountOverlayUpdate(__instance);
			return;
		}

		if (__instance.isSab)
		{
			ActivateSabotageMapOvelay(__instance, false, Color.green);
		}

		IPlayerColorContainer? playerColorContainer = null;

		if (ctx.Roles.TryGetSafeCastedLocalRole<TracerRole>(out var tracer) &&
			tracer.Status is TracerStatus tracerStatus)
		{
			playerColorContainer = new TracerPlayerColorContainer(tracerStatus, _playerColors);
		}
		else if (ctx.Roles.TryGetSafeCastedLocalRole<Roles.Solo.Crewmate.Supervisor>(out var supervisor) &&
			supervisor.Boosted && supervisor.IsAbilityActive)
		{
			playerColorContainer = new AwakeSupervisorPlayerColorContainer(_playerColors);
		}

		ICountMapBehavior behavior =
			AdminDummySystem.TryGet(out var system) &&
			system.Mode is AdminDummySystem.DummyMode.Override ?
			new DummyCountMapBehavior(system, playerColorContainer) :
			new DefaultCountMapBehavior(_logger, __instance, system, playerColorContainer);

		CountUpdate(__instance, behavior);
	}

	public void Postfix(MapCountOverlay __instance)
    {

		if (!_runtime.TryGetGameContext(out var ctx) ||
			ctx.Roles.All.Count == 0) // <= ここは後でRoleAssignStateに置き換える
		{
			return;
		}

		var adminOpt = ctx.GlobalOption.Admin;

		if (adminOpt.Disable || // アドミン無効化してる
            !adminOpt.EnableLimit || //アドミン制限あるか
			IsAbilityUse())
        {
            return;
        }

        if (_timerText == null)
        {
            _timerText = Object.Instantiate(
                HudManager.Instance.KillButton.cooldownTimerText,
                __instance.transform);
            _timerText.transform.localPosition = new Vector3(3.4f, 2.7f, -9.0f);
            _timerText.name = "vitalTimer";
        }

		if (_adminTimer is null)
		{
			_adminTimer = GetAdminTimer(ctx);
		}

        if (_adminTimer > 0.0f)
        {
            _adminTimer -= Time.deltaTime;
        }

        _timerText.text = $"{Mathf.CeilToInt(_adminTimer.Value)}";
        _timerText.gameObject.SetActive(true);

        if (_adminTimer <= 0.0f)
        {
			Map.DisableAdmin();
            MapBehaviour.Instance.Close();
        }
    }

	private static void HudOverrideTaskActiveMapCountOverlayUpdate(MapCountOverlay __instance)
	{
		if (__instance.isSab)
		{
			CountUpdate(__instance, new ZeroCountMapBehavior());
			return;
		}
		ActivateSabotageMapOvelay(__instance, true, Palette.DisabledGrey);
	}

	private static void CountUpdate(MapCountOverlay __instance, ICountMapBehavior behavior)
	{
		foreach (var counterArea in __instance.CountAreas)
		{
			if (!counterArea.DetectiveExclusiveLocation)
			{
				behavior.Update(counterArea);
			}
		}
	}

	private static void ActivateSabotageMapOvelay(MapCountOverlay __instance, bool isActive, Color color)
	{
		__instance.isSab = isActive;
		__instance.BackgroundColor.SetColor(color);
		__instance.SabotageText.gameObject.SetActive(isActive);
	}

	private float GetAdminTimer(IGameContext ctx)
	{
		var adminOpt = ctx.GlobalOption.Admin;

		float result = adminOpt.LimitTime;

		_logger.LogTrace("---- AdminCondition ----");
		_logger.LogTrace($"IsRemoveAdmin:{adminOpt.Disable}");
		_logger.LogTrace($"EnableAdminLimit:{adminOpt.EnableLimit}");
		_logger.LogTrace($"AdminTime:{result}");

		return result;
	}
}



[HarmonyPatch(typeof(MapCountOverlay), nameof(MapCountOverlay.Update))]
public static class MapCountOverlayUpdatePatch
{
	public static IReadOnlyDictionary<SystemTypes, IReadOnlyList<int>> PlayerColor => MapCountOverlayUpdatePatchBody.Instance.PlayerColors;

	public static bool Prefix(MapCountOverlay __instance)
		=> MapCountOverlayUpdatePatchBody.Instance.Prefix(__instance);

	public static void Postfix(MapCountOverlay __instance)
		=> MapCountOverlayUpdatePatchBody.Instance.Postfix(__instance);

	public static bool IsAbilityUse()
		=> MapCountOverlayUpdatePatchBody.Instance.IsAbilityUse();

	public static void LoadOptionValue()
		=> MapCountOverlayUpdatePatchBody.Instance.Initialize();
}
