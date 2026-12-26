using System;
using System.IO;

using ExtremeRoles.Module;

namespace ExtremeRoles.DebugApi.Recording;

#nullable enable

internal sealed class SystemRecordPathEnvironment : IRecordPathEnvironment
{
	public DateTime Now => DateTime.Now;
	public int Port => ApiServer.Port;

	public bool FileExists(string path)
	{
		return File.Exists(path);
	}
}
