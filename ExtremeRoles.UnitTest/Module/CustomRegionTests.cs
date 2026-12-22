using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

using ExtremeRoles.Extension.Manager;
using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption;

namespace ExtremeRoles.UnitTest.Module;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class CustomRegionTests : IDisposable
{
	private sealed class MockHttpMessageHandler(
		Func<HttpRequestMessage, HttpResponseMessage> handler) : HttpMessageHandler
	{
		private readonly Func<HttpRequestMessage, HttpResponseMessage> handler = handler;

		protected override Task<HttpResponseMessage> SendAsync(
			HttpRequestMessage request,
			CancellationToken cancellationToken)
			=> Task.FromResult(this.handler(request));
	}

	private readonly List<IRegionInfo> availableRegions = new();
	private readonly List<HttpClient> createdClients = new();
	private Mock<ICustomRegionProvider> mockProvider = null!;
	private Mock<ServerManager> mockServerManager = null!;

	public CustomRegionTests()
	{
		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupConstantsHelpers();
		MockSetupHelper.SetupLogger();

		var plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
		MockSetupHelper.SetupMockConfig(plugin);
		MockSetupHelper.SetupMockHttps(plugin);

		if (ClientOption.Instance == null)
		{
			ClientOption.Create();
		}

		resetCustomRegionCache();
		setupCustomRegionProviderMock();
		setupServerManagerMock();
	}

	public void Dispose()
	{
		resetCustomRegionCache();
		foreach (HttpClient client in this.createdClients)
		{
			client.Dispose();
		}
		this.createdClients.Clear();
	}

	private static void resetCustomRegionCache()
	{
		var field = typeof(CustomRegion).GetField("curCustomRegion", BindingFlags.NonPublic | BindingFlags.Static);
		if (field?.GetValue(null) is System.Collections.IDictionary dict)
		{
			dict.Clear();
		}

		var statusField = typeof(CustomRegion).GetField("statusMng", BindingFlags.NonPublic | BindingFlags.Static);
		if (statusField?.GetValue(null) is RegionStatusManager statusMng)
		{
			statusMng.Clear();
		}
	}

