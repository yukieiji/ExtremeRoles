using System;
using System.Collections.Generic;

namespace ExtremeRoles.DebugApi.Input;

#nullable enable

internal enum VirtualKeyMode
{
	Tap = 0,
	Hold = 1,
}

internal interface IVirtualKeyboardState
{
	void PressKey(int keyCode, VirtualKeyMode mode, float? durationSeconds);
	void ReleaseKey(int keyCode);
	void PressAction(int actionId, VirtualKeyMode mode, float? durationSeconds);
	void ReleaseAction(int actionId);
	void ClearAll();
	void Tick(float deltaTime);
	bool GetKey(int keyCode);
	bool GetKeyDown(int keyCode);
	bool GetKeyUp(int keyCode);
	bool GetAction(int actionId);
	bool GetActionDown(int actionId);
	bool GetActionUp(int actionId);
	IReadOnlyList<int> GetActiveKeys();
	IReadOnlyList<int> GetActiveActions();
}

internal sealed class VirtualKeyboardState : IVirtualKeyboardState
{
	private sealed class InputChannelEntry
	{
		public bool DownThisFrame { get; private set; }
		public bool Held { get; private set; }
		public bool UpThisFrame { get; private set; }
		private bool pendingTapRelease;
		private bool preserveDownForNextFrame;
		private float? remainingSeconds;

		public void Press(VirtualKeyMode mode, float? durationSeconds)
		{
			this.DownThisFrame = true;
			this.Held = true;
			this.UpThisFrame = false;
			this.preserveDownForNextFrame = true;

			if (mode == VirtualKeyMode.Tap)
			{
				this.pendingTapRelease = true;
				this.remainingSeconds = null;
				return;
			}

			this.pendingTapRelease = false;
			this.remainingSeconds =
				durationSeconds.HasValue &&
				float.IsFinite(durationSeconds.Value) &&
				durationSeconds.Value > 0.0f
					? durationSeconds.Value
					: null;
		}

		public void Release()
		{
			this.DownThisFrame = false;
			this.Held = false;
			this.UpThisFrame = true;
			this.pendingTapRelease = false;
			this.preserveDownForNextFrame = false;
			this.remainingSeconds = null;
		}

		public bool Tick(float deltaTime)
		{
			if (this.UpThisFrame && !this.Held)
			{
				return true;
			}

			if (this.preserveDownForNextFrame)
			{
				this.preserveDownForNextFrame = false;
				return false;
			}

			this.DownThisFrame = false;

			if (this.pendingTapRelease)
			{
				this.pendingTapRelease = false;
				this.Held = false;
				this.UpThisFrame = true;
				return false;
			}

			if (this.remainingSeconds.HasValue)
			{
				this.remainingSeconds = this.remainingSeconds.Value - deltaTime;
				if (this.remainingSeconds.Value <= 0.0f)
				{
					this.remainingSeconds = null;
					this.Held = false;
					this.UpThisFrame = true;
				}
			}

			return false;
		}
	}

	private sealed class InputChannelMap
	{
		private readonly Dictionary<int, InputChannelEntry> entries = new();

		public void Press(int id, VirtualKeyMode mode, float? durationSeconds)
		{
			if (!this.entries.TryGetValue(id, out InputChannelEntry? entry))
			{
				entry = new InputChannelEntry();
				this.entries.Add(id, entry);
			}

			entry.Press(mode, durationSeconds);
		}

		public void Release(int id)
		{
			if (!this.entries.TryGetValue(id, out InputChannelEntry? entry))
			{
				return;
			}

			entry.Release();
		}

		public void Clear()
		{
			this.entries.Clear();
		}

		public void Tick(float deltaTime)
		{
			var toRemove = new List<int>();
			foreach (KeyValuePair<int, InputChannelEntry> pair in this.entries)
			{
				if (pair.Value.Tick(deltaTime))
				{
					toRemove.Add(pair.Key);
				}
			}

			for (int i = 0; i < toRemove.Count; i++)
			{
				this.entries.Remove(toRemove[i]);
			}
		}

		public bool IsHeld(int id)
		{
			return this.entries.TryGetValue(id, out InputChannelEntry? entry) && entry.Held;
		}

		public bool IsDown(int id)
		{
			return this.entries.TryGetValue(id, out InputChannelEntry? entry) && entry.DownThisFrame;
		}

		public bool IsUp(int id)
		{
			return this.entries.TryGetValue(id, out InputChannelEntry? entry) && entry.UpThisFrame;
		}

		public IReadOnlyList<int> GetActiveIds()
		{
			var active = new List<int>();
			foreach (KeyValuePair<int, InputChannelEntry> pair in this.entries)
			{
				if (pair.Value.Held || pair.Value.DownThisFrame)
				{
					active.Add(pair.Key);
				}
			}
			return active;
		}
	}

	private readonly object gate = new();
	private readonly InputChannelMap keys = new();
	private readonly InputChannelMap actions = new();

	public void PressKey(int keyCode, VirtualKeyMode mode, float? durationSeconds)
	{
		lock (this.gate)
		{
			this.keys.Press(keyCode, mode, durationSeconds);
		}
	}

	public void ReleaseKey(int keyCode)
	{
		lock (this.gate)
		{
			this.keys.Release(keyCode);
		}
	}

	public void PressAction(int actionId, VirtualKeyMode mode, float? durationSeconds)
	{
		lock (this.gate)
		{
			this.actions.Press(actionId, mode, durationSeconds);
		}
	}

	public void ReleaseAction(int actionId)
	{
		lock (this.gate)
		{
			this.actions.Release(actionId);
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
		float dt = float.IsFinite(deltaTime) ? MathF.Max(0.0f, deltaTime) : 0.0f;
		lock (this.gate)
		{
			this.keys.Tick(dt);
			this.actions.Tick(dt);
		}
	}

	public bool GetKey(int keyCode)
	{
		lock (this.gate)
		{
			return this.keys.IsHeld(keyCode);
		}
	}

	public bool GetKeyDown(int keyCode)
	{
		lock (this.gate)
		{
			return this.keys.IsDown(keyCode);
		}
	}

	public bool GetKeyUp(int keyCode)
	{
		lock (this.gate)
		{
			return this.keys.IsUp(keyCode);
		}
	}

	public bool GetAction(int actionId)
	{
		lock (this.gate)
		{
			return this.actions.IsHeld(actionId);
		}
	}

	public bool GetActionDown(int actionId)
	{
		lock (this.gate)
		{
			return this.actions.IsDown(actionId);
		}
	}

	public bool GetActionUp(int actionId)
	{
		lock (this.gate)
		{
			return this.actions.IsUp(actionId);
		}
	}

	public IReadOnlyList<int> GetActiveKeys()
	{
		lock (this.gate)
		{
			return this.keys.GetActiveIds();
		}
	}

	public IReadOnlyList<int> GetActiveActions()
	{
		lock (this.gate)
		{
			return this.actions.GetActiveIds();
		}
	}
}
