using BepInEx.Logging;

namespace ExtremeRoles.DebugApi.State;

#nullable enable

public sealed class LobbyNavigationController(ManualLogSource logger)
{
	private readonly ManualLogSource logger = logger;
	private readonly object gate = new();
	private MainMenuManager? mainMenuManager;
	private HostLocalGameButton? hostLocalGameButton;
	private bool isHostRequested;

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
}
