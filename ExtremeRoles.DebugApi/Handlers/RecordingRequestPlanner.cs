using System;

using ExtremeRoles.DebugApi.Recording;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed record RecordingToggleRequestDto(
	bool? Enabled,
	string? Action,
	string? Path);

internal readonly record struct RecordingRequestPlan(
	bool Ok,
	RecordingCommand Command,
	string? DirectoryOverride,
	string Error);

internal static class RecordingRequestPlanner
{
	public static RecordingRequestPlan Plan(RecordingToggleRequestDto? request)
	{
		if (request is null)
		{
			return new RecordingRequestPlan(true, RecordingCommand.Toggle, null, string.Empty);
		}

		RecordingCommand? actionCommand = null;
		if (!string.IsNullOrWhiteSpace(request.Action))
		{
			string normalized = request.Action.Trim().ToLowerInvariant();
			if (normalized == "start")
			{
				actionCommand = RecordingCommand.Start;
			}
			else if (normalized == "stop")
			{
				actionCommand = RecordingCommand.Stop;
			}
			else if (normalized == "toggle")
			{
				actionCommand = RecordingCommand.Toggle;
			}
			else
			{
				return new RecordingRequestPlan(
					false,
					RecordingCommand.Toggle,
					null,
					$"Invalid action '{request.Action}'. Expected 'start', 'stop', or 'toggle'.");
			}
		}

		RecordingCommand? enabledCommand = request.Enabled.HasValue
			? (request.Enabled.Value ? RecordingCommand.Start : RecordingCommand.Stop)
			: null;

		if (actionCommand.HasValue && enabledCommand.HasValue && actionCommand.Value != enabledCommand.Value)
		{
			return new RecordingRequestPlan(
				false,
				RecordingCommand.Toggle,
				null,
				"Conflicting 'enabled' and 'action' values.");
		}

		RecordingCommand command = enabledCommand ?? actionCommand ?? RecordingCommand.Toggle;
		string? directoryOverride = string.IsNullOrWhiteSpace(request.Path)
			? null
			: request.Path.Trim();

		return new RecordingRequestPlan(true, command, directoryOverride, string.Empty);
	}
}
