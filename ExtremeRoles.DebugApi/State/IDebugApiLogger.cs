namespace ExtremeRoles.DebugApi.State;

#nullable enable

internal interface IDebugApiLogger
{
	void LogInfo(string message);
	void LogWarning(string message);
}
