using System;

namespace ExtremeRoles.DebugApi.State;

#nullable enable

internal interface IDebugApiSettings
{
	bool AutoHostLobbyOnStartup { get; }
	bool EnableRemoveAccount { get; }
	string RecordPath { get; }
	string FfmpegPath { get; }
	bool ShouldAutoHostOnStartup(string? envValue);
	bool ShouldAutoRecordOnStartup(string? envValue);
}

internal sealed class DebugApiSettings(
	bool autoHostLobbyOnStartup,
	bool enableRemoveAccount,
	string recordPath,
	string ffmpegPath) : IDebugApiSettings
{
	public const string DefaultFfmpegPath = "ffmpeg";

	public bool AutoHostLobbyOnStartup { get; } = autoHostLobbyOnStartup;
	public bool EnableRemoveAccount { get; } = enableRemoveAccount;
	public string RecordPath { get; } = string.IsNullOrWhiteSpace(recordPath)
		? string.Empty
		: recordPath.Trim();
	public string FfmpegPath { get; } = string.IsNullOrWhiteSpace(ffmpegPath)
		? DefaultFfmpegPath
		: ffmpegPath.Trim();

	public bool ShouldAutoHostOnStartup(string? envValue)
	{
		if (this.AutoHostLobbyOnStartup)
		{
			return true;
		}

		return string.Equals(envValue, "1", StringComparison.Ordinal);
	}

	public bool ShouldAutoRecordOnStartup(string? envValue)
	{
		if (string.IsNullOrWhiteSpace(this.RecordPath))
		{
			return false;
		}

		return string.Equals(envValue, "1", StringComparison.Ordinal);
	}
}
