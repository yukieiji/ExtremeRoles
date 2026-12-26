using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

using AmongUs.GameOptions;
using Twitch;

using ExtremeRoles.Extension.Il2Cpp;
using ExtremeRoles.Helper;
using ExtremeRoles.Module.CustomOption.Implemented;
using ExtremeRoles.Module.CustomOption.Migrator;
using ExtremeRoles.Module.RoleAssign;

#nullable enable

namespace ExtremeRoles.Module;

public static class CustomOptionCsvProcessor
{
	private const string csvName = "option.csv";

	private const string roleAssignModelKey = "BytedRoleAssignModel";
	private const string vanillaOptionKey = "BytedVanillaOptions";
	private const string versionPrefix = "ExtremeRoles ver.";

	private const string comma = ",";

	private static readonly Regex cleanRegex = new("(\\|)|(<.*?>)|(\\\n)", RegexOptions.Compiled);

	private sealed record ImportData(
		Dictionary<string, int> Options,
		Dictionary<GameModes, List<byte>> VanillaOptions,
		List<string> RoleAssignModels);

	public static void ExportToStream(StreamWriter csv)
	{
		writeExportHeader(csv);
		exportCustomOptions(csv);
		writeEmptyRow(csv);
		exportRoleAssignModel(csv);
		writeEmptyRow(csv);
		exportAllVanillaOptions(csv);
	}

	public static bool Export()
	{
		if (!tryResolveExportPath(out string path))
		{
			return false;
		}

		ExtremeRolesPlugin.Logger.LogInfo("---------- Option Export Start ----------");

		try
		{
			using var csv = new StreamWriter(path, false, new UTF8Encoding(true));

			ExportToStream(csv);

			ExtremeRolesPlugin.Logger.LogInfo("---------- Option Export End ----------");

			return true;
		}
		catch (Exception e)
		{
			Logging.Error(e.ToString());
		}

		return false;
	}

	public static bool TryImportToStream(StreamReader? csv)
	{
		if (csv is null)
		{
			return false;
		}

		if (!tryReadVersionHeader(csv, out string exrVersion))
		{
			return false;
		}

		if (!tryParseVersion(exrVersion, out Version? version))
		{
			return false;
		}

		ImportData importData = parseCsvBody(csv);
		applyRoleAssignModels(importData.RoleAssignModels);
		applyVanillaOptions(importData.VanillaOptions);

		if (MigratorManager.IsMigrate(version))
		{
			MigratorManager.MigrateExportedOption(importData.Options, version.Major);
		}

		applyCustomOptions(importData.Options);
		syncGameOptions();

		return true;
	}

	public static bool Import()
	{
		if (!tryResolveImportPath(out string path))
		{
			return false;
		}

		ExtremeRolesPlugin.Logger.LogInfo("---------- Option Import Start ----------");

		try
		{
			using var csv = new StreamReader(path, new UTF8Encoding(true));

			if (!TryImportToStream(csv))
			{
				return false;
			}

			ExtremeRolesPlugin.Logger.LogInfo("---------- Option Import Complete ----------");

			return true;
		}
		catch (Exception newE)
		{
			ExtremeRolesPlugin.Logger.LogInfo($"Newed csv load error:{newE}");
		}

		return false;
	}

	private static string cleanText(string value)
		=> cleanRegex.Replace(value, string.Empty).Trim();

	private static bool tryResolveExportPath(out string path)
	{
		path = csvName;
		if (!TwitchManager.InstanceExists)
		{
			return true;
		}

		ExtremeRoles.Helper.FileInfo? info = WinApiHelper.SaveFile("*.csv", "Select Export FileName");
		if (info is null || string.IsNullOrWhiteSpace(info.FilePath))
		{
			return false;
		}

		path = info.FilePath;
		if (!path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
		{
			path += ".csv";
		}

		return true;
	}

	private static bool tryResolveImportPath(out string path)
	{
		path = csvName;
		if (!TwitchManager.InstanceExists)
		{
			return true;
		}

		ExtremeRoles.Helper.FileInfo? info = WinApiHelper.OpenFile("*.csv", "Select Import FileName");
		if (info is null || string.IsNullOrWhiteSpace(info.FilePath))
		{
			return false;
		}

		path = info.FilePath;
		return path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);
	}

