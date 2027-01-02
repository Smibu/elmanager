using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Headless;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Silk.NET.OpenGL;

[assembly: DoNotParallelize]

namespace Elmanager.SLE.HeadlessTests;

[TestClass]
public static class HeadlessApp
{
    private static readonly BlockingCollection<Action> Actions = [];
    private static GL? _gl;

    public static GL Gl => _gl ?? throw new InvalidOperationException("The headless app has not been started.");

    [AssemblyInitialize]
    public static void Start(TestContext context)
    {
        new Thread(RunActions) { IsBackground = true, Name = "Headless UI" }.Start();
        Run(() =>
        {
            AppBuilder.Configure<App>()
                .UseSkia()
                .UseHarfBuzz()
                .WithInterFont()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
                .SetupWithoutStarting();
            _gl = OffscreenGl.Create();
            Console.WriteLine($"OpenGL: {_gl.GetStringS(StringName.Version)}, {_gl.GetStringS(StringName.Renderer)}");
        });
    }

    [AssemblyCleanup]
    public static void Stop() => Actions.CompleteAdding();

    public static void Run(Action action)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Actions.Add(() =>
        {
            try
            {
                action();
                completion.SetResult();
            }
            catch (Exception ex)
            {
                completion.SetException(ex);
            }
        });
        completion.Task.GetAwaiter().GetResult();
    }

    private static void RunActions()
    {
        foreach (var action in Actions.GetConsumingEnumerable())
        {
            action();
        }
    }
}
