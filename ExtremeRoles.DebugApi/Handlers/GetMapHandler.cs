using System;
using System.Collections.Generic;
using System.Net;

using UnityEngine;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Performance.Il2Cpp;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal readonly record struct DebugMapBoundsDto(
	float CenterX,
	float CenterY,
	float MinX,
	float MinY,
	float MaxX,
	float MaxY);

internal readonly record struct DebugMapRoomDto(
	string RoomId,
	int SystemTypeId,
	float X,
	float Y,
	DebugMapBoundsDto? Bounds);

internal readonly record struct DebugMapVentDto(
	int Id,
	string Name,
	float X,
	float Y,
	int? LeftId,
	int? CenterId,
	int? RightId);

internal readonly record struct DebugMapDoorDto(
	int Id,
	string Room,
	int SystemTypeId,
	float X,
	float Y,
	bool IsOpen);

internal readonly record struct DebugMapResponseDto(
	byte? MapId,
	string MapName,
	IReadOnlyList<DebugMapRoomDto> Rooms,
	IReadOnlyList<DebugMapVentDto> Vents,
	IReadOnlyList<DebugMapDoorDto> Doors,
	IReadOnlyList<string> ActiveSabotages);

internal sealed class GetMapHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		ShipStatus? ship = ShipStatus.Instance;
		if (ship == null)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				"ShipStatus is not available.");
			return;
		}

		bool hasGameOptions =
			GameOptionsManager.Instance != null &&
			GameOptionsManager.Instance.CurrentGameOptions != null;
		byte? mapId = hasGameOptions ? Map.Id : null;
		string mapName = hasGameOptions ? Map.Name : string.Empty;

		List<DebugMapRoomDto> rooms = collectRooms(ship);
		List<DebugMapVentDto> vents = collectVents(ship);
		List<DebugMapDoorDto> doors = collectDoors(ship);
		List<string> activeSabotages = collectActiveSabotages();

		DebugApiResponse.WriteOk(
			context.Response,
			new DebugMapResponseDto(
				mapId,
				mapName,
				rooms,
				vents,
				doors,
				activeSabotages));
	}

	private static List<DebugMapRoomDto> collectRooms(ShipStatus ship)
	{
		var rooms = new List<DebugMapRoomDto>();
		if (ship.AllRooms == null)
		{
			return rooms;
		}

		foreach (PlainShipRoom room in ship.AllRooms)
		{
			if (room == null)
			{
				continue;
			}

			Vector3 pos = room.transform.position;
			DebugMapBoundsDto? boundsDto = null;
			if (room.roomArea != null)
			{
				Bounds bounds = room.roomArea.bounds;
				boundsDto = new DebugMapBoundsDto(
					bounds.center.x,
					bounds.center.y,
					bounds.min.x,
					bounds.min.y,
					bounds.max.x,
					bounds.max.y);
			}

			rooms.Add(new DebugMapRoomDto(
				room.RoomId.ToString(),
				(int)room.RoomId,
				pos.x,
				pos.y,
				boundsDto));
		}

		return rooms;
	}

	private static List<DebugMapVentDto> collectVents(ShipStatus ship)
	{
		var vents = new List<DebugMapVentDto>();
		if (ship.AllVents == null)
		{
			return vents;
		}

		foreach (Vent vent in ship.AllVents)
		{
			if (vent == null)
			{
				continue;
			}

			Vector3 pos = vent.transform.position;
			string name = vent.gameObject != null ? vent.gameObject.name : string.Empty;
			int? leftId = vent.Left != null ? vent.Left.Id : null;
			int? centerId = vent.Center != null ? vent.Center.Id : null;
			int? rightId = vent.Right != null ? vent.Right.Id : null;

			vents.Add(new DebugMapVentDto(
				vent.Id,
				name,
				pos.x,
				pos.y,
				leftId,
				centerId,
				rightId));
		}

		return vents;
	}

	private static List<DebugMapDoorDto> collectDoors(ShipStatus ship)
	{
		var doors = new List<DebugMapDoorDto>();
		if (ship.AllDoors == null)
		{
			return doors;
		}

		foreach (OpenableDoor door in ship.AllDoors)
		{
			if (door == null)
			{
				continue;
			}

			Vector3 pos = door.transform.position;
			doors.Add(new DebugMapDoorDto(
				door.Id,
				door.Room.ToString(),
				(int)door.Room,
				pos.x,
				pos.y,
				door.IsOpen));
		}

		return doors;
	}

	private static List<string> collectActiveSabotages()
	{
		var sabotages = new List<string>();
		if (PlayerControl.LocalPlayer == null)
		{
			return sabotages;
		}

		foreach (PlayerTask task in PlayerControl.LocalPlayer.myTasks.GetFastEnumerator())
		{
			if (task == null)
			{
				continue;
			}

			if (PlayerTask.TaskIsEmergency(task) || task.TaskType == TaskTypes.MushroomMixupSabotage)
			{
				sabotages.Add(task.TaskType.ToString());
			}
		}

		return sabotages;
	}
}
