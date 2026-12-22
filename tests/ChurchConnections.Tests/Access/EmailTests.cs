using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ChurchConnections.Tests.Access;

/// <summary>The development email implementation: it logs the code, sends nothing and cannot be resolved in production.</summary>
public class EmailTests
{
    private sealed class Environment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Tests";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Lines { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Lines.Add(formatter(state, exception));
    }

    private static ServiceProvider Provider(string environment, ILogger<DevelopmentSendEmailProcessor>? logger = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IHostEnvironment>(new Environment(environment));
        services.AddSingleton(logger ?? new CapturingLogger<DevelopmentSendEmailProcessor>());
        services.AddDevelopmentEmail();
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task The_development_implementation_logs_the_recipient_and_the_code()
    {
        var logger = new CapturingLogger<DevelopmentSendEmailProcessor>();
        using var provider = Provider(Environments.Development, logger);

        await provider.GetRequiredService<ISendEmailProcessor>().SendAsync(
            new EmailMessage(EmailKind.SignInCode, "someone@example.org", "Church Connections", "123456", TimeSpan.FromMinutes(10)));

        var line = Assert.Single(logger.Lines);
        Assert.Contains("someone@example.org", line);
        Assert.Contains("123456", line);
    }

    [Fact]
    public void The_development_implementation_cannot_be_resolved_in_production()
    {
        using var provider = Provider(Environments.Production);

        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<ISendEmailProcessor>());
    }

    [Fact]
    public void The_development_implementation_resolves_in_staging_and_development()
    {
        using var staging = Provider("Staging");
        using var development = Provider(Environments.Development);

        Assert.NotNull(staging.GetRequiredService<ISendEmailProcessor>());
        Assert.NotNull(development.GetRequiredService<ISendEmailProcessor>());
    }
}
