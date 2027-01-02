using System;
using System.Runtime.InteropServices;
using Elmanager.Rendering.OpenGL;
using Silk.NET.OpenGL;

namespace Elmanager.SLE.HeadlessTests;

internal static partial class OffscreenGl
{
    private const string Cgl = "/System/Library/Frameworks/OpenGL.framework/OpenGL";
    private const string Egl = "libEGL.so.1";

    public static GL Create()
    {
        if (OperatingSystem.IsMacOS())
        {
            return CreateWithCgl();
        }

        if (OperatingSystem.IsLinux())
        {
            return CreateWithEgl();
        }

        throw new PlatformNotSupportedException("Headless tests support only Linux and macOS.");
    }

    private static GL CreateWithCgl()
    {
        const int openGlProfile = 99;
        const int openGl4Core = 0x4100;
        const int rendererId = 70;
        const int softwareRenderer = 0x00020400;

        CheckCgl(CGLChoosePixelFormat(
            [openGlProfile, openGl4Core, rendererId, softwareRenderer, 0], out var pixelFormat, out _));
        CheckCgl(CGLCreateContext(pixelFormat, 0, out var context));
        CheckCgl(CGLSetCurrentContext(context));

        var library = NativeLibrary.Load(Cgl);
        var gl = GL.GetApi(name => NativeLibrary.TryGetExport(library, name, out var address) ? address : 0);
        gl.Enable(EnableCap.ProgramPointSize);
        GlProvider.Initialize(gl);
        return gl;
    }

    private static GL CreateWithEgl()
    {
        const int surfacelessPlatform = 0x31DD;
        const int openGlEsApi = 0x30A0;
        const int majorVersion = 0x3098;
        const int minorVersion = 0x30FB;
        const int none = 0x3038;

        _ = setenv("LIBGL_ALWAYS_SOFTWARE", "1", 1);
        var display = eglGetPlatformDisplay(surfacelessPlatform, 0, 0);
        CheckEgl(display != 0);
        CheckEgl(eglInitialize(display, out _, out _));
        CheckEgl(eglBindAPI(openGlEsApi));
        var context = eglCreateContext(display, 0, 0, [majorVersion, 3, minorVersion, 0, none]);
        CheckEgl(context != 0);
        CheckEgl(eglMakeCurrent(display, 0, 0, context));

        var gl = GL.GetApi(eglGetProcAddress);
        GlProvider.Initialize(gl, isOpenGLES: true);
        return gl;
    }

    private static void CheckCgl(int error)
    {
        if (error != 0)
        {
            throw new InvalidOperationException($"CGL error: {error}");
        }
    }

    private static void CheckEgl(bool success)
    {
        if (!success)
        {
            throw new InvalidOperationException($"EGL error: 0x{eglGetError():X}");
        }
    }

    [LibraryImport(Cgl)]
    private static partial int CGLChoosePixelFormat(int[] attributes, out nint pixelFormat, out int count);

    [LibraryImport(Cgl)]
    private static partial int CGLCreateContext(nint pixelFormat, nint share, out nint context);

    [LibraryImport(Cgl)]
    private static partial int CGLSetCurrentContext(nint context);

    [LibraryImport("libc", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int setenv(string name, string value, int overwrite);

    [LibraryImport(Egl)]
    private static partial nint eglGetPlatformDisplay(int platform, nint nativeDisplay, nint attributes);

    [LibraryImport(Egl)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool eglInitialize(nint display, out int major, out int minor);

    [LibraryImport(Egl)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool eglBindAPI(int api);

    [LibraryImport(Egl)]
    private static partial nint eglCreateContext(nint display, nint config, nint share, int[] attributes);

    [LibraryImport(Egl)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool eglMakeCurrent(nint display, nint draw, nint read, nint context);

    [LibraryImport(Egl, StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint eglGetProcAddress(string name);

    [LibraryImport(Egl)]
    private static partial int eglGetError();
}
