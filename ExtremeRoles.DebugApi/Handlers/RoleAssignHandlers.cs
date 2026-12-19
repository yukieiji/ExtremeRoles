using System;
using System.Collections.Generic;
using System.Net;

using AmongUs.GameOptions;

using ExtremeRoles.DebugApi.RoleAssignment;
using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.RoleAssign;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed record RoleReservationEntryRequestDto(
	byte PlayerId,
	string? SoloRoleId,
	string? CombinationType,
	string? CombinationRoleId,
	int? GroupId,
	string? AnotherRoleId,
	string? VanillaRole);

internal sealed record RoleReservationRequestDto(
	bool ClearAfterAssign,
	IReadOnlyList<RoleReservationEntryRequestDto>? Assignments);

internal sealed class GetRoleAssignHandler(IRoleReservationStore roleReservations) : IRequestHandler
{
	private readonly IRoleReservationStore roleReservations = roleReservations;

	public Action<HttpListenerContext> Request => handle;

	private void handle(HttpListenerContext context)
	{
		RoleReservationConfig? config = this.roleReservations.Get();
		DebugApiResponse.WriteOk(
			context.Response,
			config ?? new RoleReservationConfig(false, Array.Empty<RoleReservationEntry>()));
	}
}

internal sealed class DeleteRoleAssignHandler(IRoleReservationStore roleReservations) : IRequestHandler
{
	private readonly IRoleReservationStore roleReservations = roleReservations;

	public Action<HttpListenerContext> Request => handle;

	private void handle(HttpListenerContext context)
	{
		this.roleReservations.Clear();
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Role reservations cleared."));
	}
}

internal sealed class PostRoleAssignHandler(IRoleReservationStore roleReservations) : IRequestHandler
{
	private readonly IRoleReservationStore roleReservations = roleReservations;

	public Action<HttpListenerContext> Request => handle;

	private void handle(HttpListenerContext context)
	{
		if (!DebugApiResponse.TryReadBody<RoleReservationRequestDto>(
			context.Request,
			out RoleReservationRequestDto? body,
			out string readError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, readError);
			return;
		}

		if (body is null || body.Assignments is null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, "Request body with Assignments is required.");
			return;
		}

		var entries = new List<RoleReservationEntry>(body.Assignments.Count);
		var parseErrors = new List<string>();
		var combRequirements = new Dictionary<byte, CombinationGroupRequirement>();

