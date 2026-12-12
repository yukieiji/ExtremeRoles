using System;
using System.Collections.Generic;

namespace ExtremeRoles.DebugApi.Input;

#nullable enable

public static class KeyDirectionParser
{
	public static bool TryParse(
		IReadOnlyList<string> keys,
		out float x,
		out float y,
		out string error)
	{
		x = 0.0f;
		y = 0.0f;
		error = string.Empty;

		if (keys.Count == 0)
		{
			error = "Keys must not be empty.";
			return false;
		}

		for (int i = 0; i < keys.Count; i++)
		{
			string normalized = keys[i].Trim().ToUpperInvariant();
			switch (normalized)
			{
				case "W":
				case "UP":
				case "UPARROW":
					y += 1.0f;
					break;
				case "S":
				case "DOWN":
				case "DOWNARROW":
					y -= 1.0f;
					break;
				case "A":
				case "LEFT":
				case "LEFTARROW":
					x -= 1.0f;
					break;
				case "D":
				case "RIGHT":
				case "RIGHTARROW":
					x += 1.0f;
					break;
				default:
					error = $"Unsupported direction key: {keys[i]}";
					return false;
			}
		}

		float magnitude = MathF.Sqrt((x * x) + (y * y));
		if (magnitude > 0.0001f)
		{
			x /= magnitude;
			y /= magnitude;
		}
		else
		{
			x = 0.0f;
			y = 0.0f;
		}

		return true;
	}
}
