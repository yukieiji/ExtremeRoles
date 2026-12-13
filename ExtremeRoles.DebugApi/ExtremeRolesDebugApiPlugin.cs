using System;
using System.Net.Http;

using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;

using ExtremeRoles.DebugApi.Handlers;
using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.DebugApi.Patches.Input;
using ExtremeRoles.DebugApi.Patches.RemoveAccount;
using ExtremeRoles.DebugApi.RoleAssignment;
using ExtremeRoles.DebugApi.State;
using ExtremeRoles.Module;

namespace ExtremeRoles.DebugApi;

#nullable enable

[BepInAutoPlugin("me.yukieiji.extremeroles.debugapi", "Extreme Roles Debug API")]
[BepInDependency(
	ExtremeRolesPlugin.Id,
	BepInDependency.DependencyFlags.HardDependency)]
[BepInProcess("Among Us.exe")]
public partial class ExtremeRolesDebugApiPlugin : BasePlugin
{
	public static ExtremeRolesDebugApiPlugin Instance { get; private set; } = null!;
	public static ConfigEntry<bool> AutoHostLobbyOnStartup { get; private set; } = null!;
	public static ConfigEntry<bool> EnableRemoveAccount { get; private set; } = null!;

	public Harmony Harmony { get; } = new Harmony(Id);
	public IServiceProvider Provider { get; }

	public ExtremeRolesDebugApiPlugin() : base()
	{
		Instance = this;
		Provider = BuildProvider(Log);
	}

	public override void Load()
	{

		AutoHostLobbyOnStartup = Config.Bind(
			"DebugApi",
			"AutoHostLobbyOnStartup",
			false,
			"Automatically navigate to local lobby on startup.");
		EnableRemoveAccount = Config.Bind(
			"DebugApi",
			"EnableRemoveAccount",
			true,
			"Bypass EOS/account login checks for local debugging.");

		if (EnableRemoveAccount.Value)
		{
			this.Harmony.PatchAll(typeof(AccountManagerCanPlayOnlinePatch).Assembly);
		}
		else
		{
			this.Harmony.PatchAll(typeof(Patches.Navigation.MainMenuManagerStartPatch));
			this.Harmony.PatchAll(typeof(Patches.Navigation.HostLocalGameButtonPatch));
			this.Harmony.PatchAll(typeof(Patches.Navigation.JoinLocalGameButtonPatch));
			this.Harmony.PatchAll(typeof(Patches.RoleAssign.RoleManagerSelectRolesPatch));
			this.Harmony.PatchAll(typeof(Patches.RoleAssign.ExtremeRoleAssignDataBuilderPatch));
			this.Harmony.PatchAll(typeof(Patches.Input.UnityInputPatch));
			this.Harmony.PatchAll(typeof(Patches.Input.RewiredPlayerPatch));
			this.Harmony.PatchAll(typeof(Patches.Input.KeyboardJoystickPatch));
		}

		RegisterEndpoints(Provider);
		Log.LogInfo("ExtremeRoles.DebugApi loaded.");
	}

	private static IServiceProvider BuildProvider(ManualLogSource logger)
	{
		var services = new ServiceCollection();
		services
			.AddSingleton(logger)
			.AddSingleton<LobbyNavigationController>()
			.AddSingleton<RoleReservationStore>()
			.AddSingleton<VirtualKeyboardState>()
			.AddSingleton<MovementEmulatorState>()
			.AddSingleton<UnityInputPatchBody>()
			.AddSingleton<RewiredPlayerPatchBody>()
			.AddSingleton<KeyboardJoystickPatchBody>()

			.AddTransient<GetStatusHandler>()
			.AddTransient<GetPlayersHandler>()
			.AddTransient<GetAbilitiesHandler>()
			.AddTransient<GetMeetingHandler>()
			.AddTransient<GetTasksHandler>()
			.AddTransient<GetRolesCatalogHandler>()
			.AddTransient<PostHostLobbyHandler>()
			.AddTransient<PostJoinLobbyHandler>()
			.AddTransient<PostStartGameHandler>()
			.AddTransient<PostEndGameHandler>()
			.AddTransient<PostReturnLobbyHandler>()
			.AddTransient<PostSpawnDummiesHandler>()
			.AddTransient<GetRoleAssignHandler>()
			.AddTransient<PostRoleAssignHandler>()
			.AddTransient<DeleteRoleAssignHandler>()
			.AddTransient<GetKeyBindingsHandler>()
			.AddTransient<PostInputKeyHandler>()
			.AddTransient<PostInputMoveHandler>()
			.AddTransient<PostInputStopHandler>()
			.AddTransient<GetInputStateHandler>()
			.AddTransient<PostInputMeetingButtonHandler>()
			.AddTransient<PostTeleportHandler>()
			.AddTransient<PostAbilityHandler>()
			.AddTransient<PostKillHandler>()
			.AddTransient<PostReportHandler>()
			.AddTransient<PostVoteHandler>()
			.AddTransient<PostMeetingProceedHandler>()
			.AddTransient<PostTaskHandler>()
			.AddTransient<PostVentHandler>()
			.AddTransient<PostSabotageHandler>();
		return services.BuildServiceProvider();
	}

	private static void RegisterEndpoints(IServiceProvider provider)
	{
		// Status & Observation
		ApiServer.Register("/debug/status/", HttpMethod.Get, provider.GetRequiredService<GetStatusHandler>());
		ApiServer.Register("/debug/players/", HttpMethod.Get, provider.GetRequiredService<GetPlayersHandler>());
		ApiServer.Register("/debug/abilities/", HttpMethod.Get, provider.GetRequiredService<GetAbilitiesHandler>());
		ApiServer.Register("/debug/meeting/", HttpMethod.Get, provider.GetRequiredService<GetMeetingHandler>());
		ApiServer.Register("/debug/tasks/", HttpMethod.Get, provider.GetRequiredService<GetTasksHandler>());
		ApiServer.Register("/debug/roles/catalog/", HttpMethod.Get, provider.GetRequiredService<GetRolesCatalogHandler>());

		// Game Flow & Dummies
		ApiServer.Register("/debug/lobby/host/", HttpMethod.Post, provider.GetRequiredService<PostHostLobbyHandler>());
		ApiServer.Register("/debug/lobby/join/", HttpMethod.Post, provider.GetRequiredService<PostJoinLobbyHandler>());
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
		ApiServer.Register("/debug/action/kill/", HttpMethod.Post, provider.GetRequiredService<PostKillHandler>());
		ApiServer.Register("/debug/action/report/", HttpMethod.Post, provider.GetRequiredService<PostReportHandler>());
		ApiServer.Register("/debug/action/vote/", HttpMethod.Post, provider.GetRequiredService<PostVoteHandler>());
		ApiServer.Register("/debug/meeting/proceed/", HttpMethod.Post, provider.GetRequiredService<PostMeetingProceedHandler>());
		ApiServer.Register("/debug/action/task/", HttpMethod.Post, provider.GetRequiredService<PostTaskHandler>());
		ApiServer.Register("/debug/action/vent/", HttpMethod.Post, provider.GetRequiredService<PostVentHandler>());
		ApiServer.Register("/debug/action/sabotage/", HttpMethod.Post, provider.GetRequiredService<PostSabotageHandler>());
	}
}
