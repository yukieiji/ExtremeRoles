using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;

using AmongUs.GameOptions;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using Twitch;
using UnityEngine;
using Xunit;

using ExtremeRoles.Extension.Il2Cpp;
using ExtremeRoles.Helper;
using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.CustomOption.Implemented;
using ExtremeRoles.Module.CustomOption.Interfaces;
using ExtremeRoles.Module.CustomOption.Migrator;
using ExtremeRoles.Module.RoleAssign;
using ExtremeRoles.Module.RoleAssign.Model;
using ExtremeRoles.Module.RoleAssign.Update;
using ExtremeRoles.Roles;

using HelperFileInfo = ExtremeRoles.Helper.FileInfo;
using HnSGameOption = AmongUs.GameOptions.HideNSeekGameOptionsV12;
using NormalGameOption = AmongUs.GameOptions.NormalGameOptionsV12;

#nullable enable

namespace ExtremeRoles.UnitTest.Module;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class CustomOptionCsvProcessorTests : IDisposable
{
	private static readonly FieldInfo optionsField = typeof(OptionManager)
		.GetField("options", BindingFlags.NonPublic | BindingFlags.Instance)!;
	private static readonly FieldInfo pluginConfigField = typeof(BasePlugin)
		.GetField("<Config>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!;
	private static readonly FieldInfo pluginProviderField = typeof(ExtremeRolesPlugin)
		.GetField("<Provider>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly Dictionary<object, IGameOptions> castToIGameOptionsMap = new(ReferenceEqualityComparer.Instance);
	private static readonly Dictionary<object, NormalGameOption?> tryCastNormalMap = new(ReferenceEqualityComparer.Instance);
	private static readonly Dictionary<object, HnSGameOption?> tryCastHnsMap = new(ReferenceEqualityComparer.Instance);
	private static readonly Dictionary<Il2CppStructArray<byte>, byte[]> mockByteArrays = new(ReferenceEqualityComparer.Instance);

	private static HelperFileInfo? nextSaveFileResult;
	private static HelperFileInfo? nextOpenFileResult;

	private readonly Harmony harmony = new($"CustomOptionCsvProcessorTests_{Guid.NewGuid():N}");
	private readonly Dictionary<OptionTab, OptionTabContainer> previousTabs = new();
	private readonly Dictionary<Guid, RoleFilterSetData> previousRoleAssignFilters = new();
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsManagerHelper;
	private readonly MockGameManagerget_InstanceHelper? previousGameManagerHelper;
	private readonly MockApplicationget_versionHelper? previousAppVersionHelper;
	private readonly MockDestroyableSingletonget_InstanceExistsHelper<TwitchManager>? previousTwitchExistsHelper;
	private readonly object? previousPluginConfig;
	private readonly object? previousPluginProvider;
	private readonly ExtremeRolesPlugin plugin;
	private readonly string previousWorkingDir;
	private readonly string tempDir;
	private bool disposed;

	public CustomOptionCsvProcessorTests()
	{
		this.previousGameOptionsManagerHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.previousGameManagerHelper = MockGameManagerget_InstanceHelper.Instance;
		this.previousAppVersionHelper = MockApplicationget_versionHelper.Instance;
		this.previousTwitchExistsHelper = MockDestroyableSingletonget_InstanceExistsHelper<TwitchManager>.Instance;
		this.previousWorkingDir = Environment.CurrentDirectory;
		this.tempDir = Path.Combine(Path.GetTempPath(), $"exr_csv_test_{Guid.NewGuid():N}");

		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupLogger();
		MockSetupHelper.SetupAmongUsClientMock();
		MockSetupHelper.SetupLobbyMock();

		this.plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
		this.previousPluginConfig = pluginConfigField.GetValue(this.plugin);
		this.previousPluginProvider = pluginProviderField.GetValue(this.plugin);

		try
		{
			Directory.CreateDirectory(this.tempDir);

			ConfigFile testConfig = new(Path.Combine(this.tempDir, "test_config.cfg"), true);
			pluginConfigField.SetValue(this.plugin, testConfig);

			Dictionary<OptionTab, OptionTabContainer> allTabs =
				(Dictionary<OptionTab, OptionTabContainer>)optionsField.GetValue(OptionManager.Instance)!;
			foreach (OptionTab tab in Enum.GetValues<OptionTab>())
			{
				this.previousTabs[tab] = allTabs[tab];
				allTabs[tab] = new OptionTabContainer(tab);
			}

			foreach (KeyValuePair<Guid, RoleFilterSetData> entry in RoleAssignFilter.Instance.Model.FilterSet)
			{
				this.previousRoleAssignFilters[entry.Key] = entry.Value;
			}
			RoleAssignFilter.Instance.Model.FilterSet.Clear();

			Mock<MockApplicationget_versionHelper> mockAppVersion = new();
			mockAppVersion.Setup(x => x.Invoke()).Returns("2026.9.29");
			MockApplicationget_versionHelper.Instance = mockAppVersion.Object;

			setTwitchManagerExists(false);
			setGameManager(null);

			clearStaticPatchMaps();
			patchHelpers();
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		if (this.disposed)
		{
			return;
		}
		this.disposed = true;

		this.harmony.UnpatchSelf();
		clearStaticPatchMaps();

		Environment.CurrentDirectory = this.previousWorkingDir;

		if (this.previousTabs.Count > 0)
		{
			Dictionary<OptionTab, OptionTabContainer> allTabs =
				(Dictionary<OptionTab, OptionTabContainer>)optionsField.GetValue(OptionManager.Instance)!;
			foreach (KeyValuePair<OptionTab, OptionTabContainer> entry in this.previousTabs)
			{
				allTabs[entry.Key] = entry.Value;
			}
		}

		Dictionary<Guid, RoleFilterSetData> filterSet = RoleAssignFilter.Instance.Model.FilterSet;
		filterSet.Clear();
		foreach (KeyValuePair<Guid, RoleFilterSetData> entry in this.previousRoleAssignFilters)
		{
			filterSet[entry.Key] = entry.Value;
		}

		pluginConfigField.SetValue(this.plugin, this.previousPluginConfig);
		pluginProviderField.SetValue(this.plugin, this.previousPluginProvider);

		MockGameOptionsManagerget_InstanceHelper.Instance = this.previousGameOptionsManagerHelper!;
		MockGameManagerget_InstanceHelper.Instance = this.previousGameManagerHelper!;
		MockApplicationget_versionHelper.Instance = this.previousAppVersionHelper!;
		MockDestroyableSingletonget_InstanceExistsHelper<TwitchManager>.Instance = this.previousTwitchExistsHelper!;

		if (Directory.Exists(this.tempDir))
		{
			Directory.Delete(this.tempDir, true);
		}
	}

	[Fact]
	public void ExportToStream_WritesHeaderCleanedOptionsAcrossTabsRoleAssignAndVanillaOptions()
	{
		// Arrange
		Mock<IOption> presetOption = createMockOption(0, "Preset|Selection", "PresetTitle", "1", false, 0);
		Mock<IOption> generalOption = createMockOption(
			1,
			"<color=#FF0000>My|Opt</color>\nName",
			"<b>Title|One</b>",
			"<i>Val</i>|1\n",
			false,
			3);
		Mock<IOption> crewOption = createMockOption(2, "CrewOpt", "CrewTitle", "On", false, 1);

		registerCategory(OptionTab.GeneralTab, PresetOption.CategoryId, "Preset", presetOption.Object);
		registerCategory(OptionTab.GeneralTab, 10, "General", generalOption.Object);
		registerCategory(OptionTab.CrewmateTab, 11, "Crewmate", crewOption.Object);

		Guid filterGuid = Guid.NewGuid();
		RoleAssignFilterModelUpdater.AddFilter(RoleAssignFilter.Instance.Model, filterGuid);
		RoleAssignFilterModelUpdater.AddRoleData(RoleAssignFilter.Instance.Model, filterGuid, ExtremeRoleId.Sheriff);
		string expectedFilterModel = RoleAssignFilter.Instance.SerializeModel();

		Mock<IGameOptions> mockNormalIGame = new(IntPtr.Zero);
		Mock<IGameOptions> mockHnsIGame = new(IntPtr.Zero);
		Mock<NormalGameOption> mockNormalOpts = new(IntPtr.Zero);
		Mock<HnSGameOption> mockHnsOpts = new(IntPtr.Zero);
		castToIGameOptionsMap[mockNormalOpts.Object] = mockNormalIGame.Object;
		castToIGameOptionsMap[mockHnsOpts.Object] = mockHnsIGame.Object;

		Il2CppStructArray<byte> mockNormalBytes = createMockByteArray(10, 20);
		Il2CppStructArray<byte> mockHnsBytes = createMockByteArray(30);
		Mock<GameOptionsFactory> mockFactory = new(IntPtr.Zero);
		mockFactory.Setup(f => f.ToBytes(mockNormalIGame.Object, false)).Returns(mockNormalBytes);
		mockFactory.Setup(f => f.ToBytes(mockHnsIGame.Object, false)).Returns(mockHnsBytes);

		Mock<GameOptionsManager> mockManager = new(IntPtr.Zero);
		mockManager.SetupGet(m => m.gameOptionsFactory).Returns(mockFactory.Object);
		mockManager.SetupGet(m => m.normalGameHostOptions).Returns(mockNormalOpts.Object);
		mockManager.SetupGet(m => m.hideNSeekGameHostOptions).Returns(mockHnsOpts.Object);
		setGameOptionsManager(mockManager.Object);

		using MemoryStream stream = new();
		using StreamWriter writer = new(stream, new UTF8Encoding(false));

		// Act
		CustomOptionCsvProcessor.ExportToStream(writer);
		writer.Flush();
		string[] lines = Encoding.UTF8.GetString(stream.ToArray())
			.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

		// Assert
		Assert.StartsWith("Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.", lines[0]);
		Assert.Equal("Name,OptionValue,CustomOptionName,SelectedIndex", lines[1]);
		Assert.DoesNotContain(lines, line => line.Contains("PresetSelection"));
		Assert.Contains("TitleOne,Val1,MyOptName,3", lines);
		Assert.Contains("CrewTitle,On,CrewOpt,1", lines);
		Assert.Contains($"BytedRoleAssignModel,{expectedFilterModel}", lines);
		Assert.Contains("BytedVanillaOptions,Normal,10", lines);
		Assert.Contains("BytedVanillaOptions,Normal,20", lines);
		Assert.Contains("BytedVanillaOptions,NormalFools,10", lines);
		Assert.Contains("BytedVanillaOptions,NormalFools,20", lines);
		Assert.Contains("BytedVanillaOptions,HideNSeek,30", lines);
		Assert.Contains("BytedVanillaOptions,SeekFools,30", lines);
		Assert.DoesNotContain(lines, line => line.StartsWith("BytedVanillaOptions,None,"));
	}

	[Fact]
	public void TryImportToStream_WhenReaderIsNull_ReturnsFalse()
	{
		// Act
		bool result = CustomOptionCsvProcessor.TryImportToStream(null);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void TryImportToStream_WhenStreamIsEmpty_ReturnsFalse()
	{
		// Arrange
		using StreamReader reader = createReader(string.Empty);

		// Act
		bool result = CustomOptionCsvProcessor.TryImportToStream(reader);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void TryImportToStream_WhenVersionIsInvalid_ReturnsFalseWithoutMutatingState()
	{
		// Arrange
		Mock<GameOptionsFactory> mockFactory = new(IntPtr.Zero);
		Mock<GameOptionsManager> mockManager = new(IntPtr.Zero);
		mockManager.SetupGet(m => m.gameOptionsFactory).Returns(mockFactory.Object);
		setGameOptionsManager(mockManager.Object);

		Mock<IOption> option = createMockOption(1, "KeepOpt", "KeepTitle", "On", false, 2);
		registerCategory(OptionTab.GeneralTab, 15, "Keep", option.Object);

		string serializedFilter = buildSerializedFilterWithSheriff();
		string csv = string.Join(
			"\n",
			"Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.invalid,Exported on:now",
			"Name,OptionValue,CustomOptionName,SelectedIndex",
			"KeepTitle,1,KeepOpt,9",
			$"BytedRoleAssignModel,{serializedFilter}",
			"BytedVanillaOptions,Normal,1");
		using StreamReader reader = createReader(csv);

		// Act
		bool result = CustomOptionCsvProcessor.TryImportToStream(reader);

		// Assert
		Assert.False(result);
		Assert.Equal(2, option.Object.Selection);
		Assert.Empty(RoleAssignFilter.Instance.Model.FilterSet);
		mockFactory.Verify(f => f.FromBytes(It.IsAny<Il2CppStructArray<byte>>()), Times.Never);
		mockManager.Verify(m => m.SaveNormalHostOptions(), Times.Never);
	}

	[Fact]
	public void TryImportToStream_AppliesCustomOptionsSkipsHiddenPresetAndUnmatchedAndSyncsLogicOptions()
	{
		// Arrange
		setupDefaultGameOptionsManager();

		Mock<IOption> presetOption = createMockOption(0, "PresetName", "PresetTitle", "1", false, 1);
		Mock<IOption> hiddenOption = createMockOption(1, "HiddenOpt", "HiddenTitle", "Off", true, 0);
		Mock<IOption> matchedOption = createMockOption(2, "<color=#00FF00>Matched|Opt</color>", "MatchedTitle", "On", false, 0);
		Mock<IOption> unmatchedOption = createMockOption(3, "UnmatchedOpt", "UnmatchedTitle", "On", false, 2);

		registerCategory(OptionTab.GeneralTab, PresetOption.CategoryId, "Preset", presetOption.Object);
		registerCategory(OptionTab.GeneralTab, 20, "Category", hiddenOption.Object, matchedOption.Object, unmatchedOption.Object);

		Mock<LogicOptions> mockLogicOptions = new(IntPtr.Zero);
		Mock<GameManager> mockGameManager = new(IntPtr.Zero);
		mockGameManager.SetupGet(g => g.LogicOptions).Returns(mockLogicOptions.Object);
		setGameManager(mockGameManager.Object);

		string csv = string.Join(
			"\n",
			$"Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.{MigratorManager.Version}.0.0,Exported on:now",
			"Name,OptionValue,CustomOptionName,SelectedIndex",
			"PresetTitle,2,PresetName,5",
			"HiddenTitle,1,HiddenOpt,4",
			"MatchedTitle,1,MatchedOpt,7",
			",");
		using StreamReader reader = createReader(csv);

		// Act
		bool result = CustomOptionCsvProcessor.TryImportToStream(reader);

		// Assert
		Assert.True(result);
		Assert.Equal(1, presetOption.Object.Selection);
		Assert.Equal(0, hiddenOption.Object.Selection);
		Assert.Equal(2, unmatchedOption.Object.Selection);
		Assert.Equal(7, matchedOption.Object.Selection);
		mockLogicOptions.Verify(l => l.SyncOptions(), Times.Once);
	}

	[Fact]
	public void TryImportToStream_WhenVersionNeedsMigration_MigratesLegacyOptionKeys()
	{
		// Arrange
		setupDefaultGameOptionsManager();

		Mock<IOption> migratedOption = createMockOption(1, "MeetingOptionUseRaiseHand", "RaiseHand", "Off", false, 0);
		registerCategory(OptionTab.GeneralTab, 30, "Meeting", migratedOption.Object);

		string csv = string.Join(
			"\n",
			"Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.10.0.0,Exported on:now",
			"Name,OptionValue,CustomOptionName,SelectedIndex",
			"OldRaiseHand,1,UseRaiseHand,1");
		using StreamReader reader = createReader(csv);

		// Act
		bool result = CustomOptionCsvProcessor.TryImportToStream(reader);

		// Assert
		Assert.True(result);
		Assert.Equal(1, migratedOption.Object.Selection);
	}

	[Fact]
	public void TryImportToStream_WhenVersionIsCurrentOrNewer_DoesNotMigrateLegacyOptionKeys()
	{
		// Arrange
		setupDefaultGameOptionsManager();

		Mock<IOption> migratedOption = createMockOption(1, "MeetingOptionUseRaiseHand", "RaiseHand", "Off", false, 0);
		registerCategory(OptionTab.GeneralTab, 30, "Meeting", migratedOption.Object);

		string csv = string.Join(
			"\n",
			$"Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.{MigratorManager.Version}.0.0,Exported on:now",
			"Name,OptionValue,CustomOptionName,SelectedIndex",
			"OldRaiseHand,1,UseRaiseHand,1");
		using StreamReader reader = createReader(csv);

		// Act
		bool result = CustomOptionCsvProcessor.TryImportToStream(reader);

		// Assert
		Assert.True(result);
		Assert.Equal(0, migratedOption.Object.Selection);
	}

	[Fact]
	public void TryImportToStream_DeserializesRoleAssignModelAndIgnoresEmptyModel()
	{
		// Arrange
		setupDefaultGameOptionsManager();
		string serialized = buildSerializedFilterWithSheriff();

		string csv = string.Join(
			"\n",
			$"Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.{MigratorManager.Version}.0.0,Exported on:now",
			"Name,OptionValue,CustomOptionName,SelectedIndex",
			"BytedRoleAssignModel,",
			$"BytedRoleAssignModel,{serialized}");
		using StreamReader reader = createReader(csv);

		// Act
		bool result = CustomOptionCsvProcessor.TryImportToStream(reader);

		// Assert
		Assert.True(result);
		Assert.Single(RoleAssignFilter.Instance.Model.FilterSet);
		RoleFilterSetData deserializedFilter = RoleAssignFilter.Instance.Model.FilterSet.Values.Single();
		Assert.Contains((RoleAssignFilterId)ExtremeRoleId.Sheriff, deserializedFilter.RoleIds);
	}

	[Fact]
	public void TryImportToStream_VanillaNormalAndHideNSeek_AppliesDirectCastAndMigratedOptionsInOrder()
	{
		// Arrange
		Mock<IGameOptions> normalDirectSource = new(IntPtr.Zero);
		Mock<NormalGameOption> normalDirect = new(IntPtr.Zero);
		Mock<IGameOptions> normalMigratedSource = new(IntPtr.Zero);
		Mock<NormalGameOption> normalMigratedTarget = new(IntPtr.Zero);
		Mock<IGameOptions> hnsDirectSource = new(IntPtr.Zero);
		Mock<HnSGameOption> hnsDirect = new(IntPtr.Zero);
		Mock<IGameOptions> hnsMigratedSource = new(IntPtr.Zero);
		Mock<HnSGameOption> hnsMigratedTarget = new(IntPtr.Zero);

		tryCastNormalMap[normalDirectSource.Object] = normalDirect.Object;
		tryCastNormalMap[normalMigratedSource.Object] = null;
		tryCastHnsMap[hnsDirectSource.Object] = hnsDirect.Object;
		tryCastHnsMap[hnsMigratedSource.Object] = null;

		Mock<GameOptionsFactory> mockFactory = new(IntPtr.Zero);
		mockFactory.Setup(f => f.FromBytes(It.Is<Il2CppStructArray<byte>>(a => matchesBytes(a, 1, 2)))).Returns(normalDirectSource.Object);
		mockFactory.Setup(f => f.FromBytes(It.Is<Il2CppStructArray<byte>>(a => matchesBytes(a, 3)))).Returns(normalMigratedSource.Object);
		mockFactory.Setup(f => f.FromBytes(It.Is<Il2CppStructArray<byte>>(a => matchesBytes(a, 4)))).Returns(hnsDirectSource.Object);
		mockFactory.Setup(f => f.FromBytes(It.Is<Il2CppStructArray<byte>>(a => matchesBytes(a, 5)))).Returns(hnsMigratedSource.Object);

		List<NormalGameOption> assignedNormalOptions = new();
		List<HnSGameOption> assignedHnsOptions = new();

		Mock<GameOptionsManager> mockManager = new(IntPtr.Zero);
		mockManager.SetupGet(m => m.gameOptionsFactory).Returns(mockFactory.Object);
		mockManager.Setup(m => m.MigrateNormalGameOptions(normalMigratedSource.Object)).Returns(normalMigratedTarget.Object);
		mockManager.Setup(m => m.MigrateHideNSeekGameOptions(hnsMigratedSource.Object)).Returns(hnsMigratedTarget.Object);
		mockManager.SetupSet(m => m.normalGameHostOptions = It.IsAny<NormalGameOption>())
			.Callback((NormalGameOption value) => assignedNormalOptions.Add(value));
		mockManager.SetupSet(m => m.hideNSeekGameHostOptions = It.IsAny<HnSGameOption>())
			.Callback((HnSGameOption value) => assignedHnsOptions.Add(value));
		setGameOptionsManager(mockManager.Object);

		string csv = string.Join(
			"\n",
			$"Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.{MigratorManager.Version}.0.0,Exported on:now",
			"Name,OptionValue,CustomOptionName,SelectedIndex",
			"BytedVanillaOptions,Normal,1",
			"BytedVanillaOptions,Normal,2",
			"BytedVanillaOptions,NormalFools,3",
			"BytedVanillaOptions,HideNSeek,4",
			"BytedVanillaOptions,SeekFools,5");
		using StreamReader reader = createReader(csv);

		// Act
		bool result = CustomOptionCsvProcessor.TryImportToStream(reader);

		// Assert
		Assert.True(result);
		Assert.Equal(2, assignedNormalOptions.Count);
		Assert.Same(normalDirect.Object, assignedNormalOptions[0]);
		Assert.Same(normalMigratedTarget.Object, assignedNormalOptions[1]);
		Assert.Equal(2, assignedHnsOptions.Count);
		Assert.Same(hnsDirect.Object, assignedHnsOptions[0]);
		Assert.Same(hnsMigratedTarget.Object, assignedHnsOptions[1]);
		mockManager.Verify(m => m.MigrateNormalGameOptions(normalMigratedSource.Object), Times.Once);
		mockManager.Verify(m => m.MigrateHideNSeekGameOptions(hnsMigratedSource.Object), Times.Once);
		mockManager.Verify(m => m.SaveNormalHostOptions(), Times.Exactly(2));
		mockManager.Verify(m => m.SaveHideNSeekHostOptions(), Times.Exactly(2));
	}

	[Fact]
	public void TryImportToStream_VanillaOptionFromBytesReturnsNull_SkipsWithoutSaving()
	{
		// Arrange
		Mock<GameOptionsFactory> mockFactory = new(IntPtr.Zero);
		mockFactory.Setup(f => f.FromBytes(It.Is<Il2CppStructArray<byte>>(a => matchesBytes(a, 6)))).Returns((IGameOptions)null!);

		Mock<GameOptionsManager> mockManager = new(IntPtr.Zero);
		mockManager.SetupGet(m => m.gameOptionsFactory).Returns(mockFactory.Object);
		setGameOptionsManager(mockManager.Object);

		string csv = string.Join(
			"\n",
			$"Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.{MigratorManager.Version}.0.0,Exported on:now",
			"Name,OptionValue,CustomOptionName,SelectedIndex",
			"BytedVanillaOptions,Normal,6");
		using StreamReader reader = createReader(csv);

		// Act
		bool result = CustomOptionCsvProcessor.TryImportToStream(reader);

		// Assert
		Assert.True(result);
		mockFactory.Verify(f => f.FromBytes(It.Is<Il2CppStructArray<byte>>(a => matchesBytes(a, 6))), Times.Once);
		mockManager.Verify(m => m.SaveNormalHostOptions(), Times.Never);
		mockManager.Verify(m => m.SaveHideNSeekHostOptions(), Times.Never);
	}

	[Fact]
	public void TryImportToStream_VanillaOptionUnknownMode_IgnoresWithoutSaving()
	{
		// Arrange
		Mock<IGameOptions> unknownOption = new(IntPtr.Zero);
		Mock<GameOptionsFactory> mockFactory = new(IntPtr.Zero);
		mockFactory.Setup(f => f.FromBytes(It.Is<Il2CppStructArray<byte>>(a => matchesBytes(a, 7)))).Returns(unknownOption.Object);

		Mock<GameOptionsManager> mockManager = new(IntPtr.Zero);
		mockManager.SetupGet(m => m.gameOptionsFactory).Returns(mockFactory.Object);
		setGameOptionsManager(mockManager.Object);

		string csv = string.Join(
			"\n",
			$"Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.{MigratorManager.Version}.0.0,Exported on:now",
			"Name,OptionValue,CustomOptionName,SelectedIndex",
			"BytedVanillaOptions,None,7");
		using StreamReader reader = createReader(csv);

		// Act
		bool result = CustomOptionCsvProcessor.TryImportToStream(reader);

		// Assert
		Assert.True(result);
		mockFactory.Verify(f => f.FromBytes(It.Is<Il2CppStructArray<byte>>(a => matchesBytes(a, 7))), Times.Once);
		mockManager.Verify(m => m.SaveNormalHostOptions(), Times.Never);
		mockManager.Verify(m => m.SaveHideNSeekHostOptions(), Times.Never);
	}

	[Fact]
	public void TryImportToStream_WhenGameManagerIsNull_ReturnsTrueWithoutSync()
	{
		// Arrange
		setupDefaultGameOptionsManager();
		Mock<MockGameManagerget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns((GameManager)null!);
		MockGameManagerget_InstanceHelper.Instance = helper.Object;

		string csv = string.Join(
			"\n",
			$"Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.{MigratorManager.Version}.0.0,Exported on:now",
			"Name,OptionValue,CustomOptionName,SelectedIndex");
		using StreamReader reader = createReader(csv);

		// Act
		bool result = CustomOptionCsvProcessor.TryImportToStream(reader);

		// Assert
		Assert.True(result);
		helper.Verify(h => h.Invoke(), Times.Once);
	}

	[Fact]
	public void TryImportToStream_WhenLogicOptionsIsNull_ReturnsTrueWithoutSync()
	{
		// Arrange
		setupDefaultGameOptionsManager();

		Mock<GameManager> mockGameManager = new(IntPtr.Zero);
		mockGameManager.SetupGet(g => g.LogicOptions).Returns((LogicOptions)null!);
		setGameManager(mockGameManager.Object);

		string csv = string.Join(
			"\n",
			$"Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.{MigratorManager.Version}.0.0,Exported on:now",
			"Name,OptionValue,CustomOptionName,SelectedIndex");
		using StreamReader reader = createReader(csv);

		// Act
		bool result = CustomOptionCsvProcessor.TryImportToStream(reader);

		// Assert
		Assert.True(result);
		mockGameManager.VerifyGet(g => g.LogicOptions, Times.Once);
	}

	[Fact]
	public void Export_WhenFileDialogDisabled_WritesOptionCsvAndReturnsTrue()
	{
		// Arrange
		Environment.CurrentDirectory = this.tempDir;
		setupDefaultGameOptionsManager();

		Mock<IOption> option = createMockOption(1, "ExportFileOpt", "ExportFileTitle", "Val", false, 4);
		registerCategory(OptionTab.GeneralTab, 40, "ExportFile", option.Object);

		// Act
		bool exported = CustomOptionCsvProcessor.Export();
		string csvPath = Path.Combine(this.tempDir, "option.csv");
		bool fileExists = File.Exists(csvPath);
		string content = fileExists ? File.ReadAllText(csvPath, Encoding.UTF8) : string.Empty;

		// Assert
		Assert.True(exported);
		Assert.True(fileExists);
		Assert.Contains("ExportFileTitle,Val,ExportFileOpt,4", content);
	}

	[Fact]
	public void Import_WhenOptionCsvExists_UpdatesSelectionAndReturnsTrue()
	{
		// Arrange
		Environment.CurrentDirectory = this.tempDir;
		setupDefaultGameOptionsManager();

		Mock<IOption> option = createMockOption(1, "ImportFileOpt", "ImportFileTitle", "Val", false, 0);
		registerCategory(OptionTab.GeneralTab, 40, "ImportFile", option.Object);

		string csv = string.Join(
			"\n",
			$"Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.{MigratorManager.Version}.0.0,Exported on:now",
			"Name,OptionValue,CustomOptionName,SelectedIndex",
			"ImportFileTitle,Val,ImportFileOpt,4");
		File.WriteAllText(Path.Combine(this.tempDir, "option.csv"), csv, new UTF8Encoding(true));

		// Act
		bool imported = CustomOptionCsvProcessor.Import();

		// Assert
		Assert.True(imported);
		Assert.Equal(4, option.Object.Selection);
	}

	[Fact]
	public void Import_WhenFileDoesNotExist_ReturnsFalse()
	{
		// Arrange
		Environment.CurrentDirectory = this.tempDir;

		// Act
		bool imported = CustomOptionCsvProcessor.Import();

		// Assert
		Assert.False(imported);
	}

	[Fact]
	public void Import_WhenFileIsEmpty_ReturnsFalse()
	{
		// Arrange
		Environment.CurrentDirectory = this.tempDir;
		File.WriteAllText(Path.Combine(this.tempDir, "option.csv"), string.Empty);

		// Act
		bool imported = CustomOptionCsvProcessor.Import();

		// Assert
		Assert.False(imported);
	}

	[Fact]
	public void Import_WhenFileHasMalformedLine_ReturnsFalse()
	{
		// Arrange
		Environment.CurrentDirectory = this.tempDir;
		setupDefaultGameOptionsManager();

		string csv = string.Join(
			"\n",
			$"Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.{MigratorManager.Version}.0.0,Exported on:now",
			"Name,OptionValue,CustomOptionName,SelectedIndex",
			"BrokenLineWithoutColumns");
		File.WriteAllText(Path.Combine(this.tempDir, "option.csv"), csv, new UTF8Encoding(true));

		// Act
		bool imported = CustomOptionCsvProcessor.Import();

		// Assert
		Assert.False(imported);
	}

	[Fact]
	public void Export_WhenTargetPathIsDirectory_ReturnsFalse()
	{
		// Arrange
		Environment.CurrentDirectory = this.tempDir;
		Directory.CreateDirectory(Path.Combine(this.tempDir, "option.csv"));

		// Act
		bool exported = CustomOptionCsvProcessor.Export();

		// Assert
		Assert.False(exported);
	}

	[Fact]
	public void Export_WhenDialogCancelled_ReturnsFalse()
	{
		// Arrange
		setTwitchManagerExists(true);
		nextSaveFileResult = null;

		// Act
		bool exported = CustomOptionCsvProcessor.Export();

		// Assert
		Assert.False(exported);
	}

	[Fact]
	public void Export_WhenDialogReturnsBlankFilePath_ReturnsFalse()
	{
		// Arrange
		setTwitchManagerExists(true);
		nextSaveFileResult = new HelperFileInfo("   ", null);

		// Act
		bool exported = CustomOptionCsvProcessor.Export();

		// Assert
		Assert.False(exported);
	}

	[Fact]
	public void Export_WhenDialogPathOmitsCsvExtension_AppendsCsvAndWritesFile()
	{
		// Arrange
		setTwitchManagerExists(true);
		setupDefaultGameOptionsManager();
		string pathWithoutExt = Path.Combine(this.tempDir, "custom_export");
		nextSaveFileResult = new HelperFileInfo(pathWithoutExt, "custom_export");

		// Act
		bool exported = CustomOptionCsvProcessor.Export();
		string expectedPath = $"{pathWithoutExt}.csv";
		bool fileExists = File.Exists(expectedPath);
		string content = fileExists ? File.ReadAllText(expectedPath, Encoding.UTF8) : string.Empty;

		// Assert
		Assert.True(exported);
		Assert.True(fileExists);
		Assert.StartsWith("Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.", content);
	}

	[Fact]
	public void Export_WhenDialogPathHasUpperCsvExtension_WritesFileWithoutDoubleExtension()
	{
		// Arrange
		setTwitchManagerExists(true);
		setupDefaultGameOptionsManager();
		string pathWithExt = Path.Combine(this.tempDir, "custom_export.CSV");
		nextSaveFileResult = new HelperFileInfo(pathWithExt, "custom_export.CSV");

		// Act
		bool exported = CustomOptionCsvProcessor.Export();
		bool fileExists = File.Exists(pathWithExt);
		bool doubleExtExists = File.Exists($"{pathWithExt}.csv");
		string content = fileExists ? File.ReadAllText(pathWithExt, Encoding.UTF8) : string.Empty;

		// Assert
		Assert.True(exported);
		Assert.True(fileExists);
		Assert.False(doubleExtExists);
		Assert.StartsWith("Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.", content);
	}

	[Fact]
	public void Import_WhenDialogCancelled_ReturnsFalse()
	{
		// Arrange
		setTwitchManagerExists(true);
		nextOpenFileResult = null;

		// Act
		bool imported = CustomOptionCsvProcessor.Import();

		// Assert
		Assert.False(imported);
	}

	[Fact]
	public void Import_WhenDialogReturnsBlankFilePath_ReturnsFalse()
	{
		// Arrange
		setTwitchManagerExists(true);
		nextOpenFileResult = new HelperFileInfo("   ", null);

		// Act
		bool imported = CustomOptionCsvProcessor.Import();

		// Assert
		Assert.False(imported);
	}

	[Fact]
	public void Import_WhenDialogPathIsNotCsv_ReturnsFalse()
	{
		// Arrange
		setTwitchManagerExists(true);
		string nonCsvPath = Path.Combine(this.tempDir, "option.txt");
		File.WriteAllText(nonCsvPath, "dummy");
		nextOpenFileResult = new HelperFileInfo(nonCsvPath, "option.txt");

		// Act
		bool imported = CustomOptionCsvProcessor.Import();

		// Assert
		Assert.False(imported);
	}

	[Fact]
	public void Import_WhenDialogPathIsValidUpperCsv_ImportsSelectionAndReturnsTrue()
	{
		// Arrange
		setTwitchManagerExists(true);
		setupDefaultGameOptionsManager();

		Mock<IOption> option = createMockOption(1, "DialogImportOpt", "DialogImportTitle", "Val", false, 0);
		registerCategory(OptionTab.GeneralTab, 50, "DialogImport", option.Object);

		string csvPath = Path.Combine(this.tempDir, "dialog_import.CSV");
		string csv = string.Join(
			"\n",
			$"Game Infos,AmongUs ver.2026.9.29,ExtremeRoles ver.{MigratorManager.Version}.0.0,Exported on:now",
			"Name,OptionValue,CustomOptionName,SelectedIndex",
			"DialogImportTitle,Val,DialogImportOpt,6");
		File.WriteAllText(csvPath, csv, new UTF8Encoding(true));
		nextOpenFileResult = new HelperFileInfo(csvPath, "dialog_import.CSV");

		// Act
		bool imported = CustomOptionCsvProcessor.Import();

		// Assert
		Assert.True(imported);
		Assert.Equal(6, option.Object.Selection);
	}

	private static void clearStaticPatchMaps()
	{
		castToIGameOptionsMap.Clear();
		tryCastNormalMap.Clear();
		tryCastHnsMap.Clear();
		mockByteArrays.Clear();
		nextSaveFileResult = null;
		nextOpenFileResult = null;
	}

	private static string buildSerializedFilterWithSheriff()
	{
		RoleAssignFilterModel tempFilterModel = new(RoleAssignFilter.Instance.Model.Config);
		Guid filterGuid = Guid.NewGuid();
		RoleAssignFilterModelUpdater.AddFilter(tempFilterModel, filterGuid);
		RoleAssignFilterModelUpdater.AddRoleData(tempFilterModel, filterGuid, ExtremeRoleId.Sheriff);
		return tempFilterModel.SerializeToString();
	}

	private static StreamReader createReader(string content)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(content);
		return new StreamReader(new MemoryStream(bytes), new UTF8Encoding(false));
	}

	private static Il2CppStructArray<byte> createMockByteArray(params byte[] values)
	{
		Il2CppStructArray<byte> mockArray = new Mock<Il2CppStructArray<byte>>(IntPtr.Zero).Object;
		mockByteArrays[mockArray] = values;
		return mockArray;
	}

	private static bool matchesBytes(Il2CppStructArray<byte> array, params byte[] expected)
	{
		if (!mockByteArrays.TryGetValue(array, out byte[]? actual) || actual.Length != expected.Length)
		{
			return false;
		}

		for (int i = 0; i < expected.Length; i++)
		{
			if (actual[i] != expected[i])
			{
				return false;
			}
		}

		return true;
	}

	private static Mock<IOption> createMockOption(
		int id,
		string name,
		string transedTitle,
		string transedValue,
		bool isHidden,
		int selection)
	{
		Mock<IOptionInfo> info = new();
		info.SetupGet(i => i.Id).Returns(id);
		info.SetupGet(i => i.Name).Returns(name);
		info.SetupGet(i => i.IsHidden).Returns(isHidden);

		Mock<IOption> option = new();
		option.SetupGet(o => o.Info).Returns(info.Object);
		option.SetupGet(o => o.TransedTitle).Returns(transedTitle);
		option.SetupGet(o => o.TransedValue).Returns(transedValue);
		option.SetupProperty(o => o.Selection, selection);
		return option;
	}

	private static void registerCategory(OptionTab tab, int categoryId, string categoryName, params IOption[] options)
	{
		OptionPack pack = new();
		foreach (IOption option in options)
		{
			pack.AddOption(option.Info.Id, option);
		}

		OptionCategory category = new(tab, categoryId, categoryName, pack);
		OptionManager.Instance.RegisterOptionGroup(tab, category);
	}

	private static void setupDefaultGameOptionsManager()
	{
		Mock<GameOptionsFactory> mockFactory = new(IntPtr.Zero);
		Mock<GameOptionsManager> mockManager = new(IntPtr.Zero);
		mockManager.SetupGet(m => m.gameOptionsFactory).Returns(mockFactory.Object);
		mockManager.SetupGet(m => m.normalGameHostOptions).Returns((NormalGameOption)null!);
		mockManager.SetupGet(m => m.hideNSeekGameHostOptions).Returns((HnSGameOption)null!);
		setGameOptionsManager(mockManager.Object);
	}

	private static void setGameOptionsManager(GameOptionsManager manager)
	{
		Mock<MockGameOptionsManagerget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(manager);
		MockGameOptionsManagerget_InstanceHelper.Instance = helper.Object;
	}

	private static void setGameManager(GameManager? manager)
	{
		Mock<MockGameManagerget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(manager!);
		MockGameManagerget_InstanceHelper.Instance = helper.Object;
	}

	private static void setTwitchManagerExists(bool exists)
	{
		Mock<MockDestroyableSingletonget_InstanceExistsHelper<TwitchManager>> mockTwitchExists = new();
		mockTwitchExists.Setup(x => x.Invoke()).Returns(exists);
		MockDestroyableSingletonget_InstanceExistsHelper<TwitchManager>.Instance = mockTwitchExists.Object;
	}

	private void patchHelpers()
	{
		patchWithTranspiler("tryGetVanillaOption", nameof(tryGetVanillaOptionTranspiler));
		patchWithTranspiler("applyNormalGameOptions", nameof(tryCastNormalTranspiler));
		patchWithTranspiler("applyHideNSeekGameOptions", nameof(tryCastHnsTranspiler));
		patchWithTranspiler("exportIGameOptions", nameof(exportIGameOptionsBytesTranspiler));
		patchWithTranspiler("applyVanillaOption", nameof(applyVanillaOptionBytesTranspiler));

		MethodInfo saveFileMethod = typeof(WinApiHelper)
			.GetMethod(nameof(WinApiHelper.SaveFile), BindingFlags.Public | BindingFlags.Static)!;
		MethodInfo saveFilePrefix = typeof(CustomOptionCsvProcessorTests)
			.GetMethod(nameof(winApiSaveFilePrefix), BindingFlags.NonPublic | BindingFlags.Static)!;
		this.harmony.Patch(saveFileMethod, prefix: new HarmonyMethod(saveFilePrefix));

		MethodInfo openFileMethod = typeof(WinApiHelper)
			.GetMethod(nameof(WinApiHelper.OpenFile), BindingFlags.Public | BindingFlags.Static)!;
		MethodInfo openFilePrefix = typeof(CustomOptionCsvProcessorTests)
			.GetMethod(nameof(winApiOpenFilePrefix), BindingFlags.NonPublic | BindingFlags.Static)!;
		this.harmony.Patch(openFileMethod, prefix: new HarmonyMethod(openFilePrefix));
	}

	private void patchWithTranspiler(string targetMethodName, string transpilerMethodName)
	{
		MethodInfo targetMethod = typeof(CustomOptionCsvProcessor)
			.GetMethod(targetMethodName, BindingFlags.NonPublic | BindingFlags.Static)!;
		MethodInfo transpilerMethod = typeof(CustomOptionCsvProcessorTests)
			.GetMethod(transpilerMethodName, BindingFlags.NonPublic | BindingFlags.Static)!;
		this.harmony.Patch(targetMethod, transpiler: new HarmonyMethod(transpilerMethod));
	}

	private static bool winApiSaveFilePrefix(ref HelperFileInfo? __result)
	{
		__result = nextSaveFileResult;
		return false;
	}

	private static bool winApiOpenFilePrefix(ref HelperFileInfo? __result)
	{
		__result = nextOpenFileResult;
		return false;
	}

	private static IEnumerable<CodeInstruction> replaceCallInstructions(
		IEnumerable<CodeInstruction> instructions,
		MethodInfo target,
		MethodInfo replacement)
	{
		int replacedCount = 0;
		foreach (CodeInstruction instruction in instructions)
		{
			if (instruction.Calls(target))
			{
				replacedCount++;
				yield return new CodeInstruction(OpCodes.Call, replacement);
			}
			else
			{
				yield return instruction;
			}
		}

		if (replacedCount == 0)
		{
			throw new InvalidOperationException(
				$"Transpiler target call not found: {target.DeclaringType?.Name}.{target.Name}");
		}
	}

	private static IEnumerable<CodeInstruction> tryGetVanillaOptionTranspiler(
		IEnumerable<CodeInstruction> instructions)
	{
		MethodInfo target = typeof(Il2CppExtension)
			.GetMethod(nameof(Il2CppExtension.IsTryCast), BindingFlags.Public | BindingFlags.Static)!
			.MakeGenericMethod(typeof(IGameOptions));
		MethodInfo replacement = typeof(CustomOptionCsvProcessorTests)
			.GetMethod(nameof(tryCastIGameOptionsForTest), BindingFlags.NonPublic | BindingFlags.Static)!;
		return replaceCallInstructions(instructions, target, replacement);
	}

	private static IEnumerable<CodeInstruction> tryCastNormalTranspiler(
		IEnumerable<CodeInstruction> instructions)
	{
		MethodInfo target = typeof(Il2CppExtension)
			.GetMethod(nameof(Il2CppExtension.IsTryCast), BindingFlags.Public | BindingFlags.Static)!
			.MakeGenericMethod(typeof(NormalGameOption));
		MethodInfo replacement = typeof(CustomOptionCsvProcessorTests)
			.GetMethod(nameof(tryCastNormalForTest), BindingFlags.NonPublic | BindingFlags.Static)!;
		return replaceCallInstructions(instructions, target, replacement);
	}

	private static IEnumerable<CodeInstruction> tryCastHnsTranspiler(
		IEnumerable<CodeInstruction> instructions)
	{
		MethodInfo target = typeof(Il2CppExtension)
			.GetMethod(nameof(Il2CppExtension.IsTryCast), BindingFlags.Public | BindingFlags.Static)!
			.MakeGenericMethod(typeof(HnSGameOption));
		MethodInfo replacement = typeof(CustomOptionCsvProcessorTests)
			.GetMethod(nameof(tryCastHnsForTest), BindingFlags.NonPublic | BindingFlags.Static)!;
		return replaceCallInstructions(instructions, target, replacement);
	}

	private static IEnumerable<CodeInstruction> exportIGameOptionsBytesTranspiler(
		IEnumerable<CodeInstruction> instructions)
	{
		MethodInfo target = typeof(Il2CppArrayBase<byte>)
			.GetMethod(nameof(Il2CppArrayBase<byte>.GetEnumerator), BindingFlags.Public | BindingFlags.Instance)!;
		MethodInfo replacement = typeof(CustomOptionCsvProcessorTests)
			.GetMethod(nameof(getByteEnumeratorForTest), BindingFlags.NonPublic | BindingFlags.Static)!;
		return replaceCallInstructions(instructions, target, replacement);
	}

	private static IEnumerable<CodeInstruction> applyVanillaOptionBytesTranspiler(
		IEnumerable<CodeInstruction> instructions)
	{
		MethodInfo target = typeof(Il2CppStructArray<byte>)
			.GetMethod("op_Implicit", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(byte[]) }, null)!;
		MethodInfo replacement = typeof(CustomOptionCsvProcessorTests)
			.GetMethod(nameof(createMockByteArrayForTest), BindingFlags.NonPublic | BindingFlags.Static)!;
		return replaceCallInstructions(instructions, target, replacement);
	}

	private static bool tryLookupCast<T>(
		Dictionary<object, T?> map,
		Il2CppObjectBase? self,
		out T? obj) where T : class
	{
		if (self != null && map.TryGetValue(self, out obj))
		{
			return obj != null;
		}

		obj = null;
		return false;
	}

	private static bool tryCastIGameOptionsForTest(Il2CppObjectBase? self, out IGameOptions? obj)
	{
		if (self != null && castToIGameOptionsMap.TryGetValue(self, out obj))
		{
			return obj != null;
		}

		obj = null;
		return false;
	}

	private static bool tryCastNormalForTest(Il2CppObjectBase? self, out NormalGameOption? obj)
		=> tryLookupCast(tryCastNormalMap, self, out obj);

	private static bool tryCastHnsForTest(Il2CppObjectBase? self, out HnSGameOption? obj)
		=> tryLookupCast(tryCastHnsMap, self, out obj);

	private static IEnumerator<byte> getByteEnumeratorForTest(Il2CppArrayBase<byte> array)
	{
		if (array is Il2CppStructArray<byte> structArray &&
			mockByteArrays.TryGetValue(structArray, out byte[]? values))
		{
			return ((IEnumerable<byte>)values).GetEnumerator();
		}

		return Array.Empty<byte>().AsEnumerable().GetEnumerator();
	}

	private static Il2CppStructArray<byte> createMockByteArrayForTest(byte[] values)
		=> createMockByteArray(values);
}
