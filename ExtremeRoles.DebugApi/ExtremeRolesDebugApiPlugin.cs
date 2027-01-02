using System;
using System.Net.Http;
using System.Reflection;

using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;

using ExtremeRoles.DebugApi.Handlers;
using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.DebugApi.Patches.Ability;
using ExtremeRoles.DebugApi.Patches.Input;
using ExtremeRoles.DebugApi.Patches.Navigation;
using ExtremeRoles.DebugApi.Patches.RemoveAccount;
using ExtremeRoles.DebugApi.Patches.RoleAssign;
using ExtremeRoles.DebugApi.Recording;
using ExtremeRoles.DebugApi.RoleAssignment;
using ExtremeRoles.DebugApi.State;
using ExtremeRoles.Module;
using ExtremeRoles.Test;

namespace ExtremeRoles.DebugApi;

#nullable enable

[BepInAutoPlugin("me.yukieiji.extremeroles.debugapi", "Extreme Roles Debug API")]
[BepInDependency(
	ExtremeRolesPlugin.Id,
	BepInDependency.DependencyFlags.HardDependency)]
[BepInDependency(
	ExtremeRolesTestPlugin.Id,
	BepInDependency.DependencyFlags.HardDependency)]
[BepInProcess("Among Us.exe")]
public sealed partial class ExtremeRolesDebugApiPlugin : BasePlugin
{
	public static ExtremeRolesDebugApiPlugin Instance { get; private set; } = null!;

	public Harmony Harmony { get; } = new Harmony(Id);

	public IServiceProvider Provider =>
		this.serviceProvider ?? throw new InvalidOperationException("ExtremeRolesDebugApiPlugin is not loaded.");

	private ServiceProvider? serviceProvider;

	public ExtremeRolesDebugApiPlugin() : base()
	{
		Instance = this;
	}

	public override void Load()
	{
		ConfigEntry<bool> autoHostLobbyOnStartup = Config.Bind(
			"DebugApi",
			"AutoHostLobbyOnStartup",
			false,
			"Automatically navigate to local lobby on startup.");
		ConfigEntry<bool> enableRemoveAccount = Config.Bind(
			"DebugApi",
			"EnableRemoveAccount",
			true,
			"Bypass EOS/account login checks for local debugging.");
		ConfigEntry<string> recordPath = Config.Bind(
			"DebugApi",
			"RecordPath",
			string.Empty,
			"Output directory path for debug screen recordings.");
		ConfigEntry<string> ffmpegPath = Config.Bind(
			"DebugApi",
			"FfmpegPath",
			DebugApiSettings.DefaultFfmpegPath,
			"Path to ffmpeg executable used for video encoding.");

		var settings = new DebugApiSettings(
			autoHostLobbyOnStartup.Value,
			enableRemoveAccount.Value,
			recordPath.Value,
			ffmpegPath.Value);

		this.serviceProvider = buildProvider(Log, settings);
		AppDomain.CurrentDomain.ProcessExit += this.onProcessExit;

		this.AddComponent<DebugApiInputTicker>();
		this.AddComponent<DebugApiScreenRecorderBehaviour>();
		this.applyPatches(settings.EnableRemoveAccount);
		registerEndpoints(this.serviceProvider);

		Log.LogInfo("ExtremeRoles.DebugApi loaded.");
	}

	public override bool Unload()
	{
		AppDomain.CurrentDomain.ProcessExit -= this.onProcessExit;
		this.Harmony.UnpatchSelf();
		this.serviceProvider?.Dispose();
		this.serviceProvider = null;
		return base.Unload();
	}

	private void onProcessExit(object? sender, EventArgs e)
	{
		ServiceProvider? provider = this.serviceProvider;
		if (provider is null)
		{
			return;
		}

		try
		{
			IScreenRecordingController? recorder = provider.GetService<IScreenRecordingController>();
			if (recorder is not null && recorder.State == RecordingState.Recording)
			{
				recorder.Stop();
			}
		}
		catch (ObjectDisposedException)
		{
		}
	}

	private void applyPatches(bool enableRemoveAccount)
	{
		Assembly assembly = typeof(ExtremeRolesDebugApiPlugin).Assembly;
		if (enableRemoveAccount)
		{
			this.Harmony.PatchAll(assembly);
			return;
		}

		string? removeAccountNamespace = typeof(AccountManagerCanPlayOnlinePatch).Namespace;
		foreach (Type type in assembly.GetTypes())
		{
			if (type.GetCustomAttribute<HarmonyPatch>() is null)
			{
				continue;
			}

			if (string.Equals(type.Namespace, removeAccountNamespace, StringComparison.Ordinal))
			{
				continue;
			}

			this.Harmony.PatchAll(type);
		}
	}

