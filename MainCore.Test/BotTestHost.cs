using MainCore.Infrasturecture;
using MainCore.Infrasturecture.Entities;
using MainCore.Services;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Serilog;

namespace MainCore.Test;

/// <summary>The real services on top of an in-memory database. Nothing here opens a browser.</summary>
public sealed class BotTestHost : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _provider;

    public AccountId AccountId { get; } = new(1);
    public VillageId VillageId { get; } = new(10);

    public BotTestHost(Action<IServiceCollection>? configure = null)
    {
        _connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        var factory = Substitute.For<IDbContextFactory<AppDbContext>>();
        factory.CreateDbContext().Returns(_ => new AppDbContext(options));

        var services = new ServiceCollection();
        services.AddMainCore();
        services.AddMainCoreHandlers();
        services.AddSingleton(Substitute.For<ILogger>());
        services.Replace(ServiceDescriptor.Singleton(factory));
        configure?.Invoke(services);
        _provider = services.BuildServiceProvider();

        using var context = CreateContext();
        context.Database.EnsureCreated();
        context.Accounts.Add(new Account { Id = 1, Username = "player", Server = "https://server" });
        context.Villages.Add(new Village { Id = 10, AccountId = 1, Name = "village" });
        context.SaveChanges();
        context.FillAccountSettings();
        context.FillVillageSettings();
    }

    public AppDbContext CreateContext() => Get<IDbContextFactory<AppDbContext>>().CreateDbContext();

    public T Get<T>() where T : notnull => _provider.GetRequiredService<T>();

    public void Dispose()
    {
        _provider.Dispose();
        _connection.Dispose();
    }
}
