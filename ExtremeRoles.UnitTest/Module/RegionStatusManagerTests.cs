using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Xunit;

using ExtremeRoles.Extension.Manager;
using ExtremeRoles.Module;

namespace ExtremeRoles.UnitTest.Module;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class RegionStatusManagerTests : IDisposable
{
	private sealed class MockHttpMessageHandler(
		Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) : HttpMessageHandler
	{
		private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler = handler;

		protected override Task<HttpResponseMessage> SendAsync(
			HttpRequestMessage request,
			CancellationToken cancellationToken)
			=> this.handler(request, cancellationToken);
	}

	private readonly RegionStatusManager manager;
	private readonly List<HttpClient> createdClients = new();

	public RegionStatusManagerTests()
	{
		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupConstantsHelpers();
		MockSetupHelper.SetupLogger();

		var plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
		MockSetupHelper.SetupMockHttps(plugin);

		this.manager = new RegionStatusManager();
	}

	public void Dispose()
	{
		this.manager.Clear();
		foreach (HttpClient client in this.createdClients)
		{
			client.Dispose();
		}
		this.createdClients.Clear();
	}

	private void setMockHttpClient(
		Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
	{
		var customClient = new HttpClient(new MockHttpMessageHandler(handler));
		this.createdClients.Add(customClient);
		MockSetupHelper.SetupMockHttps(ExtremeRolesPlugin.Instance, customClient);
	}

	[Fact]
	public void RegionStatus_IsUpdate_ReturnsTrue_WhenOneHourElapsed()
	{
		// Arrange
		var pastTime = DateTime.UtcNow.AddHours(-1);
		var status = new RegionStatus(RegionStatusEnum.Ok, pastTime);

		// Act
		bool result = status.IsUpdate();

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void RegionStatus_IsUpdate_ReturnsTrue_WhenOlderThan24Hours()
	{
		// Arrange
		var pastTime = DateTime.UtcNow.AddHours(-25);
		var status = new RegionStatus(RegionStatusEnum.Ok, pastTime);

		// Act
		bool result = status.IsUpdate();

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void RegionStatus_IsUpdate_ReturnsFalse_WhenWithinOneHour()
	{
		// Arrange
		var recentTime = DateTime.UtcNow.AddMinutes(-59);
		var status = new RegionStatus(RegionStatusEnum.Ok, recentTime);

		// Act
		bool result = status.IsUpdate();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void TryGetStatus_ReturnsFalse_WhenNotRegistered()
	{
		// Arrange & Act
		bool found = this.manager.TryGetStatus("Unknown", out RegionStatusEnum status);

		// Assert
		Assert.False(found);
		Assert.Equal(RegionStatusEnum.None, status);
	}

	[Fact]
	public async Task UpdateTargetsAsync_SetsOkStatus_WhenResponseIsValid()
	{
		// Arrange
		string json = "{\"status\":\"Ok\",\"version\":\"1.0\",\"post_info\":{\"version\":1,\"at\":\"2025-01-01T00:00:00Z\"}}";
		setMockHttpClient((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
		{
			Content = new StringContent(json, Encoding.UTF8, "application/json")
		}));
		var targets = new[]
		{
			new RegionStatusTarget(IRegionInfoExtension.ExROfficialServerTokyoManinName, "168.138.196.31:22023")
		};

		// Act
		await this.manager.UpdateTargetsAsync(targets, 100);

		// Assert
		bool found = this.manager.TryGetStatus(IRegionInfoExtension.ExROfficialServerTokyoManinName, out RegionStatusEnum status);
		Assert.True(found);
		Assert.Equal(RegionStatusEnum.Ok, status);
	}

	[Fact]
	public async Task UpdateTargetsAsync_SetsNoneStatus_WhenResponseJsonIsInvalid()
	{
		// Arrange
		setMockHttpClient((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
		{
			Content = new StringContent("Invalid JSON", Encoding.UTF8, "application/json")
		}));
		var targets = new[]
		{
			new RegionStatusTarget(IRegionInfoExtension.ExROfficialServerTokyoManinName, "168.138.196.31:22023")
		};

		// Act
		await this.manager.UpdateTargetsAsync(targets, 100);

		// Assert
		bool found = this.manager.TryGetStatus(IRegionInfoExtension.ExROfficialServerTokyoManinName, out RegionStatusEnum status);
		Assert.True(found);
		Assert.Equal(RegionStatusEnum.None, status);
	}

	[Fact]
	public async Task UpdateTargetsAsync_SetsNoneStatus_WhenStatusIsUndefinedNumericValue()
	{
		// Arrange
		string json = "{\"status\":\"999\",\"version\":\"1.0\",\"post_info\":{\"version\":1,\"at\":\"2025-01-01T00:00:00Z\"}}";
		setMockHttpClient((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
		{
			Content = new StringContent(json, Encoding.UTF8, "application/json")
		}));
		var targets = new[]
		{
			new RegionStatusTarget(IRegionInfoExtension.ExROfficialServerTokyoManinName, "168.138.196.31:22023")
		};

		// Act
		await this.manager.UpdateTargetsAsync(targets, 100);

		// Assert
		bool found = this.manager.TryGetStatus(IRegionInfoExtension.ExROfficialServerTokyoManinName, out RegionStatusEnum status);
		Assert.True(found);
		Assert.Equal(RegionStatusEnum.None, status);
	}

	[Fact]
	public async Task UpdateTargetsAsync_SetsNgStatus_WhenHttpReturnsServerError()
	{
		// Arrange
		setMockHttpClient((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)
		{
			Content = new StringContent("Server Error", Encoding.UTF8, "text/plain")
		}));
		var targets = new[]
		{
			new RegionStatusTarget(IRegionInfoExtension.ExROfficialServerTokyoManinName, "168.138.196.31:22023")
		};

		// Act
		await this.manager.UpdateTargetsAsync(targets, 100);

		// Assert
		bool found = this.manager.TryGetStatus(IRegionInfoExtension.ExROfficialServerTokyoManinName, out RegionStatusEnum status);
		Assert.True(found);
		Assert.Equal(RegionStatusEnum.Ng, status);
	}

	[Fact]
	public async Task UpdateTargetsAsync_SetsNgStatus_WhenHttpThrowsException()
	{
		// Arrange
		setMockHttpClient((_, _) => Task.FromException<HttpResponseMessage>(new HttpRequestException("Network error")));
		var targets = new[]
		{
			new RegionStatusTarget(IRegionInfoExtension.ExROfficialServerTokyoManinName, "168.138.196.31:22023")
		};

		// Act
		await this.manager.UpdateTargetsAsync(targets, 100);

		// Assert
		bool found = this.manager.TryGetStatus(IRegionInfoExtension.ExROfficialServerTokyoManinName, out RegionStatusEnum status);
		Assert.True(found);
		Assert.Equal(RegionStatusEnum.Ng, status);
	}

	[Fact]
	public async Task UpdateTargetsAsync_SetsNgStatus_WhenRequestTimesOutOrCancels()
	{
		// Arrange
		setMockHttpClient((_, _) => Task.FromException<HttpResponseMessage>(new OperationCanceledException("Timeout")));
		var targets = new[]
		{
			new RegionStatusTarget(IRegionInfoExtension.ExROfficialServerTokyoManinName, "168.138.196.31:22023")
		};

		// Act
		await this.manager.UpdateTargetsAsync(targets, 100);

		// Assert
		bool found = this.manager.TryGetStatus(IRegionInfoExtension.ExROfficialServerTokyoManinName, out RegionStatusEnum status);
		Assert.True(found);
		Assert.Equal(RegionStatusEnum.Ng, status);
	}

	[Fact]
	public async Task UpdateTargetsAsync_SkipsFetch_WhenStatusIsWithinOneHour()
	{
		// Arrange
		int callCount = 0;
		string json = "{\"status\":\"Ok\",\"version\":\"1.0\",\"post_info\":{\"version\":1,\"at\":\"2025-01-01T00:00:00Z\"}}";
		setMockHttpClient((_, _) =>
		{
			Interlocked.Increment(ref callCount);
			return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new StringContent(json, Encoding.UTF8, "application/json")
			});
		});
		var targets = new[]
		{
			new RegionStatusTarget(IRegionInfoExtension.ExROfficialServerTokyoManinName, "168.138.196.31:22023")
		};
		await this.manager.UpdateTargetsAsync(targets, 100);

		// Act
		await this.manager.UpdateTargetsAsync(targets, 100);

		// Assert
		Assert.Equal(1, callCount);
	}

	[Fact]
	public async Task UpdateTargetsAsync_DoesNotDuplicateConcurrentFetch()
	{
		// Arrange
		int callCount = 0;
		var started = new TaskCompletionSource<bool>();
		var release = new TaskCompletionSource<bool>();
		string json = "{\"status\":\"Ok\",\"version\":\"1.0\",\"post_info\":{\"version\":1,\"at\":\"2025-01-01T00:00:00Z\"}}";
		setMockHttpClient(async (_, _) =>
		{
			Interlocked.Increment(ref callCount);
			started.TrySetResult(true);
			await release.Task;
			return new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new StringContent(json, Encoding.UTF8, "application/json")
			};
		});
		var targets = new[]
		{
			new RegionStatusTarget(IRegionInfoExtension.ExROfficialServerTokyoManinName, "168.138.196.31:22023")
		};

		// Act
		Task firstTask = this.manager.UpdateTargetsAsync(targets, 100);
		await started.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
		Task secondTask = this.manager.UpdateTargetsAsync(targets, 100);
		release.TrySetResult(true);
		await Task.WhenAll(firstTask, secondTask);

		// Assert
		bool found = this.manager.TryGetStatus(IRegionInfoExtension.ExROfficialServerTokyoManinName, out RegionStatusEnum status);
		Assert.Equal(1, callCount);
		Assert.True(found);
		Assert.Equal(RegionStatusEnum.Ok, status);
	}

	[Fact]
	public async Task Remove_CancelsInFlightFetch_AndPreventsStaleStatusWrite()
	{
		// Arrange
		var started = new TaskCompletionSource<bool>();
		var release = new TaskCompletionSource<bool>();
		string json = "{\"status\":\"Ok\",\"version\":\"1.0\",\"post_info\":{\"version\":1,\"at\":\"2025-01-01T00:00:00Z\"}}";
		setMockHttpClient(async (_, _) =>
		{
			started.TrySetResult(true);
			await release.Task;
			return new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new StringContent(json, Encoding.UTF8, "application/json")
			};
		});
		var targets = new[]
		{
			new RegionStatusTarget(IRegionInfoExtension.FullCustomServerName, "127.0.0.1:22023")
		};
		Task inFlight = this.manager.UpdateTargetsAsync(targets, 100);
		await started.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

		// Act
		this.manager.Remove(IRegionInfoExtension.FullCustomServerName);
		release.TrySetResult(true);
		await inFlight;

		// Assert
		bool found = this.manager.TryGetStatus(IRegionInfoExtension.FullCustomServerName, out _);
		Assert.False(found);
	}
}