	private static void writeExportHeader(StreamWriter csv)
	{
		csv.WriteLine(
			string.Format("{1}{0}{2}{0}{3}{0}{4}",
				comma,
				"Game Infos",
				$"AmongUs ver.{UnityEngine.Application.version}",
				$"{versionPrefix}{Assembly.GetExecutingAssembly().GetName().Version}",
				$"Exported on:{DateTime.UtcNow}"));

		csv.WriteLine(
			string.Format("{1}{0}{2}{0}{3}{0}{4}",
				comma, "Name", "OptionValue", "CustomOptionName", "SelectedIndex"));
	}

	private static void writeEmptyRow(StreamWriter csv)
	{
		csv.WriteLine(string.Format("{1}{0}{1}", comma, string.Empty));
	}

	private static void exportCustomOptions(StreamWriter csv)
	{
		foreach (KeyValuePair<OptionTab, OptionTabContainer> entry in OptionManager.Instance)
		{
			foreach (OptionCategory category in entry.Value.Category)
			{
				exportCategoryOptions(csv, category);
			}
		}
	}

	private static void exportCategoryOptions(StreamWriter csv, OptionCategory category)
	{
		int categoryId = category.Id;
		foreach (CustomOption.Interfaces.IOption option in category.Options)
		{
			CustomOption.Interfaces.IOptionInfo info = option.Info;
			if (PresetOption.IsPreset(categoryId, info.Id))
			{
				continue;
			}

			csv.WriteLine(
				string.Format("{1}{0}{2}{0}{3}{0}{4}",
					comma,
					cleanText(option.TransedTitle),
					cleanText(option.TransedValue),
					cleanText(info.Name),
					option.Selection));
		}
	}

	private static void exportRoleAssignModel(StreamWriter csv)
	{
		csv.WriteLine(
			string.Format("{1}{0}{2}",
				comma,
				roleAssignModelKey,
				RoleAssignFilter.Instance.SerializeModel()));
	}

	private static void exportAllVanillaOptions(StreamWriter csv)
	{
		GameOptionsManager gameOptionManager = GameOptionsManager.Instance;

		foreach (GameModes gameMode in Enum.GetValues<GameModes>())
		{
			if (tryGetVanillaOption(gameOptionManager, gameMode, out IGameOptions? option))
			{
				exportIGameOptions(csv, gameOptionManager.gameOptionsFactory, option, gameMode);
			}
		}
	}

	private static bool tryGetVanillaOption(
		GameOptionsManager gameOptionManager,
		GameModes gameMode, [NotNullWhen(true)] out IGameOptions? gameOptions)
	{
		switch (gameMode)
		{
			case GameModes.Normal:
			case GameModes.NormalFools:
				return gameOptionManager.normalGameHostOptions.IsTryCast(out gameOptions);
			case GameModes.HideNSeek:
			case GameModes.SeekFools:
				return gameOptionManager.hideNSeekGameHostOptions.IsTryCast(out gameOptions);
			default:
				gameOptions = null;
				return false;
		}
	}

	private static void exportIGameOptions(
		TextWriter writer,
		GameOptionsFactory factory,
		IGameOptions option,
		GameModes mode)
	{
		foreach (byte bytedOption in factory.ToBytes(option, false))
		{
			writer.WriteLine(
				string.Format("{1}{0}{2}{0}{3}",
					comma,
					vanillaOptionKey,
					mode.ToString(),
					bytedOption));
		}
	}

	private static bool tryReadVersionHeader(StreamReader csv, out string exrVersion)
	{
		string? infoData = csv.ReadLine();
		if (infoData is null)
		{
			exrVersion = string.Empty;
			return false;
		}

		string[] info = infoData.Split(comma);
		exrVersion = info[2];

		ExtremeRolesPlugin.Logger.LogInfo(
			$"Loading from {info[1]} with {exrVersion} {info[3]} Data");

		return true;
	}

	private static ImportData parseCsvBody(StreamReader csv)
	{
		var importData = new ImportData(
			new Dictionary<string, int>(),
			new Dictionary<GameModes, List<byte>>(),
			new List<string>());

		// ヘッダー行を読み飛ばす
		_ = csv.ReadLine();

		string? line;
		while ((line = csv.ReadLine()) is not null)
		{
			parseCsvLine(line, importData);
		}

		return importData;
	}

	private static void parseCsvLine(string line, ImportData importData)
	{
		string[] option = line.Split(comma);

		switch (option[0])
		{
			case "":
				break;
			case vanillaOptionKey:
				addVanillaOptionByte(importData.VanillaOptions, option[1], option[2]);
				break;
			case roleAssignModelKey:
				importData.RoleAssignModels.Add(option[1]);
				break;
			default:
				importData.Options.Add(option[2], int.Parse(option[3]));
				break;
		}
	}

