using System;

namespace ExtremeRoles.DebugApi.Recording;

#nullable enable

internal interface IVideoFrameWriter : IDisposable
{
	void WriteFrame(byte[] rgbaPixels, int length);
	void FinalizeVideo();
}

internal interface IVideoFrameWriterFactory
{
	IVideoFrameWriter Create(string outputPath, int width, int height, int fps);
}