	private static ServiceProvider buildProvider(ManualLogSource logger, IDebugApiSettings settings)
	{
		var services = new ServiceCollection();
		services
			.AddSingleton(logger)
			.AddSingleton<IDebugApiLogger, BepInExDebugApiLogger>()
			.AddSingleton(settings)
			.AddSingleton<ILobbyNavigationState, LobbyNavigationState>()
			.AddSingleton<ILobbyNavigationController, LobbyNavigationController>()
			.AddSingleton<IRoleReservationStore, RoleReservationStore>()
			.AddSingleton<IVirtualKeyboardState, VirtualKeyboardState>()
			.AddSingleton<IMovementEmulatorState, MovementEmulatorState>()
			.AddSingleton<ILocalAbilityButtonResolver, LocalAbilityButtonResolver>()
			.AddSingleton<IAbilityEventRecorder, AbilityEventRecorder>()
			.AddSingleton<IKeyBindingResolver, KeyBindingResolver>()
			.AddSingleton<ITestRunnerController, TestRunnerController>()
			.AddSingleton<IRecordPathEnvironment, SystemRecordPathEnvironment>()
			.AddSingleton<IRecordPathResolver, RecordPathResolver>()
			.AddSingleton<IVideoFrameWriterFactory, FfmpegVideoFrameWriterFactory>()
			.AddSingleton<IScreenRecordingController, ScreenRecordingController>()
			.AddSingleton<InputActionRequestPlanner>()
			.AddSingleton<InputMoveRequestPlanner>()
			.AddSingleton<InputTickerBody>()
			.AddSingleton<ExtremeAbilityButtonPatchBody>()
			.AddSingleton<UnityInputPatchBody>()
			.AddSingleton<RewiredPlayerPatchBody>()
			.AddSingleton<KeyboardJoystickPatchBody>()
			.AddSingleton<MainMenuManagerStartPatchBody>()
			.AddSingleton<HostLocalGameButtonPatchBody>()
			.AddSingleton<JoinLocalGameButtonPatchBody>()
			.AddSingleton<ExtremeRoleAssignDataBuilderPatchBody>()
			.AddSingleton<RoleManagerSelectRolesPatchBody>()

			.AddSingleton<GetStatusHandler>()
			.AddSingleton<GetPlayersHandler>()
			.AddSingleton<GetAbilitiesHandler>()
			.AddSingleton<GetMeetingHandler>()
			.AddSingleton<GetTasksHandler>()
			.AddSingleton<GetMapHandler>()
			.AddSingleton<GetRolesCatalogHandler>()
			.AddSingleton<PostHostLobbyHandler>()
			.AddSingleton<PostHostOnlineLobbyHandler>()
			.AddSingleton<PostJoinLobbyHandler>()
			.AddSingleton<PostLeaveLobbyHandler>()
			.AddSingleton<PostStartGameHandler>()
			.AddSingleton<PostEndGameHandler>()
			.AddSingleton<PostReturnLobbyHandler>()
			.AddSingleton<PostSpawnDummiesHandler>()
			.AddSingleton<GetRoleAssignHandler>()
			.AddSingleton<PostRoleAssignHandler>()
			.AddSingleton<DeleteRoleAssignHandler>()
			.AddSingleton<GetKeyBindingsHandler>()
			.AddSingleton<PostInputKeyHandler>()
			.AddSingleton<PostInputMoveHandler>()
			.AddSingleton<PostInputStopHandler>()
			.AddSingleton<GetInputStateHandler>()
			.AddSingleton<PostInputMeetingButtonHandler>()
			.AddSingleton<PostTeleportHandler>()
			.AddSingleton<PostAbilityHandler>()
			.AddSingleton<PostKillHandler>()
			.AddSingleton<PostReportHandler>()
			.AddSingleton<PostVoteHandler>()
			.AddSingleton<PostMeetingProceedHandler>()
			.AddSingleton<PostTaskHandler>()
			.AddSingleton<PostVentHandler>()
			.AddSingleton<PostSabotageHandler>()
			.AddSingleton<PostRunTestHandler>()
			.AddSingleton<GetRecordHandler>()
			.AddSingleton<PostRecordHandler>();
		return services.BuildServiceProvider();
	}

