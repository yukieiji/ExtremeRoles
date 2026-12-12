using System;
using System.Collections.Generic;
using System.Net;

using AmongUs.GameOptions;

using ExtremeRoles.DebugApi.RoleAssignment;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

public sealed record RoleReservationEntryRequestDto(
	byte PlayerId,
	string? SoloRoleId,
	string? CombinationType,
	string? CombinationRoleId,
	int? GroupId,
	string? AnotherRoleId,
	string? VanillaRole);

public sealed record RoleReservationRequestDto(
	bool ClearAfterAssign = false,
	bool FillRestWithVanilla = false,
	IReadOnlyList<RoleReservationEntryRequestDto>? Assignments = null);

public sealed class GetRoleAssignHandler(RoleReservationStore roleReservations) : IRequestHandler
{
	private readonly RoleReservationStore roleReservations = roleReservations;

	public Action<HttpListenerContext> Request => Handle;

	private void Handle(HttpListenerContext context)
	{
		RoleReservationConfig? config = this.roleReservations.Get();
		DebugApiResponse.WriteOk(
			context.Response,
			config ?? new RoleReservationConfig(false, false, Array.Empty<RoleReservationEntry>()));
	}
}

public sealed class DeleteRoleAssignHandler(RoleReservationStore roleReservations) : IRequestHandler
{
	private readonly RoleReservationStore roleReservations = roleReservations;

	public Action<HttpListenerContext> Request => Handle;

	private void Handle(HttpListenerContext context)
	{
		this.roleReservations.Clear();
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Role reservations cleared."));
	}
}

public sealed class PostRoleAssignHandler(RoleReservationStore roleReservations) : IRequestHandler
{
	private readonly RoleReservationStore roleReservations = roleReservations;

	public Action<HttpListenerContext> Request => Handle;

	private void Handle(HttpListenerContext context)
	{
		RoleReservationRequestDto? body = DebugApiResponse.TryDeserializeBody<RoleReservationRequestDto>(context.Request);
		if (body is null || body.Assignments is null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, "Request body with Assignments is required.");
			return;
		}

		var entries = new List<RoleReservationEntry>(body.Assignments.Count);
		var parseErrors = new List<string>();

		for (int i = 0; i < body.Assignments.Count; i++)
		{
			RoleReservationEntryRequestDto dto = body.Assignments[i];
			if (!TryConvertEntry(dto, out RoleReservationEntry entry, out string error))
			{
				parseErrors.Add(error);
				continue;
			}
			entries.Add(entry);
		}

		if (parseErrors.Count > 0)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, string.Join("; ", parseErrors));
			return;
		}

		var config = new RoleReservationConfig(body.ClearAfterAssign, body.FillRestWithVanilla, entries);
		RoleReservationValidationResult validation = this.roleReservations.Set(config);
		if (!validation.IsValid)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, string.Join("; ", validation.Errors));
			return;
		}

		DebugApiResponse.WriteOk(context.Response, config);
	}

	private static bool TryConvertEntry(
		RoleReservationEntryRequestDto dto,
		out RoleReservationEntry entry,
		out string error)
	{
		entry = default;
		error = string.Empty;

		int? soloId = null;
		byte? combType = null;
		int? combRoleId = null;
		int? anotherId = null;
		byte? vanillaId = null;
		bool isImpostorTeam = false;

		if (!string.IsNullOrWhiteSpace(dto.SoloRoleId))
		{
			if (!Enum.TryParse(dto.SoloRoleId, true, out ExtremeRoleId parsedSolo) ||
				!ExtremeRoleManager.NormalRole.TryGetValue((int)parsedSolo, out SingleRoleBase? role))
			{
				error = $"Invalid SoloRoleId: {dto.SoloRoleId}";
				return false;
			}
			soloId = (int)parsedSolo;
			isImpostorTeam = role.Core.Team == ExtremeRoleType.Impostor;
		}

		if (!string.IsNullOrWhiteSpace(dto.CombinationType))
		{
			if (!Enum.TryParse(dto.CombinationType, true, out CombinationRoleType parsedComb))
			{
				error = $"Invalid CombinationType: {dto.CombinationType}";
				return false;
			}
			combType = (byte)parsedComb;

			if (string.IsNullOrWhiteSpace(dto.CombinationRoleId) ||
				!Enum.TryParse(dto.CombinationRoleId, true, out ExtremeRoleId parsedCombRole))
			{
				error = $"Invalid CombinationRoleId: {dto.CombinationRoleId}";
				return false;
			}
			combRoleId = (int)parsedCombRole;

			if (ExtremeRoleManager.CombRole.TryGetValue(combType.Value, out CombinationRoleManagerBase? manager))
			{
				foreach (MultiAssignRoleBase r in manager.Roles)
				{
					if (r.Core.Id == parsedCombRole)
					{
						isImpostorTeam = r.Core.Team == ExtremeRoleType.Impostor;
						break;
					}
				}
			}
		}

		if (!string.IsNullOrWhiteSpace(dto.AnotherRoleId))
		{
			if (!Enum.TryParse(dto.AnotherRoleId, true, out ExtremeRoleId parsedAnother))
			{
				error = $"Invalid AnotherRoleId: {dto.AnotherRoleId}";
				return false;
			}
			anotherId = (int)parsedAnother;
		}

		if (!string.IsNullOrWhiteSpace(dto.VanillaRole))
		{
			if (!Enum.TryParse(dto.VanillaRole, true, out RoleTypes parsedVanilla))
			{
				error = $"Invalid VanillaRole: {dto.VanillaRole}";
				return false;
			}
			vanillaId = (byte)parsedVanilla;
			isImpostorTeam = parsedVanilla is RoleTypes.Impostor or RoleTypes.Shapeshifter or RoleTypes.Phantom or RoleTypes.Viper;
		}

		entry = new RoleReservationEntry(
			dto.PlayerId,
			soloId,
			combType,
			combRoleId,
			dto.GroupId,
			anotherId,
			vanillaId,
			isImpostorTeam);
		return true;
	}
}
