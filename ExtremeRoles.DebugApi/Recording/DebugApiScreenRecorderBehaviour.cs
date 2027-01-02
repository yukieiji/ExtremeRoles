using System;
using System.Collections;
using System.Runtime.InteropServices;

using BepInEx.Unity.IL2CPP.Utils.Collections;
using Il2CppInterop.Runtime.Attributes;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine;

using ExtremeRoles.DebugApi.State;

namespace ExtremeRoles.DebugApi.Recording;

#nullable enable

#pragma warning disable ERA001, ERA002
internal sealed class DebugApiScreenRecorderBehaviour : MonoBehaviour
#pragma warning restore ERA001, ERA002
{
	private const string autoRecordEnvName = "EXR_DEBUG_API_AUTO_RECORD";

	private IScreenRecordingController? controller;
	private IDebugApiSettings? settings;
	private IDebugApiLogger? logger;
	private Texture2D? captureTexture;
	private Texture2D? resizedTexture;
	private bool isQuitting;

	[HideFromIl2Cpp]
	private IScreenRecordingController Controller =>
		this.controller ??= ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<IScreenRecordingController>();

	[HideFromIl2Cpp]
	private IDebugApiSettings Settings =>
		this.settings ??= ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<IDebugApiSettings>();

	[HideFromIl2Cpp]
	private IDebugApiLogger Logger =>
		this.logger ??= ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<IDebugApiLogger>();

	public void Start()
	{
		string? envValue = Environment.GetEnvironmentVariable(autoRecordEnvName);
		if (this.Settings.ShouldAutoRecordOnStartup(envValue))
		{
			RecordingControlResult result = this.Controller.Start(null);
			if (!result.Ok)
			{
				this.Logger.LogWarning($"Auto recording could not start: {result.Error}");
			}
		}

		this.StartCoroutine(this.captureLoop().WrapToIl2Cpp());
	}

	public void OnApplicationQuit()
	{
		this.isQuitting = true;
		this.stopAndRelease();
	}

	public void OnDestroy()
	{
		this.isQuitting = true;
		this.stopAndRelease();
	}

	[HideFromIl2Cpp]
	private IEnumerator captureLoop()
	{
		var waitForEndOfFrame = new WaitForEndOfFrame();
		while (!this.isQuitting)
		{
			yield return waitForEndOfFrame;

			if (this.isQuitting)
			{
				yield break;
			}

			if (!this.Controller.ShouldCaptureFrame(Time.realtimeSinceStartupAsDouble))
			{
				continue;
			}

			this.captureFrame();
		}
	}

	[HideFromIl2Cpp]
	private void captureFrame()
	{
		int screenWidth = Screen.width;
		int screenHeight = Screen.height;
		if (screenWidth <= 0 || screenHeight <= 0)
		{
			return;
		}

		try
		{
			this.ensureCaptureTexture(screenWidth, screenHeight);
			this.captureTexture!.ReadPixels(new Rect(0, 0, screenWidth, screenHeight), 0, 0, false);

			if (this.Controller.TryGetTargetResolution(out int targetWidth, out int targetHeight)
				&& (targetWidth != screenWidth || targetHeight != screenHeight))
			{
				this.captureTexture.Apply(false, false);
				this.copyResizedTextureToPooledBuffer(this.captureTexture, targetWidth, targetHeight);
				return;
			}

			this.copyTextureToPooledBuffer(this.captureTexture, screenWidth, screenHeight);
		}
		catch (Exception ex)
		{
			this.Logger.LogError($"Failed to capture screen frame: {ex.Message}");
		}
	}

	[HideFromIl2Cpp]
	private void ensureCaptureTexture(int width, int height)
	{
		if (this.captureTexture != null
			&& this.captureTexture.width == width
			&& this.captureTexture.height == height)
		{
			return;
		}

		if (this.captureTexture != null)
		{
			UnityEngine.Object.Destroy(this.captureTexture);
		}

		this.captureTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
	}

	[HideFromIl2Cpp]
	private void copyResizedTextureToPooledBuffer(Texture2D source, int targetWidth, int targetHeight)
	{
		if (this.resizedTexture == null
			|| this.resizedTexture.width != targetWidth
			|| this.resizedTexture.height != targetHeight)
		{
			if (this.resizedTexture != null)
			{
				UnityEngine.Object.Destroy(this.resizedTexture);
			}

			this.resizedTexture = new Texture2D(targetWidth, targetHeight, TextureFormat.RGBA32, false);
		}

		RenderTexture previousActive = RenderTexture.active;
		RenderTexture tempRt = RenderTexture.GetTemporary(targetWidth, targetHeight, 0, RenderTextureFormat.ARGB32);
		try
		{
			Graphics.Blit(source, tempRt);
			RenderTexture.active = tempRt;
			this.resizedTexture.ReadPixels(new Rect(0, 0, targetWidth, targetHeight), 0, 0, false);
			this.copyTextureToPooledBuffer(this.resizedTexture, targetWidth, targetHeight);
		}
		finally
		{
			RenderTexture.active = previousActive;
			RenderTexture.ReleaseTemporary(tempRt);
		}
	}

	[HideFromIl2Cpp]
	private void copyTextureToPooledBuffer(Texture2D texture, int width, int height)
	{
		IntPtr ptr = texture.GetWritableImageData(0);
		if (ptr == IntPtr.Zero)
		{
			return;
		}

		ulong rawSize = texture.GetRawImageDataSize();
		int expectedLength = width * height * 4;
		if (expectedLength <= 0)
		{
			return;
		}

		if (rawSize > 0 && rawSize < (ulong)expectedLength)
		{
			this.Logger.LogWarning($"Skipping frame due to unexpected raw image size: {rawSize} < {expectedLength}");
			return;
		}

		byte[] buffer = this.Controller.RentFrameBuffer(expectedLength);
		try
		{
			Marshal.Copy(ptr, buffer, 0, expectedLength);
		}
		catch
		{
			this.Controller.ReturnFrameBuffer(buffer);
			throw;
		}

		this.Controller.EnqueueCapturedFrame(buffer, expectedLength, width, height);
	}

	[HideFromIl2Cpp]
	private void stopAndRelease()
	{
		if (this.controller is not null && this.controller.State == RecordingState.Recording)
		{
			this.controller.Stop();
		}

		if (this.captureTexture != null)
		{
			UnityEngine.Object.Destroy(this.captureTexture);
			this.captureTexture = null;
		}

		if (this.resizedTexture != null)
		{
			UnityEngine.Object.Destroy(this.resizedTexture);
			this.resizedTexture = null;
		}
	}
}
