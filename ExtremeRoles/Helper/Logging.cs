using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using UnityEngine;

namespace ExtremeRoles.Helper;

#nullable enable

public static class Logging
{
    private static int ckpt = 0;
	private const string replaceIpStr = "***.***.***.***";
	private const string replaceAmongUsPathStr = "<AmongUs>";
	private const string replacePersistentDataPathStr = "<PersistentDataPath>";
	private const string replaceUserProfilePathStr = "<UserProfile>";

	private static readonly Regex ipv4Regex = new Regex(
		@"[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}",
		RegexOptions.Compiled);

	private static readonly Regex windowsUserPathRegex = new Regex(
		@"([A-Za-z]:[\\/]+Users[\\/]+)([^\\/\r\n:""'<>|]+)",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	public static void CheckPointDebugLog()
    {
        Debug($"ckpt:{ckpt}");
        ++ckpt;
    }

    public static void CheckPointReleaseLog()
    {
        ExtremeRolesPlugin.Logger.LogInfo($"ckpt:{ckpt}");
        ++ckpt;
    }

    public static void Debug(string msg)
    {
#if DEBUG
        if (ExtremeRolesPlugin.DebugMode.Value)
        {
            ExtremeRolesPlugin.Logger.LogInfo(msg);
        }
#endif
    }

    public static void Error(string msg)
    {

        ExtremeRolesPlugin.Logger.LogError(msg);
    }

    public static void BackupCurrentLog()
    {
        string logBackupPath = getLogBackupPath();
		if (string.IsNullOrEmpty(logBackupPath))
		{
			return;
		}

		if (Directory.Exists(logBackupPath))
        {
            string[] logFile = Directory
                //logのバックアップディレクトリ内の全ファイルを取得
                .GetFiles(logBackupPath)
                //.logだけサーチ
                .Where(filePath => Path.GetExtension(filePath) == ".log")
                //日付順に降順でソート
                .OrderBy(filePath => File.GetLastWriteTime(filePath).Date)
                //同じ日付内で時刻順に降順でソート
                .ThenBy(filePath => File.GetLastWriteTime(filePath).TimeOfDay)
                .ToArray();

            if (logFile.Length >= 10)
            {
                File.Delete(logFile[0]);
            }
        }
        else
        {
            Directory.CreateDirectory(logBackupPath);
        }

        string movedLog = string.Concat(
            logBackupPath, @$"\ExtremeRolesBackupLog {getTimeStmp()}.log");

        File.Copy(getLogPath(), movedLog);
        sanitizeLogFile(movedLog);
    }

    public static void Dump()
    {
        string dumpFilePath = string.Concat(
            Environment.GetFolderPath(
                Environment.SpecialFolder.DesktopDirectory), @"\",
            $"ExtremeRolesDumpedLogs {getTimeStmp()}.zip");

        string tmpLogFile = string.Concat(
            Path.GetDirectoryName(Application.dataPath), @"\BepInEx/tmp.log");

        File.Copy(getLogPath(), tmpLogFile, true);
        sanitizeLogFile(tmpLogFile);

        using (var dumpedZipFile = ZipFile.Open(
            dumpFilePath, ZipArchiveMode.Update))
        {
            dumpedZipFile.CreateEntryFromFile(
                tmpLogFile, $"ExtremeRolesDumpedLog {getTimeStmp()}.log");

            string logBackupPath = getLogBackupPath();
			if (string.IsNullOrEmpty(logBackupPath))
			{
				return;
			}

            if (Directory.Exists(logBackupPath))
            {
                dumpedZipFile.CreateEntry("BackupLog/");

                string[] logFile = Directory
                    //logのバックアップディレクトリ内の全ファイルを取得
                    .GetFiles(logBackupPath)
                    //.logだけサーチ
                    .Where(filePath => Path.GetExtension(filePath) == ".log")
                    .ToArray();

                foreach (string logPath in logFile)
                {
                    dumpedZipFile.CreateEntryFromFile(
                        logPath, $"BackupLog/{Path.GetFileName(logPath)}");
                }
            }
        }

        File.Delete(tmpLogFile);

        System.Diagnostics.Process.Start(
            "EXPLORER.EXE", $@"/select, ""{dumpFilePath}""");
    }

    public static void ResetCkpt()
    {
        ckpt = 0;
    }

    internal static string SanitizeLogContent(
        string logStr,
        string configIp,
        string? amongUsDir,
        string? persistentDataPath,
        string? userProfilePath)
    {
        if (configIp.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            logStr = ipv4Regex.Replace(logStr, replaceIpStr);
        }
        else if (!string.IsNullOrEmpty(configIp))
        {
            logStr = logStr.Replace(configIp, replaceIpStr);
        }

        logStr = replacePath(logStr, amongUsDir, replaceAmongUsPathStr);
        logStr = replacePath(logStr, persistentDataPath, replacePersistentDataPathStr);
        logStr = replacePath(logStr, userProfilePath, replaceUserProfilePathStr);
        logStr = windowsUserPathRegex.Replace(logStr, "$1<User>");

        return logStr;
    }

    private static void sanitizeLogFile(string targetFileName)
    {
        string logStr;
        using (StreamReader prevLog = new StreamReader(targetFileName))
        {
            logStr = prevLog.ReadToEnd();
        }

        string configIp = ClientOption.Instance.Ip.Value;
        string? amongUsDir = Path.GetDirectoryName(Application.dataPath);
        string? persistentDataPath = Application.persistentDataPath;
        string? userProfilePath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        logStr = SanitizeLogContent(
            logStr,
            configIp,
            amongUsDir,
            persistentDataPath,
            userProfilePath);

        using StreamWriter newLog = new StreamWriter(targetFileName, false, Encoding.UTF8);
        newLog.Write(logStr);
    }

    private static string replacePath(string input, string? targetPath, string replacement)
    {
        if (string.IsNullOrEmpty(targetPath))
        {
            return input;
        }

        string trimmed = targetPath.TrimEnd('\\', '/');
        if (string.IsNullOrEmpty(trimmed))
        {
            return input;
        }

        string[] segments = trimmed.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
        {
            return input;
        }

        string pattern = string.Join(@"[\\/]+", segments.Select(Regex.Escape));
        if (trimmed.StartsWith("\\\\", StringComparison.Ordinal))
        {
            pattern = $@"[\\/]{{2,}}{pattern}";
        }
        else if (trimmed.StartsWith("/", StringComparison.Ordinal))
        {
            pattern = $@"[\\/]+{pattern}";
        }

        return Regex.Replace(input, pattern, replacement, RegexOptions.IgnoreCase);
    }

    private static string getTimeStmp() => DateTime.Now.ToString("yyyy-MM-ddTHH-mm-ss");

    private static string getLogPath()
	{
		string? path = Path.GetDirectoryName(Application.dataPath);
		return string.IsNullOrEmpty(path) ? "" : Path.Combine(path, "BepInEx", "LogOutput.log");
	}

    private static string getLogBackupPath()
	{
		string? path = Path.GetDirectoryName(Application.dataPath);
		return string.IsNullOrEmpty(path) ? "" : Path.Combine(path, "BepInEx", "BackupLog");
	}
}
