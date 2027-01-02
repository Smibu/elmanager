using System;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace Elmanager.SLE.E2ETests;

public static class SlePageExtensions
{
    private static readonly float? ConsoleMessageTimeout =
        string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase)
            ? 60_000
            : null;

    public static async Task OpenAndWaitForFirstRender(this IPage page)
    {
        await page.GotoAsync("/");
        await page.WaitForConsoleMessageAsync(new PageWaitForConsoleMessageOptions
        {
            Predicate = msg => msg.Text == "First render done",
            Timeout = ConsoleMessageTimeout,
        });
        await page.WaitForTimeoutAsync(50);
    }

    public static async Task WaitForLgr(this IPage page)
    {
        await page.WaitForConsoleMessageAsync(new PageWaitForConsoleMessageOptions
        {
            Predicate = message => message.Text == "LGR load ready",
            Timeout = ConsoleMessageTimeout,
        });
        await page.WaitForTimeoutAsync(50);
    }

    public static async Task WaitForPictureDialog(this IPage page)
    {
        await page.WaitForConsoleMessageAsync(new PageWaitForConsoleMessageOptions
        {
            Predicate = message => message.Text == "Picture dialog ready",
            Timeout = ConsoleMessageTimeout,
        });
    }

    public static Task WaitForNextFrame(this IPage page) =>
        page.EvaluateAsync("""
            () => new Promise(resolve =>
                requestAnimationFrame(() => requestAnimationFrame(() => setTimeout(resolve))))
            """);

    public static async Task RunAndWaitForSettingsDialog(this IPage page, Func<Task> action)
    {
        await page.RunAndWaitForConsoleMessageAsync(action, new PageRunAndWaitForConsoleMessageOptions
        {
            Predicate = message => message.Text == "Settings dialog ready",
            Timeout = ConsoleMessageTimeout,
        });
    }

    public static async Task RunAndWaitForSettingsSave(this IPage page, Func<Task> action)
    {
        await page.RunAndWaitForConsoleMessageAsync(action, new PageRunAndWaitForConsoleMessageOptions
        {
            Predicate = message => message.Text == "Settings saved",
            Timeout = ConsoleMessageTimeout,
        });
    }

    public static async Task RunAndWaitForTextDialog(this IPage page, Func<Task> action)
    {
        await page.RunAndWaitForConsoleMessageAsync(action, new PageRunAndWaitForConsoleMessageOptions
        {
            Predicate = message => message.Text == "Text dialog ready",
            Timeout = ConsoleMessageTimeout,
        });
    }

    public static async Task RunAndWaitForTextFont(this IPage page, string font, Func<Task> action)
    {
        await page.RunAndWaitForConsoleMessageAsync(action, new PageRunAndWaitForConsoleMessageOptions
        {
            Predicate = message => message.Text == $"Text font ready: {font}",
            Timeout = ConsoleMessageTimeout,
        });
    }
}
