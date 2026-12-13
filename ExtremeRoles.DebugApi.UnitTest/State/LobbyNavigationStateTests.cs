using ExtremeRoles.DebugApi.State;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.State;

public sealed class LobbyNavigationStateTests
{
	[Fact]
	public void RequestHost_AfterRequestJoin_ClearsJoinRequest()
	{
		// Arrange
		var state = new LobbyNavigationState();
		state.RequestJoin("192.168.1.10");

		// Act
		state.RequestHost();
		bool joinConsumed = state.ConsumeJoinRequest(out string ip);
		bool hostConsumed = state.ConsumeHostRequest();

		// Assert
		Assert.False(joinConsumed);
		Assert.Equal(string.Empty, ip);
		Assert.True(hostConsumed);
	}

	[Fact]
	public void RequestJoin_AfterRequestHost_ClearsHostRequestAndStoresIp()
	{
		// Arrange
		var state = new LobbyNavigationState();
		state.RequestHost();

		// Act
		state.RequestJoin("10.0.0.5");
		bool hostConsumed = state.ConsumeHostRequest();
		bool joinConsumed = state.ConsumeJoinRequest(out string ip);

		// Assert
		Assert.False(hostConsumed);
		Assert.True(joinConsumed);
		Assert.Equal("10.0.0.5", ip);
	}

	[Fact]
	public void Clear_ResetsPendingAction()
	{
		// Arrange
		var state = new LobbyNavigationState();
		state.RequestHost();

		// Act
		state.Clear();
		PendingLobbyAction pending = state.PendingAction;

		// Assert
		Assert.Equal(PendingLobbyAction.None, pending);
	}

	[Fact]
	public void ConsumeHostRequest_WhenNotRequested_ReturnsFalse()
	{
		// Arrange
		var state = new LobbyNavigationState();

		// Act
		bool consumed = state.ConsumeHostRequest();

		// Assert
		Assert.False(consumed);
	}

	[Fact]
	public void ConsumeJoinRequest_WhenNotRequested_ReturnsFalse()
	{
		// Arrange
		var state = new LobbyNavigationState();

		// Act
		bool consumed = state.ConsumeJoinRequest(out string ip);

		// Assert
		Assert.False(consumed);
		Assert.Equal(string.Empty, ip);
	}
}
