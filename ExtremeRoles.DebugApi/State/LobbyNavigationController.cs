using BepInEx.Logging;

namespace ExtremeRoles.DebugApi.State;

#nullable enable

public sealed class LobbyNavigationController(ManualLogSource logger)
{
	private readonly ManualLogSource logger = logger;
	private readonly object gate = new();
	private MainMenuManager? mainMenuManager;
	private HostLocalGameButton? hostLocalGameButton;
	private JoinGameButton? joinLocalGameButton;
	private bool isHostRequested;
	private bool isJoinRequested;
	private string requestedJoinIp = "127.0.0.1";

	public void RegisterMainMenu(MainMenuManager manager)
	{
		lock (this.gate)
		{
			this.mainMenuManager = manager;
		}
	}

	public void RegisterHostButton(HostLocalGameButton button)
	{
		lock (this.gate)
		{
			this.hostLocalGameButton = button;
		}
	}

	public void RegisterJoinButton(JoinGameButton button)
	{
		lock (this.gate)
		{
			this.joinLocalGameButton = button;
		}
	}

	public bool ConsumeHostRequest()
	{
		lock (this.gate)
		{
			if (!this.isHostRequested)
			{
				return false;
			}
			this.isHostRequested = false;
			return true;
		}
	}

	public bool ConsumeJoinRequest(out string ip)
	{
		lock (this.gate)
		{
			if (!this.isJoinRequested)
			{
				ip = string.Empty;
				return false;
			}
			this.isJoinRequested = false;
			ip = this.requestedJoinIp;
			return true;
		}
	}

	public (bool Started, string Message) RequestHostLocalLobby()
	{
		if (LobbyBehaviour.Instance != null)
		{
			return (true, "Already in lobby");
		}

		MainMenuManager? menu;
		HostLocalGameButton? hostButton;

		lock (this.gate)
		{
			menu = this.mainMenuManager;
			hostButton = this.hostLocalGameButton;
		}

		if (hostButton != null && hostButton.isActiveAndEnabled)
		{
			this.logger.LogInfo("Triggering HostLocalGameButton.OnClick directly.");
			hostButton.OnClick();
			return (true, "Triggered HostLocalGameButton.OnClick");
		}

		if (menu == null)
		{
			this.logger.LogWarning("MainMenuManager is not available.");
			return (false, "MainMenuManager is not available");
		}

		lock (this.gate)
		{
			this.isHostRequested = true;
		}

		this.logger.LogInfo("Navigating MainMenu -> Play -> Local.");
		if (menu.playButton != null)
		{
			menu.playButton.OnClick.Invoke();
		}
		if (menu.playLocalButton != null)
		{
			menu.playLocalButton.OnClick.Invoke();
		}

		return (true, "Initiated navigation to local lobby");
	}

	public (bool Started, string Message) RequestJoinLocalLobby(string ip)
	{
		if (LobbyBehaviour.Instance != null)
		{
			return (true, "Already in lobby");
		}

		MainMenuManager? menu;
		JoinGameButton? joinButton;

		lock (this.gate)
		{
			menu = this.mainMenuManager;
			joinButton = this.joinLocalGameButton;
		}

		if (joinButton != null && joinButton.isActiveAndEnabled)
		{
			this.logger.LogInfo($"Triggering JoinGameButton.OnClick directly (ip={ip}).");
			joinButton.netAddress = ip;
			joinButton.OnClick();
			return (true, $"Triggered JoinGameButton.OnClick ({ip})");
		}

		if (menu == null)
		{
			this.logger.LogWarning("MainMenuManager is not available.");
			return (false, "MainMenuManager is not available");
		}

		lock (this.gate)
		{
			this.isJoinRequested = true;
			this.requestedJoinIp = ip;
		}

		this.logger.LogInfo($"Navigating MainMenu -> Play -> Local to join {ip}.");
		if (menu.playButton != null)
		{
			menu.playButton.OnClick.Invoke();
		}
		if (menu.playLocalButton != null)
		{
			menu.playLocalButton.OnClick.Invoke();
		}

		return (true, $"Initiated navigation to local lobby join ({ip})");
	}
}
