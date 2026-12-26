namespace ExtremeRoles.DebugApi.State;

#nullable enable

internal enum DebugTestMode
{
	Asset,
	Lobby,
	All,
	Performance,
	Translations,
}

internal readonly record struct DebugTestRequest(DebugTestMode Mode, string? Filter);

internal interface ITestRunnerController
{
	bool TryParseMode(string? rawMode, out DebugTestMode mode, out string error);
	bool TryEnqueue(DebugTestMode mode, string? filter, out string error);
	void Tick();
}
