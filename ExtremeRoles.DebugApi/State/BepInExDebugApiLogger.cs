using BepInEx.Logging;

namespace ExtremeRoles.DebugApi.State;

#nullable enable

internal sealed class BepInExDebugApiLogger(ManualLogSource logger) : IDebugApiLogger
{
	private readonly ManualLogSource logger = logger;

	public void LogInfo(string message)
	{
		this.logger.LogInfo(message);
	}

	public void LogWarning(string message)
	{
		this.logger.LogWarning(message);
	}

	public void LogError(string message)
	{
		this.logger.LogError(message);
	}
}
