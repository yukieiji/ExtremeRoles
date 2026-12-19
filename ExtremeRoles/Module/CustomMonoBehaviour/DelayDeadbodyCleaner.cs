using ExtremeRoles.Extension.Il2Cpp;
using System;

using UnityEngine;

namespace ExtremeRoles.Module.CustomMonoBehaviour;

#nullable enable

[Il2CppRegister]
public sealed class DelayDeadbodyCleaner : MonoBehaviour
{
	private DeadBody? deadBody;

	public DelayDeadbodyCleaner(IntPtr ptr) : base(ptr)
	{
	}

	public static void Clean(DeadBody deadBody)
	{
		if (deadBody == null)
		{
			return;
		}

		var obj = deadBody.gameObject;
		if (deadBody.enabled)
		{
			Destroy(obj);
			return;
		}

		if (obj.TryGetComponent<DelayDeadbodyCleaner>(out _))
		{
			return;
		}

		DelayDeadbodyCleaner cleaner = deadBody.gameObject.AddComponent<DelayDeadbodyCleaner>();
		cleaner.initialize(deadBody);
	}

	public void Update()
	{
		if (this.deadBody == null)
		{
			Destroy(this);
			return;
		}

		if (this.deadBody.enabled)
		{
			Destroy(this.deadBody.gameObject);
			return;
		}

		makeTransparent(this.deadBody);
	}

	private void initialize(DeadBody deadBody)
	{
		this.deadBody = deadBody;
		makeTransparent(deadBody);
	}

	private static void makeTransparent(DeadBody deadBody)
	{
		if (deadBody.bodyRenderers != null)
		{
			foreach (SpriteRenderer renderer in deadBody.bodyRenderers)
			{
				setTransparent(renderer);
			}
		}

		if (deadBody.bloodSplatter != null)
		{
			setTransparent(deadBody.bloodSplatter);
		}
	}

	private static void setTransparent(SpriteRenderer renderer)
	{
		if (renderer == null)
		{
			return;
		}

		Color color = renderer.color;
		color.a = 0.0f;
		renderer.color = color;
	}
}