		for (int i = 0; i < body.Assignments.Count; i++)
		{
			RoleReservationEntryRequestDto dto = body.Assignments[i];
			if (!tryConvertEntry(dto, combRequirements, out RoleReservationEntry entry, out string error))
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

		var config = new RoleReservationConfig(body.ClearAfterAssign, entries);
		RoleReservationValidationResult validation = this.roleReservations.Set(config, combRequirements);
		if (!validation.IsValid)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, string.Join("; ", validation.Errors));
			return;
		}

		DebugApiResponse.WriteOk(context.Response, config);
	}

	private static bool tryConvertEntry(
		RoleReservationEntryRequestDto dto,
		Dictionary<byte, CombinationGroupRequirement> combRequirements,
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
		CombinationRoleManagerBase? combManager = null;

		if (!string.IsNullOrWhiteSpace(dto.SoloRoleId))
		{
			if (!Enum.TryParse(dto.SoloRoleId, true, out ExtremeRoleId parsedSolo))
			{
				error = $"Invalid SoloRoleId: {dto.SoloRoleId}";
				return false;
			}

			if (isLiberalBaseRole(parsedSolo))
			{
				if (!hasRoleOptionCategory(OptionTab.GeneralTab, (int)SpawnOptionCategory.LiberalSetting))
				{
					error = $"Option values not found for SoloRoleId: {dto.SoloRoleId}";
					return false;
				}
				soloId = (int)parsedSolo;
				isImpostorTeam = false;
			}
			else if (ExtremeRoleManager.NormalRole.TryGetValue((int)parsedSolo, out SingleRoleBase? role))
			{
				if (!hasRoleOptionCategory(role.Tab, ExtremeRoleManager.GetRoleGroupId(parsedSolo)))
				{
					error = $"Option values not found for SoloRoleId: {dto.SoloRoleId}";
					return false;
				}
				soloId = (int)parsedSolo;
				isImpostorTeam = role.Core.Team == ExtremeRoleType.Impostor;
			}
			else
			{
				error = $"Invalid SoloRoleId: {dto.SoloRoleId}";
				return false;
			}
		}

		if (!string.IsNullOrWhiteSpace(dto.CombinationType))
		{
			if (!Enum.TryParse(dto.CombinationType, true, out CombinationRoleType parsedComb) ||
				!ExtremeRoleManager.CombRole.TryGetValue((byte)parsedComb, out combManager))
			{
				error = $"Invalid CombinationType: {dto.CombinationType}";
				return false;
			}
			combType = (byte)parsedComb;

			if (!OptionManager.Instance.TryGetCategory(
				OptionTab.CombinationTab,
				ExtremeRoleManager.GetCombRoleGroupId(parsedComb),
				out OptionCategory? combCate) ||
				combCate.Count == 0)
			{
				error = $"Option values not found for CombinationType: {dto.CombinationType}";
				return false;
			}

			if (string.IsNullOrWhiteSpace(dto.CombinationRoleId) ||
				!Enum.TryParse(dto.CombinationRoleId, true, out ExtremeRoleId parsedCombRole))
			{
				error = $"Invalid CombinationRoleId: {dto.CombinationRoleId}";
				return false;
			}

			if (!tryResolveCombinationRole(combManager, parsedCombRole, out bool combIsImpostor))
			{
				error = $"CombinationRoleId '{dto.CombinationRoleId}' does not belong to CombinationType '{dto.CombinationType}'.";
				return false;
			}

			combRoleId = (int)parsedCombRole;
			isImpostorTeam = combIsImpostor;

			if (!combRequirements.ContainsKey(combType.Value))
			{
				combRequirements.Add(
					combType.Value,
					buildCombinationRequirement(combType.Value, parsedComb, combManager, combCate));
			}
		}

		if (!string.IsNullOrWhiteSpace(dto.AnotherRoleId))
		{
			if (!Enum.TryParse(dto.AnotherRoleId, true, out ExtremeRoleId parsedAnother) ||
				!ExtremeRoleManager.NormalRole.TryGetValue((int)parsedAnother, out SingleRoleBase? anotherRole))
			{
				error = $"Invalid AnotherRoleId: {dto.AnotherRoleId}";
				return false;
			}
			if (!hasRoleOptionCategory(anotherRole.Tab, ExtremeRoleManager.GetRoleGroupId(parsedAnother)))
			{
				error = $"Option values not found for AnotherRoleId: {dto.AnotherRoleId}";
				return false;
			}

			bool anotherIsImpostor = anotherRole.Core.Team == ExtremeRoleType.Impostor;
			if (combManager is ConstCombinationRoleManagerBase && isImpostorTeam != anotherIsImpostor)
			{
				error = $"AnotherRoleId '{dto.AnotherRoleId}' team conflicts with fixed CombinationRoleId '{dto.CombinationRoleId}'.";
				return false;
			}

			anotherId = (int)parsedAnother;
			isImpostorTeam = isImpostorTeam || anotherIsImpostor;
		}

		if (!string.IsNullOrWhiteSpace(dto.VanillaRole))
		{
			if (!Enum.TryParse(dto.VanillaRole, true, out RoleTypes parsedVanilla) ||
				!Enum.IsDefined(typeof(RoleTypes), parsedVanilla))
			{
				error = $"Invalid VanillaRole: {dto.VanillaRole}";
				return false;
			}
			vanillaId = (byte)parsedVanilla;
			isImpostorTeam = VanillaRoleProvider.IsImpostorRole(parsedVanilla);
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

	private static bool hasRoleOptionCategory(OptionTab tab, int categoryId)
	{
		return OptionManager.Instance.TryGetCategory(tab, categoryId, out OptionCategory? cate) &&
			cate.Count > 0;
	}

	private static bool tryResolveCombinationRole(
		CombinationRoleManagerBase manager,
		ExtremeRoleId roleId,
		out bool isImpostorTeam)
	{
		if (manager is FlexibleCombinationRoleManagerBase flexManager)
		{
			if (flexManager.BaseRole.Core.Id == roleId)
			{
				isImpostorTeam = flexManager.BaseRole.Core.Team == ExtremeRoleType.Impostor;
				return true;
			}
			isImpostorTeam = false;
			return false;
		}

		foreach (MultiAssignRoleBase role in manager.Roles)
		{
			if (role.Core.Id == roleId)
			{
				isImpostorTeam = role.Core.Team == ExtremeRoleType.Impostor;
				return true;
			}
		}

		isImpostorTeam = false;
		return false;
	}

	private static CombinationGroupRequirement buildCombinationRequirement(
		byte combType,
		CombinationRoleType parsedComb,
		CombinationRoleManagerBase manager,
		OptionCategory combCate)
	{
		var requiredRoleIds = new List<int>();
		if (manager is FlexibleCombinationRoleManagerBase flexManager)
		{
			int assignNum;
			if (combCate.TryGetValue(CombinationRoleCommonOption.IsRatioTeamAssign, out bool enableRatio) &&
				enableRatio)
			{
				int selection = combCate.GetValue<CombinationRoleCommonOption, int>(
					CombinationRoleCommonOption.AssignRatio);
				assignNum = new ImpostorRatio(selection).TotalNum;
			}
			else if (!combCate.TryGetValue(CombinationRoleCommonOption.AssignsNum, out assignNum))
			{
				assignNum = 1;
			}

			int baseRoleId = (int)flexManager.BaseRole.Core.Id;
			for (int i = 0; i < assignNum; i++)
			{
				requiredRoleIds.Add(baseRoleId);
			}
		}
		else
		{
			foreach (MultiAssignRoleBase role in manager.Roles)
			{
				requiredRoleIds.Add((int)role.Core.Id);
			}
		}

		return new CombinationGroupRequirement(combType, parsedComb.ToString(), requiredRoleIds);
	}

	private static bool isLiberalBaseRole(ExtremeRoleId roleId)
	{
		return roleId is ExtremeRoleId.Leader or ExtremeRoleId.Dove or ExtremeRoleId.Militant;
	}
}
