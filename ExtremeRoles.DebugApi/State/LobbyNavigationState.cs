namespace ExtremeRoles.DebugApi.State;

#nullable enable

internal enum PendingLobbyAction
{
	None = 0,
	Host = 1,
	Join = 2,
}

internal interface ILobbyNavigationState
{
	PendingLobbyAction PendingAction { get; }
	void RequestHost();
	void RequestJoin(string ip);
	bool ConsumeHostRequest();
	bool ConsumeJoinRequest(out string ip);
	void Clear();
}

internal sealed class LobbyNavigationState : ILobbyNavigationState
{
	private PendingLobbyAction pendingAction = PendingLobbyAction.None;
	private string requestedJoinIp = "127.0.0.1";

	public PendingLobbyAction PendingAction => this.pendingAction;

	public void RequestHost()
	{
		this.pendingAction = PendingLobbyAction.Host;
		this.requestedJoinIp = string.Empty;
	}

	public void RequestJoin(string ip)
	{
		this.pendingAction = PendingLobbyAction.Join;
		this.requestedJoinIp = ip;
	}

	public bool ConsumeHostRequest()
	{
		if (this.pendingAction != PendingLobbyAction.Host)
		{
			return false;
		}

		this.pendingAction = PendingLobbyAction.None;
		return true;
	}

	public bool ConsumeJoinRequest(out string ip)
	{
		if (this.pendingAction != PendingLobbyAction.Join)
		{
			ip = string.Empty;
			return false;
		}

		this.pendingAction = PendingLobbyAction.None;
		ip = this.requestedJoinIp;
		return true;
	}

	public void Clear()
	{
		this.pendingAction = PendingLobbyAction.None;
		this.requestedJoinIp = string.Empty;
	}
}
