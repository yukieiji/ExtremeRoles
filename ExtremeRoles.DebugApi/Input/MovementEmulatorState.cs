using System;

namespace ExtremeRoles.DebugApi.Input;

#nullable enable

internal enum MovementMode
{
	Idle = 0,
	Direction = 1,
	WalkToTarget = 2,
}

internal readonly record struct MovementSnapshot(
	MovementMode Mode,
	float DirectionX,
	float DirectionY,
	float? RemainingSeconds,
	float? TargetX,
	float? TargetY,
	float StopDistance);

internal interface IMovementEmulatorState
{
	bool IsActive { get; }
	MovementSnapshot GetSnapshot();
	bool TryStartDirection(float x, float y, float? durationSeconds, out string error);
	bool TryStartWalkTo(float x, float y, float stopDist, float? timeoutSeconds, out string error);
	void Stop();
	bool TryStep(float currentX, float currentY, float deltaTime, out float outX, out float outY);
	bool IsMovementActionPressed(int actionId);
}

internal sealed class MovementEmulatorState : IMovementEmulatorState
{
	public const int RewiredRightActionId = 40;
	public const int RewiredLeftActionId = 39;
	public const int RewiredUpActionId = 44;
	public const int RewiredDownActionId = 42;

	private readonly object gate = new();
	private MovementMode mode = MovementMode.Idle;
	private float dirX;
	private float dirY;
	private float? remainingSeconds;
	private float? targetX;
	private float? targetY;
	private float stopDistance = 0.2f;

	public bool IsActive
	{
		get
		{
			lock (this.gate)
			{
				return this.mode != MovementMode.Idle;
			}
		}
	}

	public MovementSnapshot GetSnapshot()
	{
		lock (this.gate)
		{
			return new MovementSnapshot(
				this.mode,
				this.dirX,
				this.dirY,
				this.remainingSeconds,
				this.targetX,
				this.targetY,
				this.stopDistance);
		}
	}

	public bool TryStartDirection(float x, float y, float? durationSeconds, out string error)
	{
		if (!float.IsFinite(x) || !float.IsFinite(y))
		{
			error = "Direction X and Y must be finite numbers.";
			return false;
		}

		if (durationSeconds.HasValue &&
			(!float.IsFinite(durationSeconds.Value) || durationSeconds.Value <= 0.0f))
		{
			error = "DurationSeconds must be a finite positive number.";
			return false;
		}

		float magnitude = MathF.Sqrt((x * x) + (y * y));
		float nx = magnitude > 0.0001f ? x / magnitude : 0.0f;
		float ny = magnitude > 0.0001f ? y / magnitude : 0.0f;

		lock (this.gate)
		{
			this.mode = MovementMode.Direction;
			this.dirX = nx;
			this.dirY = ny;
			this.remainingSeconds = durationSeconds;
			this.targetX = null;
			this.targetY = null;
		}

		error = string.Empty;
		return true;
	}

	public bool TryStartWalkTo(float x, float y, float stopDist, float? timeoutSeconds, out string error)
	{
		if (!float.IsFinite(x) || !float.IsFinite(y))
		{
			error = "TargetX and TargetY must be finite numbers.";
			return false;
		}

		if (!float.IsFinite(stopDist) || stopDist <= 0.0f)
		{
			error = "StopDistance must be a finite positive number.";
			return false;
		}

		if (timeoutSeconds.HasValue &&
			(!float.IsFinite(timeoutSeconds.Value) || timeoutSeconds.Value <= 0.0f))
		{
			error = "TimeoutSeconds must be a finite positive number.";
			return false;
		}

		lock (this.gate)
		{
			this.mode = MovementMode.WalkToTarget;
			this.dirX = 0.0f;
			this.dirY = 0.0f;
			this.targetX = x;
			this.targetY = y;
			this.stopDistance = MathF.Max(0.05f, stopDist);
			this.remainingSeconds = timeoutSeconds;
		}

		error = string.Empty;
		return true;
	}

	public void Stop()
	{
		lock (this.gate)
		{
			this.resetLocked();
		}
	}

	public bool TryStep(float currentX, float currentY, float deltaTime, out float outX, out float outY)
	{
		if (!float.IsFinite(currentX) || !float.IsFinite(currentY) || !float.IsFinite(deltaTime))
		{
			outX = 0.0f;
			outY = 0.0f;
			return false;
		}

		float dt = MathF.Max(0.0f, deltaTime);
		lock (this.gate)
		{
			if (this.mode == MovementMode.Idle)
			{
				outX = 0.0f;
				outY = 0.0f;
				return false;
			}

			if (this.remainingSeconds.HasValue)
			{
				this.remainingSeconds = this.remainingSeconds.Value - dt;
				if (this.remainingSeconds.Value <= 0.0f)
				{
					this.resetLocked();
					outX = 0.0f;
					outY = 0.0f;
					return false;
				}
			}

			if (this.mode == MovementMode.Direction)
			{
				outX = this.dirX;
				outY = this.dirY;
				return true;
			}

			float dx = (this.targetX ?? currentX) - currentX;
			float dy = (this.targetY ?? currentY) - currentY;
			float dist = MathF.Sqrt((dx * dx) + (dy * dy));

			if (dist <= this.stopDistance)
			{
				this.resetLocked();
				outX = 0.0f;
				outY = 0.0f;
				return false;
			}

			this.dirX = dx / dist;
			this.dirY = dy / dist;
			outX = this.dirX;
			outY = this.dirY;
			return true;
		}
	}

	public bool IsMovementActionPressed(int actionId)
	{
		lock (this.gate)
		{
			if (this.mode == MovementMode.Idle)
			{
				return false;
			}

			return actionId switch
			{
				RewiredRightActionId => this.dirX > 0.1f,
				RewiredLeftActionId => this.dirX < -0.1f,
				RewiredUpActionId => this.dirY > 0.1f,
				RewiredDownActionId => this.dirY < -0.1f,
				_ => false,
			};
		}
	}

	private void resetLocked()
	{
		this.mode = MovementMode.Idle;
		this.dirX = 0.0f;
		this.dirY = 0.0f;
		this.remainingSeconds = null;
		this.targetX = null;
		this.targetY = null;
	}
}
