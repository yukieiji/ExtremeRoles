using System;
using System.Collections.Generic;

namespace ExtremeRoles.DebugApi.Input;

#nullable enable

public enum VirtualKeyMode
{
	Tap = 0,
	Hold = 1,
}

public sealed class VirtualKeyboardState
{
	private sealed class Entry
	{
		public bool DownThisFrame;
		public bool Held;
		public bool UpThisFrame;
		public bool PendingTapRelease;
		public float? RemainingSeconds;
	}

	private readonly object gate = new();
	private readonly Dictionary<int, Entry> keys = new();
	private readonly Dictionary<int, Entry> actions = new();

	public void PressKey(int keyCode, VirtualKeyMode mode, float? durationSeconds)
	{
		lock (this.gate)
		{
			ApplyPress(this.keys, keyCode, mode, durationSeconds);
		}
	}

	public void ReleaseKey(int keyCode)
	{
		lock (this.gate)
		{
			ApplyRelease(this.keys, keyCode);
		}
	}

	public void PressAction(int actionId, VirtualKeyMode mode, float? durationSeconds)
	{
		lock (this.gate)
		{
			ApplyPress(this.actions, actionId, mode, durationSeconds);
		}
	}

	public void ReleaseAction(int actionId)
	{
		lock (this.gate)
		{
			ApplyRelease(this.actions, actionId);
		}
	}

	public void ClearAll()
	{
		lock (this.gate)
		{
			this.keys.Clear();
			this.actions.Clear();
		}
	}

	public void Tick(float deltaTime)
	{
		float dt = MathF.Max(0.0f, deltaTime);
		lock (this.gate)
		{
			TickMap(this.keys, dt);
			TickMap(this.actions, dt);
		}
	}

	public bool GetKey(int keyCode)
	{
		lock (this.gate)
		{
			return this.keys.TryGetValue(keyCode, out Entry? entry) && entry.Held;
		}
	}

	public bool GetKeyDown(int keyCode)
	{
		lock (this.gate)
		{
			return this.keys.TryGetValue(keyCode, out Entry? entry) && entry.DownThisFrame;
		}
	}

	public bool GetKeyUp(int keyCode)
	{
		lock (this.gate)
		{
			return this.keys.TryGetValue(keyCode, out Entry? entry) && entry.UpThisFrame;
		}
	}

	public bool GetAction(int actionId)
	{
		lock (this.gate)
		{
			return this.actions.TryGetValue(actionId, out Entry? entry) && entry.Held;
		}
	}

	public bool GetActionDown(int actionId)
	{
		lock (this.gate)
		{
			return this.actions.TryGetValue(actionId, out Entry? entry) && entry.DownThisFrame;
		}
	}

	public bool GetActionUp(int actionId)
	{
		lock (this.gate)
		{
			return this.actions.TryGetValue(actionId, out Entry? entry) && entry.UpThisFrame;
		}
	}

	public IReadOnlyList<int> GetActiveKeys()
	{
		lock (this.gate)
		{
			var active = new List<int>();
			foreach (var (keyCode, entry) in this.keys)
			{
				if (entry.Held || entry.DownThisFrame)
				{
					active.Add(keyCode);
				}
			}
			return active;
		}
	}

	public IReadOnlyList<int> GetActiveActions()
	{
		lock (this.gate)
		{
			var active = new List<int>();
			foreach (var (actionId, entry) in this.actions)
			{
				if (entry.Held || entry.DownThisFrame)
				{
					active.Add(actionId);
				}
			}
			return active;
		}
	}

	private static void ApplyPress(
		Dictionary<int, Entry> map,
		int id,
		VirtualKeyMode mode,
		float? durationSeconds)
	{
		if (!map.TryGetValue(id, out Entry? entry))
		{
			entry = new Entry();
			map.Add(id, entry);
		}

		entry.DownThisFrame = true;
		entry.Held = true;
		entry.UpThisFrame = false;

		if (mode == VirtualKeyMode.Tap)
		{
			entry.PendingTapRelease = true;
			entry.RemainingSeconds = null;
		}
		else
		{
			entry.PendingTapRelease = false;
			entry.RemainingSeconds = durationSeconds;
		}
	}

	private static void ApplyRelease(Dictionary<int, Entry> map, int id)
	{
		if (!map.TryGetValue(id, out Entry? entry))
		{
			return;
		}

		entry.DownThisFrame = false;
		entry.Held = false;
		entry.UpThisFrame = true;
		entry.PendingTapRelease = false;
		entry.RemainingSeconds = null;
	}

	private static void TickMap(Dictionary<int, Entry> map, float deltaTime)
	{
		var toRemove = new List<int>();
		foreach (var (id, entry) in map)
		{
			if (entry.UpThisFrame && !entry.Held)
			{
				toRemove.Add(id);
				continue;
			}

			entry.DownThisFrame = false;

			if (entry.PendingTapRelease)
			{
				entry.PendingTapRelease = false;
				entry.Held = false;
				entry.UpThisFrame = true;
				continue;
			}

			if (entry.RemainingSeconds.HasValue)
			{
				entry.RemainingSeconds = entry.RemainingSeconds.Value - deltaTime;
				if (entry.RemainingSeconds.Value <= 0.0f)
				{
					entry.RemainingSeconds = null;
					entry.Held = false;
					entry.UpThisFrame = true;
				}
			}
		}

		for (int i = 0; i < toRemove.Count; i++)
		{
			map.Remove(toRemove[i]);
		}
	}
}
