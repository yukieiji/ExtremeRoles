using System;
using System.IO;

using ExtremeRoles.Module;

namespace ExtremeRoles.DebugApi.Recording;

#nullable enable

internal sealed class SystemRecordPathEnvironment : IRecordPathEnvironment
{
	public DateTime Now => DateTime.Now;

	public int Port
	{
		get
		{
#if DEBUG
			string? envPort = Environment.GetEnvironmentVariable("EXR_API_PORT");
			if (!string.IsNullOrWhiteSpace(envPort) && int.TryParse(envPort, out int parsedPort) && parsedPort > 0)
			{
				return parsedPort;
			}
#endif
			return ApiServer.Port;
		}
	}

	public bool FileExists(string path)
	{
		return File.Exists(path);
	}
}
