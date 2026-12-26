using System;
using System.Collections.Generic;
using System.Net;

using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.DebugApi.Recording;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance.Il2Cpp;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal readonly record struct DebugStatusDto(
	string Scene,
	string GameState,
	string Progress,
	bool IsHost,
	bool IsLobby,
	bool IsInGame,
	bool IsMeeting,
	bool IsEndGame,
	byte? MapId,
	int TotalPlayers,
	int AlivePlayers,
	int DummyPlayers,
	IReadOnlyList<string> ActiveSabotages,
	int ReservedRolesCount,
	bool IsMovementEmulating,
	bool IsRecording);

internal sealed class GetStatusHandler(
	RoleAssignment.IRoleReservationStore roleReservations,
	IMovementEmulatorState movementEmulator,
	IScreenRecordingController recordingController) : IRequestHandler
{
	private readonly RoleAssignment.IRoleReservationStore roleReservations = roleReservations;
	private readonly IMovementEmulatorState movementEmulator = movementEmulator;
	private readonly IScreenRecordingController recordingController = recordingController;

	public Action<HttpListenerContext> Request => this.handle;

	private void handle(HttpListenerContext context)
	{
		bool isLobby = LobbyBehaviour.Instance != null;
		bool isMeeting = MeetingHud.Instance != null;
		bool isEndGame = UnityEngine.GameObject.Find("EndGameNavigation") != null;
		bool isInGame = ShipStatus.Instance != null && !isLobby && !isEndGame;

		string scene = isLobby
			? "Lobby"
			: isEndGame
				? "EndGame"
				: isMeeting
					? "Meeting"
					: isInGame
						? "InGame"
						: "MainMenu";

		string gameState = AmongUsClient.Instance != null
			? AmongUsClient.Instance.GameState.ToString()
			: "None";

		string progress = "None";
		foreach (GameProgressSystem.Progress p in Enum.GetValues<GameProgressSystem.Progress>())
		{
			if (p != GameProgressSystem.Progress.None && GameProgressSystem.Is(p))
			{
				progress = p.ToString();
				break;
			}
		}

		bool isHost = AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;
		byte? mapId = GameOptionsManager.Instance != null && GameOptionsManager.Instance.CurrentGameOptions != null
			? GameOptionsManager.Instance.CurrentGameOptions.MapId
			: null;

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

		var sabotages = new List<string>();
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

		int reservedCount = this.roleReservations.Get()?.Assignments.Count ?? 0;

		DebugApiResponse.WriteOk(
			context.Response,
			new DebugStatusDto(
				scene,
				gameState,
				progress,
				isHost,
				isLobby,
				isInGame,
				isMeeting,
				isEndGame,
				mapId,
				totalPlayers,
				alivePlayers,
				dummyPlayers,
				sabotages,
				reservedCount,
				this.movementEmulator.IsActive,
				this.recordingController.IsRecording));
	}
}
