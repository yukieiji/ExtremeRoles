using System;
using System.Collections.Generic;
using System.Net;

using InnerNet;

using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.DebugApi.Recording;
using ExtremeRoles.DebugApi.RoleAssignment;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance.Il2Cpp;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal enum DebugScene
{
	MainMenu,
	Lobby,
	InGame,
	Meeting,
	EndGame,
}

internal enum DebugClientRole
{
	None,
	Host,
	Client,
}

internal enum DebugFeatureState
{
	Idle,
	Active,
}

internal readonly record struct DebugGameStatusDto(
	InnerNetClient.GameStates State,
	GameProgressSystem.Progress Progress,
	DebugClientRole ClientRole,
	byte? MapId,
	IReadOnlyList<string> ActiveSabotages);

internal readonly record struct DebugPlayersSummaryDto(
	int Total,
	int Alive,
	int Dummy);

internal readonly record struct DebugToolsStatusDto(
	int ReservedRolesCount,
	DebugFeatureState MovementEmulation,
	RecordingState Recording);

internal readonly record struct DebugStatusDto(
	DebugScene Scene,
	DebugGameStatusDto Game,
	DebugPlayersSummaryDto Players,
	DebugToolsStatusDto Debug);

internal sealed class GetStatusHandler(
	IRoleReservationStore roleReservations,
	IMovementEmulatorState movementEmulator,
	IScreenRecordingController recordingController) : IRequestHandler
{
	private static readonly GameProgressSystem.Progress[] progressValues =
		Enum.GetValues<GameProgressSystem.Progress>();

	private readonly IRoleReservationStore roleReservations = roleReservations;
	private readonly IMovementEmulatorState movementEmulator = movementEmulator;
	private readonly IScreenRecordingController recordingController = recordingController;

	public Action<HttpListenerContext> Request => this.handle;

	private void handle(HttpListenerContext context)
	{
		DebugScene scene = resolveScene();
		InnerNetClient.GameStates gameState = AmongUsClient.Instance != null
			? AmongUsClient.Instance.GameState
			: InnerNetClient.GameStates.NotJoined;
		GameProgressSystem.Progress progress = resolveProgress();
		DebugClientRole clientRole = resolveClientRole();

		byte? mapId = GameOptionsManager.Instance != null && GameOptionsManager.Instance.CurrentGameOptions != null
			? GameOptionsManager.Instance.CurrentGameOptions.MapId
			: null;

		DebugPlayersSummaryDto playersSummary = buildPlayersSummary();
		List<string> sabotages = buildActiveSabotages();

		int reservedCount = this.roleReservations.Get()?.Assignments.Count ?? 0;
		DebugFeatureState movementState = this.movementEmulator.IsActive
			? DebugFeatureState.Active
			: DebugFeatureState.Idle;

		DebugApiResponse.WriteOk(
			context.Response,
			new DebugStatusDto(
				scene,
				new DebugGameStatusDto(
					gameState,
					progress,
					clientRole,
					mapId,
					sabotages),
				playersSummary,
				new DebugToolsStatusDto(
					reservedCount,
					movementState,
					this.recordingController.State)));
	}

	private static DebugScene resolveScene()
	{
		if (LobbyBehaviour.Instance != null)
		{
			return DebugScene.Lobby;
		}

		if (UnityEngine.GameObject.Find("EndGameNavigation") != null)
		{
			return DebugScene.EndGame;
		}

		if (MeetingHud.Instance != null)
		{
			return DebugScene.Meeting;
		}

		if (ShipStatus.Instance != null)
		{
			return DebugScene.InGame;
		}

		return DebugScene.MainMenu;
	}

	private static DebugClientRole resolveClientRole()
	{
		if (AmongUsClient.Instance == null
			|| AmongUsClient.Instance.GameState == InnerNetClient.GameStates.NotJoined)
		{
			return DebugClientRole.None;
		}

		return AmongUsClient.Instance.AmHost
			? DebugClientRole.Host
			: DebugClientRole.Client;
	}

	private static GameProgressSystem.Progress resolveProgress()
	{
		foreach (GameProgressSystem.Progress p in progressValues)
		{
			if (p != GameProgressSystem.Progress.None && GameProgressSystem.Is(p))
			{
				return p;
			}
		}

		return GameProgressSystem.Progress.None;
	}

	private static DebugPlayersSummaryDto buildPlayersSummary()
	{
		int totalPlayers = 0;
		int alivePlayers = 0;
		int dummyPlayers = 0;
		if (GameData.Instance != null)
		{
			foreach (NetworkedPlayerInfo info in GameData.Instance.AllPlayers.GetFastEnumerator())
			{
				if (info == null)
				{
					continue;
				}

				totalPlayers++;
				if (!info.IsDead && !info.Disconnected)
				{
					alivePlayers++;
				}

				if (info.Object != null && info.Object.isDummy)
				{
					dummyPlayers++;
				}
			}
		}

		return new DebugPlayersSummaryDto(totalPlayers, alivePlayers, dummyPlayers);
	}

	private static List<string> buildActiveSabotages()
	{
		List<string> sabotages = [];
		if (PlayerControl.LocalPlayer != null)
		{
			foreach (PlayerTask task in PlayerControl.LocalPlayer.myTasks.GetFastEnumerator())
			{
				if (task != null && PlayerTask.TaskIsEmergency(task))
				{
					sabotages.Add(task.TaskType.ToString());
				}
			}
		}

		return sabotages;
	}
}
