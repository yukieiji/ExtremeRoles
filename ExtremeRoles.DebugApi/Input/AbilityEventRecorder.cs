using System;
using System.Collections.Generic;

namespace ExtremeRoles.DebugApi.Input;

#nullable enable

internal readonly record struct AbilityClickEventDto(
	string ButtonText,
	string Result,
	string PreviousState,
	string NewState,
	int FrameCount,
	DateTimeOffset TimestampUtc);

internal readonly record struct AbilityStateChangeDto(
	string ButtonText,
	string PreviousState,
	string NewState,
	int FrameCount,
	DateTimeOffset TimestampUtc);

internal interface IAbilityEventRecorder
{
	void BeginClick(int buttonKey, string buttonText, string previousState, bool isLocked, bool isUse);
	void RecordStateChange(int buttonKey, string buttonText, string previousState, string newState, int frameCount, DateTimeOffset timestampUtc);
	void EndClick(int buttonKey, string newState, int frameCount, DateTimeOffset timestampUtc);
	AbilityClickEventDto? GetLatestClick(int buttonKey);
	AbilityStateChangeDto? GetLatestStateChange(int buttonKey);
}

internal sealed class AbilityEventRecorder : IAbilityEventRecorder
{
	private sealed class PendingClick
	{
		public string ButtonText { get; }
		public string PreviousState { get; }
		public bool IsLocked { get; }
		public bool IsUse { get; }
		public bool StatusChanged { get; set; }

		public PendingClick(string buttonText, string previousState, bool isLocked, bool isUse)
		{
			this.ButtonText = buttonText;
			this.PreviousState = previousState;
			this.IsLocked = isLocked;
			this.IsUse = isUse;
		}
	}

	private readonly object gate = new();
	private readonly Dictionary<int, PendingClick> pendingClicks = [];
	private readonly Dictionary<int, AbilityClickEventDto> latestClicks = [];
	private readonly Dictionary<int, AbilityStateChangeDto> latestStateChanges = [];

	public void BeginClick(
		int buttonKey,
		string buttonText,
		string previousState,
		bool isLocked,
		bool isUse)
	{
		lock (this.gate)
		{
			this.pendingClicks[buttonKey] = new PendingClick(buttonText, previousState, isLocked, isUse);
		}
	}

	public void RecordStateChange(
		int buttonKey,
		string buttonText,
		string previousState,
		string newState,
		int frameCount,
		DateTimeOffset timestampUtc)
	{
		lock (this.gate)
		{
			this.latestStateChanges[buttonKey] = new AbilityStateChangeDto(
				buttonText,
				previousState,
				newState,
				frameCount,
				timestampUtc);

			if (this.pendingClicks.TryGetValue(buttonKey, out PendingClick? pending))
			{
				pending.StatusChanged = true;
			}
		}
	}

	public void EndClick(
		int buttonKey,
		string newState,
		int frameCount,
		DateTimeOffset timestampUtc)
	{
		lock (this.gate)
		{
			if (!this.pendingClicks.Remove(buttonKey, out PendingClick? pending))
			{
				return;
			}

			string result = resolveClickResult(pending);
			this.latestClicks[buttonKey] = new AbilityClickEventDto(
				pending.ButtonText,
				result,
				pending.PreviousState,
				newState,
				frameCount,
				timestampUtc);
		}
	}

	public AbilityClickEventDto? GetLatestClick(int buttonKey)
	{
		lock (this.gate)
		{
			if (this.latestClicks.TryGetValue(buttonKey, out AbilityClickEventDto click))
			{
				return click;
			}

			return null;
		}
	}

	public AbilityStateChangeDto? GetLatestStateChange(int buttonKey)
	{
		lock (this.gate)
		{
			if (this.latestStateChanges.TryGetValue(buttonKey, out AbilityStateChangeDto stateChange))
			{
				return stateChange;
			}

			return null;
		}
	}

	private static string resolveClickResult(PendingClick pending)
	{
		if (pending.IsLocked)
		{
			return "Locked";
		}

		if (!pending.IsUse)
		{
			return "IsUseFalse";
		}

		if (pending.StatusChanged)
		{
			return "Succeeded";
		}

		return "TryUseAbilityFalse";
	}
}
