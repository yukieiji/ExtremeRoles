using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;

using BepInEx.Unity.IL2CPP.Utils.Collections;
using Microsoft.Extensions.DependencyInjection;

using ExtremeRoles.Test;
using ExtremeRoles.Test.Lobby;
using ExtremeRoles.Test.Lobby.Asset;

namespace ExtremeRoles.DebugApi.State;

#nullable enable

internal enum DebugTestMode
{
	Asset,
	Lobby,
	All,
	Performance,
	Translations,
}

internal readonly record struct DebugTestRequest(DebugTestMode Mode, string? Filter);

internal interface ITestRunnerController
{
	bool TryParseMode(string? rawMode, out DebugTestMode mode, out string error);
	bool TryEnqueue(DebugTestMode mode, string? filter, out string error);
	void Tick();
}

internal sealed class TestRunnerController(IDebugApiLogger logger) : ITestRunnerController
{
	private readonly IDebugApiLogger logger = logger;
	private readonly ConcurrentQueue<DebugTestRequest> pending = new();

	public bool TryParseMode(string? rawMode, out DebugTestMode mode, out string error)
	{
		error = string.Empty;
		if (string.IsNullOrWhiteSpace(rawMode))
		{
			mode = DebugTestMode.Asset;
			return true;
		}

		string normalized = rawMode.Trim().ToLowerInvariant();
		switch (normalized)
		{
			case "asset":
				mode = DebugTestMode.Asset;
				return true;
			case "lobby":
				mode = DebugTestMode.Lobby;
				return true;
			case "all":
				mode = DebugTestMode.All;
				return true;
			case "performance":
				mode = DebugTestMode.Performance;
				return true;
			case "translations":
				mode = DebugTestMode.Translations;
				return true;
			default:
				mode = DebugTestMode.Asset;
				error = $"Unsupported test mode: {rawMode}. Expected: asset, lobby, all, performance, translations.";
				return false;
		}
	}

	public bool TryEnqueue(DebugTestMode mode, string? filter, out string error)
	{
		error = string.Empty;
		if (ExtremeRolesTestPlugin.Instance is null)
		{
			error = "ExtremeRoles.Test is not initialized.";
			return false;
		}

		this.pending.Enqueue(new DebugTestRequest(mode, filter));
		return true;
	}

	public void Tick()
	{
		while (this.pending.TryDequeue(out DebugTestRequest request))
		{
			executeRequest(request);
		}
	}

	private void executeRequest(DebugTestRequest request)
	{
		if (ExtremeRolesTestPlugin.Instance is null)
		{
			this.logger.LogWarning("ExtremeRolesTestPlugin.Instance is null.");
			return;
		}

		try
		{
			switch (request.Mode)
			{
				case DebugTestMode.Asset:
					startLobbyRunners(true, request.Filter);
					break;
				case DebugTestMode.Lobby:
					startLobbyRunners(false, request.Filter);
					break;
				case DebugTestMode.All:
					ExtremeRolesTestPluginBehaviour.Start();
					break;
				case DebugTestMode.Performance:
					ExtremeRolesTestPluginBehaviour.StartPerformanceTests();
					break;
				case DebugTestMode.Translations:
					TranslationChecker.Check();
					break;
			}
		}
		catch (Exception ex)
		{
			this.logger.LogWarning($"Failed to execute test mode {request.Mode}: {ex}");
		}
	}

	private void startLobbyRunners(bool assetOnly, string? filter)
	{
		IServiceProvider provider = ExtremeRolesTestPlugin.Instance.Provider;
		var targetRunners = new List<ILobbyTestRunner>();

		foreach (ILobbyTestRunner runner in provider.GetServices<ILobbyTestRunner>())
		{
			if (assetOnly && runner is not AssetLoadRunner)
			{
				continue;
			}

			if (!string.IsNullOrWhiteSpace(filter) &&
				!runner.GetType().Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}

			targetRunners.Add(runner);
		}

		ExtremeRolesTestPluginBehaviour behaviour = ExtremeRolesTestPluginBehaviour.Instance;
		behaviour.StartCoroutine(coRunLobbyRunners(targetRunners, assetOnly, filter).WrapToIl2Cpp());
	}

	private IEnumerator coRunLobbyRunners(IReadOnlyList<ILobbyTestRunner> runners, bool assetOnly, string? filter)
	{
		string label = assetOnly ? "ASSET LOAD TEST" : "LOBBY TEST";
		this.logger.LogInfo($"------- START {label} (count={runners.Count}, filter={filter ?? "none"}) ------");

		foreach (ILobbyTestRunner runner in runners)
		{
			yield return runner.Run();
			yield return null;
		}

		this.logger.LogInfo($"------- END {label} ------");
	}
}
