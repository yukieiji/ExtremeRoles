namespace ExtremeRoles.DebugApi.Recording;

#nullable enable

internal enum RecordingCommand
{
	Start,
	Stop,
	Toggle,
}

internal enum RecordingState
{
	Idle,
	Recording,
	Failed,
}

internal readonly record struct RecordingStatusSnapshot(
	RecordingState State,
	string? OutputPath,
	string ConfiguredDirectory,
	int Fps,
	int Width,
	int Height,
	int FramesWritten,
	int DroppedFrames,
	double ElapsedSeconds,
	string? LastError);

internal readonly record struct RecordingControlResult(
	bool Ok,
	string? Error,
	string Message,
	RecordingStatusSnapshot Status);
