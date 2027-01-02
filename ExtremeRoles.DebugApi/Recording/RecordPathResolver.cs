using System;
using System.Globalization;
using System.IO;

namespace ExtremeRoles.DebugApi.Recording;

#nullable enable

internal interface IRecordPathEnvironment
{
	DateTime Now { get; }
	int Port { get; }
	bool FileExists(string path);
}

internal readonly record struct RecordPathResolution(
	bool Ok,
	string Path,
	string Error);

internal interface IRecordPathResolver
{
	RecordPathResolution Resolve(string? directoryPath);
}

internal sealed class RecordPathResolver(IRecordPathEnvironment environment) : IRecordPathResolver
{
	private const int maxCollisionAttempts = 999;

	private readonly IRecordPathEnvironment environment = environment;

	public RecordPathResolution Resolve(string? directoryPath)
	{
		if (string.IsNullOrWhiteSpace(directoryPath))
		{
			return new RecordPathResolution(false, string.Empty, "RecordPath is not configured.");
		}

		string trimmedDirectory = directoryPath.Trim();
		string timestamp = this.environment.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
		string portText = this.environment.Port.ToString(CultureInfo.InvariantCulture);
		string baseName = $"{timestamp}_{portText}";

		string initialPath = Path.Combine(trimmedDirectory, $"{baseName}.mp4");
		if (!this.environment.FileExists(initialPath))
		{
			return new RecordPathResolution(true, initialPath, string.Empty);
		}

		for (int i = 1; i <= maxCollisionAttempts; i++)
		{
			string candidatePath = Path.Combine(
				trimmedDirectory,
				$"{baseName}_{i.ToString("D3", CultureInfo.InvariantCulture)}.mp4");
			if (!this.environment.FileExists(candidatePath))
			{
				return new RecordPathResolution(true, candidatePath, string.Empty);
			}
		}

		return new RecordPathResolution(
			false,
			string.Empty,
			$"Could not allocate unique recording file name in '{trimmedDirectory}'.");
	}
}
