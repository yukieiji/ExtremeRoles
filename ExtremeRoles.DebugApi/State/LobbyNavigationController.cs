namespace ExtremeRoles.DebugApi.State;

#nullable enable

internal interface ILobbyNavigationController
{
	void RegisterMainMenu(MainMenuManager manager);
	void RegisterHostButton(HostLocalGameButton button);
	void RegisterJoinButton(JoinGameButton button);
	bool ConsumeHostRequest();
	bool ConsumeJoinRequest(out string ip);
	(bool Started, string Message) RequestHostLocalLobby();
	(bool Started, string Message) RequestJoinLocalLobby(string ip);
}

internal sealed class LobbyNavigationController(
	ILobbyNavigationState state,
	IDebugApiLogger logger) : ILobbyNavigationController
{
	private readonly ILobbyNavigationState state = state;
	private readonly IDebugApiLogger logger = logger;
	private MainMenuManager? mainMenuManager;
	private HostLocalGameButton? hostLocalGameButton;
	private JoinGameButton? joinLocalGameButton;

	public void RegisterMainMenu(MainMenuManager manager)
	{
		this.mainMenuManager = manager;
	}

	public void RegisterHostButton(HostLocalGameButton button)
	{
		this.hostLocalGameButton = button;
	}

	public void RegisterJoinButton(JoinGameButton button)
	{
		this.joinLocalGameButton = button;
	}

	public bool ConsumeHostRequest() => this.state.ConsumeHostRequest();

	public bool ConsumeJoinRequest(out string ip) => this.state.ConsumeJoinRequest(out ip);

	public (bool Started, string Message) RequestHostLocalLobby()
	{
		if (LobbyBehaviour.Instance != null)
		{
			return (true, "Already in lobby");
		}

		if (ShipStatus.Instance != null)
		{
			return (false, "Cannot navigate to lobby while in game.");
		}

		if (this.hostLocalGameButton != null && this.hostLocalGameButton.isActiveAndEnabled)
		{
			this.state.Clear();
			this.logger.LogInfo("Triggering HostLocalGameButton.OnClick directly.");
			this.hostLocalGameButton.OnClick();
			return (true, "Triggered HostLocalGameButton.OnClick");
		}

		if (this.mainMenuManager == null)
		{
			this.logger.LogWarning("MainMenuManager is not available.");
			return (false, "MainMenuManager is not available");
		}

		this.state.RequestHost();
		this.logger.LogInfo("Navigating MainMenu -> Play -> Local.");
		this.navigateToLocalMenu(this.mainMenuManager);

		return (true, "Initiated navigation to local lobby");
	}

	public (bool Started, string Message) RequestJoinLocalLobby(string ip)
	{
		if (LobbyBehaviour.Instance != null)
		{
			return (true, "Already in lobby");
		}

		if (ShipStatus.Instance != null)
		{
			return (false, "Cannot navigate to lobby while in game.");
		}

		if (this.joinLocalGameButton != null && this.joinLocalGameButton.isActiveAndEnabled)
		{
			this.state.Clear();
			this.logger.LogInfo($"Triggering JoinGameButton.OnClick directly (ip={ip}).");
			this.joinLocalGameButton.netAddress = ip;
			this.joinLocalGameButton.OnClick();
			return (true, $"Triggered JoinGameButton.OnClick ({ip})");
		}

		if (this.mainMenuManager == null)
		{
			this.logger.LogWarning("MainMenuManager is not available.");
			return (false, "MainMenuManager is not available");
		}

		this.state.RequestJoin(ip);
		this.logger.LogInfo($"Navigating MainMenu -> Play -> Local to join {ip}.");
		this.navigateToLocalMenu(this.mainMenuManager);

		return (true, $"Initiated navigation to local lobby join ({ip})");
	}

	private void navigateToLocalMenu(MainMenuManager menu)
	{
		if (menu.playButton != null)
		{
			menu.playButton.OnClick.Invoke();
		}

		if (menu.playLocalButton != null)
		{
			menu.playLocalButton.OnClick.Invoke();
		}
	}
}