	private void setupCustomRegionProviderMock()
	{
		this.mockProvider = new Mock<ICustomRegionProvider>();
		this.mockProvider.Setup(p => p.Provide()).Returns(() =>
		{
			var mockTokyoRegion = new Mock<IRegionInfo>(IntPtr.Zero);
			mockTokyoRegion.SetupGet(r => r.Name).Returns(IRegionInfoExtension.ExROfficialServerTokyoManinName);
			mockTokyoRegion.SetupGet(r => r.TranslateName).Returns(StringNames.NoTranslation);

			var mockTokyoServer = new Mock<ServerInfo>(IntPtr.Zero);
			mockTokyoServer.SetupGet(s => s.Name).Returns(IRegionInfoExtension.ExROfficialServerTokyoManinName);
			mockTokyoServer.SetupGet(s => s.Ip).Returns("168.138.196.31");
			mockTokyoServer.SetupGet(s => s.Port).Returns((ushort)22023);
			mockTokyoServer.SetupGet(s => s.UseDtls).Returns(false);

			mockTokyoRegion.SetupGet(r => r.Servers).Returns(new Il2CppReferenceArray<ServerInfo>([mockTokyoServer.Object]));

			var mockCustomRegion = new Mock<IRegionInfo>(IntPtr.Zero);
			mockCustomRegion.SetupGet(r => r.Name).Returns(IRegionInfoExtension.FullCustomServerName);
			mockCustomRegion.SetupGet(r => r.TranslateName).Returns(StringNames.NoTranslation);

			var mockCustomServer = new Mock<ServerInfo>(IntPtr.Zero);
			mockCustomServer.SetupGet(s => s.Name).Returns(IRegionInfoExtension.FullCustomServerName);
			mockCustomServer.SetupGet(s => s.Ip).Returns(ClientOption.Instance?.Ip?.Value ?? "127.0.0.1");
			mockCustomServer.SetupGet(s => s.Port).Returns(ClientOption.Instance?.Port?.Value ?? (ushort)22023);
			mockCustomServer.SetupGet(s => s.UseDtls).Returns(false);

			mockCustomRegion.SetupGet(r => r.Servers).Returns(new Il2CppReferenceArray<ServerInfo>([mockCustomServer.Object]));

			return new List<IRegionInfo> { mockTokyoRegion.Object, mockCustomRegion.Object };
		});

		var services = new ServiceCollection();
		services.AddSingleton<ICustomRegionProvider>(this.mockProvider.Object);
		var serviceProvider = services.BuildServiceProvider();

		var backingField = typeof(ExtremeRolesPlugin).GetField("<Provider>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);
		backingField?.SetValue(ExtremeRolesPlugin.Instance, serviceProvider);
	}

	private void setupServerManagerMock()
	{
		this.availableRegions.Clear();
		this.mockServerManager = MockSetupHelper.SetupDestroyableSingletonMock<ServerManager>();

		this.mockServerManager.SetupGet(m => m.AvailableRegions)
			.Returns(() => new Il2CppReferenceArray<IRegionInfo>(this.availableRegions.ToArray()));

		this.mockServerManager.SetupSet(m => m.AvailableRegions = It.IsAny<Il2CppReferenceArray<IRegionInfo>>())
			.Callback<Il2CppReferenceArray<IRegionInfo>>(arr =>
			{
				this.availableRegions.Clear();
				if (arr != null)
				{
					foreach (var item in arr)
					{
						this.availableRegions.Add(item);
					}
				}
			});

		this.mockServerManager.Setup(m => m.AddOrUpdateRegion(It.IsAny<IRegionInfo>()))
			.Callback<IRegionInfo>(r =>
			{
				int existingIndex = this.availableRegions.FindIndex(x => x.Name == r.Name);
				if (existingIndex >= 0)
				{
					this.availableRegions[existingIndex] = r;
				}
				else
				{
					this.availableRegions.Add(r);
				}
			});
	}

	private void setMockHttpClient(Func<HttpRequestMessage, HttpResponseMessage> handler)
	{
		var customClient = new HttpClient(new MockHttpMessageHandler(handler));
		this.createdClients.Add(customClient);
		MockSetupHelper.SetupMockHttps(ExtremeRolesPlugin.Instance, customClient);
	}

	[Fact]
	public void CustomRegion_TryGetStatus_UnregisteredRegion_ReturnsFalse()
	{
		// Arrange & Act
		bool result = CustomRegion.TryGetStatus("NonExistentRegion", out RegionStatusEnum status);

		// Assert
		Assert.False(result);
		Assert.Equal(RegionStatusEnum.None, status);
	}

	[Fact]
	public void CustomRegion_Add_RegistersRegionsWithoutHttpCall()
	{
		// Arrange
		int httpCallCount = 0;
		setMockHttpClient(_ =>
		{
			Interlocked.Increment(ref httpCallCount);
			return new HttpResponseMessage(HttpStatusCode.OK);
		});

		// Act
		CustomRegion.Add();

		// Assert
		IRegionInfo? editable = CustomRegion.EditableServer;
		Assert.Equal(0, httpCallCount);
		Assert.NotNull(editable);
		Assert.Equal(IRegionInfoExtension.FullCustomServerName, editable.Name);
	}

	[Fact]
	public void CustomRegion_EnsureAdded_DoesNotReAddWhenAlreadyRegistered()
	{
		// Arrange
		CustomRegion.Add();

		// Act
		CustomRegion.EnsureAdded();

		// Assert
		this.mockProvider.Verify(p => p.Provide(), Times.Once);
		this.mockServerManager.Verify(m => m.AddOrUpdateRegion(It.IsAny<IRegionInfo>()), Times.Exactly(2));
	}

	[Fact]
	public void CustomRegion_EnsureAdded_ReAddsWhenMissingFromAvailableRegions()
	{
		// Arrange
		CustomRegion.Add();
		this.availableRegions.Clear();

		// Act
		CustomRegion.EnsureAdded();

		// Assert
		this.mockProvider.Verify(p => p.Provide(), Times.Exactly(2));
		Assert.Equal(2, this.availableRegions.Count);
	}

	[Fact]
	public void CustomRegion_ReSelect_UpdatesServerManagerCurrentRegion()
	{
		// Arrange
		CustomRegion.Add();

		var localServerManager = new Mock<ServerManager>(IntPtr.Zero);
		GC.SuppressFinalize(localServerManager.Object);

		var mockRegion = new Mock<IRegionInfo>(IntPtr.Zero);
		mockRegion.SetupGet(r => r.Name).Returns(IRegionInfoExtension.ExROfficialServerTokyoManinName);

		localServerManager.SetupGet(m => m.CurrentRegion).Returns(mockRegion.Object);
		IRegionInfo? updatedRegion = null;
		localServerManager.SetupSet(m => m.CurrentRegion = It.IsAny<IRegionInfo>())
			.Callback<IRegionInfo>(r =>
			{
				updatedRegion = r;
			});

		// Act
		CustomRegion.ReSelect(localServerManager.Object);

		// Assert
		Assert.NotNull(updatedRegion);
		Assert.Equal(IRegionInfoExtension.ExROfficialServerTokyoManinName, updatedRegion.Name);
	}

	[Fact]
	public void CustomRegion_UpdateEditorableRegion_FiltersAndReAddsRegions()
	{
		// Arrange
		var mockOtherRegion = new Mock<IRegionInfo>(IntPtr.Zero);
		mockOtherRegion.SetupGet(r => r.Name).Returns("OtherServer");
		ServerManager.Instance.AddOrUpdateRegion(mockOtherRegion.Object);

		// Act
		CustomRegion.UpdateEditorableRegion();

		// Assert
		var regions = ServerManager.Instance.AvailableRegions;
		Assert.Contains(regions, r => r.Name == "OtherServer");
		Assert.Contains(regions, r => r.Name == IRegionInfoExtension.ExROfficialServerTokyoManinName);
		Assert.Contains(regions, r => r.Name == IRegionInfoExtension.FullCustomServerName);
	}
}