	private static void addVanillaOptionByte(
		Dictionary<GameModes, List<byte>> importedVanillaOptions,
		string modeText,
		string byteText)
	{
		GameModes mode = Enum.Parse<GameModes>(modeText);
		if (!importedVanillaOptions.TryGetValue(mode, out List<byte>? modeOption))
		{
			modeOption = new List<byte>();
			importedVanillaOptions.Add(mode, modeOption);
		}

		modeOption.Add(byte.Parse(byteText));
	}

	private static void applyRoleAssignModels(IReadOnlyList<string> roleAssignModels)
	{
		foreach (string model in roleAssignModels)
		{
			RoleAssignFilter.Instance.DeserializeModel(model);
		}
	}

	private static void applyVanillaOptions(
		IReadOnlyDictionary<GameModes, List<byte>> importedVanillaOptions)
	{
		GameOptionsManager gameOptionManager = GameOptionsManager.Instance;

		foreach (KeyValuePair<GameModes, List<byte>> entry in importedVanillaOptions)
		{
			applyVanillaOption(gameOptionManager, entry.Key, entry.Value);
		}
	}

	private static void applyVanillaOption(
		GameOptionsManager gameOptionManager,
		GameModes mode,
		IReadOnlyList<byte> bytedOptions)
	{
		byte[] bytes = new byte[bytedOptions.Count];
		for (int i = 0; i < bytedOptions.Count; i++)
		{
			bytes[i] = bytedOptions[i];
		}

		IGameOptions? option = gameOptionManager.gameOptionsFactory.FromBytes(bytes);
		if (option == null)
		{
			return;
		}

		switch (mode)
		{
			case GameModes.Normal:
			case GameModes.NormalFools:
				applyNormalGameOptions(gameOptionManager, option);
				break;
			case GameModes.HideNSeek:
			case GameModes.SeekFools:
				applyHideNSeekGameOptions(gameOptionManager, option);
				break;
			default:
				break;
		}
	}

	private static void applyNormalGameOptions(
		GameOptionsManager gameOptionManager,
		IGameOptions option)
	{
		if (!option.IsTryCast<NormalGameOption>(out var normalOption))
		{
			normalOption = gameOptionManager.MigrateNormalGameOptions(option);
		}

		gameOptionManager.normalGameHostOptions = normalOption;
		gameOptionManager.SaveNormalHostOptions();
	}

	private static void applyHideNSeekGameOptions(
		GameOptionsManager gameOptionManager,
		IGameOptions option)
	{
		if (!option.IsTryCast<HnSGameOption>(out var hideNSeekOption))
		{
			hideNSeekOption = gameOptionManager.MigrateHideNSeekGameOptions(option);
		}

		gameOptionManager.hideNSeekGameHostOptions = hideNSeekOption;
		gameOptionManager.SaveHideNSeekHostOptions();
	}

	private static bool tryParseVersion(
		string exrVersion,
		[NotNullWhen(true)] out Version? version)
	{
		string normalized = exrVersion.Replace(versionPrefix, string.Empty);
		return Version.TryParse(normalized, out version);
	}

	private static void applyCustomOptions(IReadOnlyDictionary<string, int> importedOption)
	{
		foreach (KeyValuePair<OptionTab, OptionTabContainer> entry in OptionManager.Instance)
		{
			foreach (OptionCategory category in entry.Value.Category)
			{
				applyCategoryOptions(category, importedOption);
			}
		}
	}

	private static void applyCategoryOptions(
		OptionCategory category,
		IReadOnlyDictionary<string, int> importedOption)
	{
		int categoryId = category.Id;

		foreach (CustomOption.Interfaces.IOption option in category.Options)
		{
			CustomOption.Interfaces.IOptionInfo optionInfo = option.Info;
			string name = optionInfo.Name;
			if (optionInfo.IsHidden ||
				PresetOption.IsPreset(categoryId, optionInfo.Id) ||
				!importedOption.TryGetValue(cleanText(name), out int selection))
			{
				continue;
			}

			ExtremeRolesPlugin.Logger.LogInfo(
				$"Update Option : {name} to Selection:{selection}");

			option.Selection = selection;
		}
	}

	private static void syncGameOptions()
	{
		GameManager? gameManager = GameManager.Instance;
		if (gameManager == null)
		{
			return;
		}

		LogicOptions? logicOptions = gameManager.LogicOptions;
		if (logicOptions != null)
		{
			logicOptions.SyncOptions();
		}
	}
}
