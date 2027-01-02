using System;
using Avalonia;
using Silk.NET.OpenGL;
using SkiaSharp;

namespace Elmanager.SLE.HeadlessTests;

internal sealed class OffscreenTarget : IDisposable
{
    private readonly uint _depthStencilBuffer;
    private readonly uint _framebuffer;
    private readonly GL _gl;
    private readonly uint _texture;
    private PixelSize _size;

    public OffscreenTarget(GL gl)
    {
        _gl = gl;
        _framebuffer = gl.GenFramebuffer();
        _texture = gl.GenTexture();
        _depthStencilBuffer = gl.GenRenderbuffer();
    }

    public void Dispose()
    {
        _gl.DeleteFramebuffer(_framebuffer);
        _gl.DeleteTexture(_texture);
        _gl.DeleteRenderbuffer(_depthStencilBuffer);
    }

    public void Bind(PixelSize size)
    {
        _gl.BindFramebuffer(GLEnum.Framebuffer, _framebuffer);
        if (_size != size)
        {
            Resize(size);
        }

        _gl.Disable(GLEnum.ScissorTest);
        _gl.DepthMask(true);
        _gl.BindSampler(0, 0);
    }

    public void LimitToOnePixel()
    {
        _gl.Enable(GLEnum.ScissorTest);
        _gl.Scissor(0, 0, 1, 1);
    }

    public unsafe SKBitmap Read()
    {
        _gl.BindFramebuffer(GLEnum.Framebuffer, _framebuffer);
        _gl.PixelStore(GLEnum.PackAlignment, 1);
        var info = new SKImageInfo(_size.Width, _size.Height, SKColorType.Rgba8888, SKAlphaType.Opaque);
        using var flipped = new SKBitmap(info);
        _gl.ReadPixels(0, 0, (uint)_size.Width, (uint)_size.Height, GLEnum.Rgba, GLEnum.UnsignedByte,
            (void*)flipped.GetPixels());

        var bitmap = new SKBitmap(info);
        var source = flipped.GetPixelSpan();
        var target = new Span<byte>((void*)bitmap.GetPixels(), info.BytesSize);
        for (var y = 0; y < info.Height; y++)
        {
            source.Slice((info.Height - 1 - y) * info.RowBytes, info.RowBytes).CopyTo(target[(y * info.RowBytes)..]);
        }

        return bitmap;
    }

    private unsafe void Resize(PixelSize size)
    {
        _size = size;
        _gl.BindTexture(GLEnum.Texture2D, _texture);
        _gl.TexImage2D(GLEnum.Texture2D, 0, (int)GLEnum.Rgba8, (uint)size.Width, (uint)size.Height, 0,
            GLEnum.Rgba, GLEnum.UnsignedByte, null);
        _gl.FramebufferTexture2D(GLEnum.Framebuffer, GLEnum.ColorAttachment0, GLEnum.Texture2D, _texture, 0);
        _gl.BindRenderbuffer(GLEnum.Renderbuffer, _depthStencilBuffer);
        _gl.RenderbufferStorage(GLEnum.Renderbuffer, GLEnum.Depth24Stencil8, (uint)size.Width, (uint)size.Height);
        _gl.FramebufferRenderbuffer(GLEnum.Framebuffer, GLEnum.DepthStencilAttachment, GLEnum.Renderbuffer,
            _depthStencilBuffer);

        var status = _gl.CheckFramebufferStatus(GLEnum.Framebuffer);
        if (status != GLEnum.FramebufferComplete)
        {
            throw new InvalidOperationException($"Could not create the offscreen framebuffer: {status}");
        }
    }
}