	private static void registerEndpoints(IServiceProvider provider)
	{
		// Status & Observation
		ApiServer.Register("/debug/status/", HttpMethod.Get, provider.GetRequiredService<GetStatusHandler>());
		ApiServer.Register("/debug/players/", HttpMethod.Get, provider.GetRequiredService<GetPlayersHandler>());
		ApiServer.Register("/debug/abilities/", HttpMethod.Get, provider.GetRequiredService<GetAbilitiesHandler>());
		ApiServer.Register("/debug/meeting/", HttpMethod.Get, provider.GetRequiredService<GetMeetingHandler>());
		ApiServer.Register("/debug/tasks/", HttpMethod.Get, provider.GetRequiredService<GetTasksHandler>());
		ApiServer.Register("/debug/map/", HttpMethod.Get, provider.GetRequiredService<GetMapHandler>());
		ApiServer.Register("/debug/roles/catalog/", HttpMethod.Get, provider.GetRequiredService<GetRolesCatalogHandler>());

		// Game Flow & Dummies
		ApiServer.Register("/debug/lobby/host/", HttpMethod.Post, provider.GetRequiredService<PostHostLobbyHandler>());
		ApiServer.Register("/debug/lobby/host-online/", HttpMethod.Post, provider.GetRequiredService<PostHostOnlineLobbyHandler>());
		ApiServer.Register("/debug/lobby/join/", HttpMethod.Post, provider.GetRequiredService<PostJoinLobbyHandler>());
		ApiServer.Register("/debug/lobby/leave/", HttpMethod.Post, provider.GetRequiredService<PostLeaveLobbyHandler>());
		ApiServer.Register("/debug/game/start/", HttpMethod.Post, provider.GetRequiredService<PostStartGameHandler>());
		ApiServer.Register("/debug/game/end/", HttpMethod.Post, provider.GetRequiredService<PostEndGameHandler>());
		ApiServer.Register("/debug/game/return-lobby/", HttpMethod.Post, provider.GetRequiredService<PostReturnLobbyHandler>());
		ApiServer.Register("/debug/dummies/spawn/", HttpMethod.Post, provider.GetRequiredService<PostSpawnDummiesHandler>());

		// Role Reservation
		ApiServer.Register("/debug/roles/assign/", HttpMethod.Get, provider.GetRequiredService<GetRoleAssignHandler>());
		ApiServer.Register("/debug/roles/assign/", HttpMethod.Post, provider.GetRequiredService<PostRoleAssignHandler>());
		ApiServer.Register("/debug/roles/assign/", HttpMethod.Delete, provider.GetRequiredService<DeleteRoleAssignHandler>());

		// KeyBindings & Input Emulation
		ApiServer.Register("/debug/input/keybindings/", HttpMethod.Get, provider.GetRequiredService<GetKeyBindingsHandler>());
		ApiServer.Register("/debug/input/key/", HttpMethod.Post, provider.GetRequiredService<PostInputKeyHandler>());
		ApiServer.Register("/debug/input/move/", HttpMethod.Post, provider.GetRequiredService<PostInputMoveHandler>());
		ApiServer.Register("/debug/input/stop/", HttpMethod.Post, provider.GetRequiredService<PostInputStopHandler>());
		ApiServer.Register("/debug/input/state/", HttpMethod.Get, provider.GetRequiredService<GetInputStateHandler>());
		ApiServer.Register("/debug/input/meeting-button/", HttpMethod.Post, provider.GetRequiredService<PostInputMeetingButtonHandler>());

		// Debug Helper Actions
		ApiServer.Register("/debug/player/teleport/", HttpMethod.Post, provider.GetRequiredService<PostTeleportHandler>());
		ApiServer.Register("/debug/action/ability/", HttpMethod.Post, provider.GetRequiredService<PostAbilityHandler>());
		ApiServer.Register("/debug/action/force-kill/", HttpMethod.Post, provider.GetRequiredService<PostKillHandler>());
		ApiServer.Register("/debug/action/report/", HttpMethod.Post, provider.GetRequiredService<PostReportHandler>());
		ApiServer.Register("/debug/action/vote/", HttpMethod.Post, provider.GetRequiredService<PostVoteHandler>());
		ApiServer.Register("/debug/meeting/proceed/", HttpMethod.Post, provider.GetRequiredService<PostMeetingProceedHandler>());
		ApiServer.Register("/debug/action/task/", HttpMethod.Post, provider.GetRequiredService<PostTaskHandler>());
		ApiServer.Register("/debug/action/vent/", HttpMethod.Post, provider.GetRequiredService<PostVentHandler>());
		ApiServer.Register("/debug/action/sabotage/", HttpMethod.Post, provider.GetRequiredService<PostSabotageHandler>());
		ApiServer.Register("/debug/test/run/", HttpMethod.Post, provider.GetRequiredService<PostRunTestHandler>());

		// Screen Recording
		ApiServer.Register("/debug/record/", HttpMethod.Get, provider.GetRequiredService<GetRecordHandler>());
		ApiServer.Register("/debug/record/", HttpMethod.Post, provider.GetRequiredService<PostRecordHandler>());
	}
}
