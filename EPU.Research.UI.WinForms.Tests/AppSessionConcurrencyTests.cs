using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EPU.Research.UI.WinForms;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EPU.Research.UI.WinForms.Tests;

[Collection("AppSessionSequential")]
public class AppSessionConcurrencyTests : IDisposable
{
    public AppSessionConcurrencyTests()
    {
        AppSession.Services = null;
        AppSession.CurrentUser = null;
        AppSession.Gateway = null;
    }

    public void Dispose()
    {
        AppSession.Services = null;
        AppSession.CurrentUser = null;
        AppSession.Gateway = null;
    }

    private interface ITestItem { }
    private class TestItem : ITestItem { }

    [Fact]
    public void ConcurrentToggleServices_ExposesRaceConditionInGetRequiredService()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ITestItem, TestItem>();
        using var provider = services.BuildServiceProvider();

        bool running = true;
        int argNullCount = 0;
        int caughtInvalidOpCount = 0;
        int successCount = 0;

        // Writer thread: rapidly sets AppSession.Services = provider then null
        var writer = new Thread(() =>
        {
            while (Volatile.Read(ref running))
            {
                AppSession.Services = provider;
                Thread.Yield();
                AppSession.Services = null;
                Thread.Yield();
            }
        });

        // Reader thread: rapidly calls AppSession.GetRequiredService<ITestItem>()
        var reader = new Thread(() =>
        {
            while (Volatile.Read(ref running))
            {
                try
                {
                    var item = AppSession.GetRequiredService<ITestItem>();
                    if (item != null) Interlocked.Increment(ref successCount);
                }
                catch (ArgumentNullException)
                {
                    // TOCTOU BUG: Services was non-null at line 37, but became null by line 40!
                    // Services.GetRequiredService<T>() then throws ArgumentNullException("provider")
                    // instead of documented InvalidOperationException!
                    Interlocked.Increment(ref argNullCount);
                }
                catch (InvalidOperationException)
                {
                    // Expected contract when Services is null
                    Interlocked.Increment(ref caughtInvalidOpCount);
                }
            }
        });

        writer.Start();
        reader.Start();

        Thread.Sleep(300); // Run for 300ms
        Volatile.Write(ref running, false);

        writer.Join();
        reader.Join();

        // Assert that argNullCount is strictly ZERO after local snapshot hardening:
        Assert.Equal(0, argNullCount);
        Assert.True(successCount > 0 || caughtInvalidOpCount > 0);
    }
}
