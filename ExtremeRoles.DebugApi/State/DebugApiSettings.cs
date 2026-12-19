using System;

namespace ExtremeRoles.DebugApi.State;

#nullable enable

internal interface IDebugApiSettings
{
	bool AutoHostLobbyOnStartup { get; }
	bool EnableRemoveAccount { get; }
	bool ShouldAutoHostOnStartup(string? envValue);
}

internal sealed class DebugApiSettings(
	bool autoHostLobbyOnStartup,
	bool enableRemoveAccount) : IDebugApiSettings
{
	public bool AutoHostLobbyOnStartup { get; } = autoHostLobbyOnStartup;
	public bool EnableRemoveAccount { get; } = enableRemoveAccount;

	public bool ShouldAutoHostOnStartup(string? envValue)
	{
		if (this.AutoHostLobbyOnStartup)
		{
			return true;
		}

		return string.Equals(envValue, "1", StringComparison.Ordinal);
	}
}
