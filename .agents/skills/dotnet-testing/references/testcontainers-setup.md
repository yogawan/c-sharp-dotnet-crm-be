# Testcontainers — SQL Server for Integration Tests

Real SQL Server in Docker, started once per test collection, torn down
automatically. Replaces shared "integration DB" servers and their permanent
state drift.

## Packages

```xml
<PackageReference Include="Testcontainers.MsSql" Version="3.*" />
<PackageReference Include="Respawn" Version="6.*" />
```

## Fixture

```csharp
// shared/SqlServerFixture.cs
public class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .WithPassword(Guid.NewGuid() + "aA1!")   // ephemeral, never a fixed password
        .WithCleanUp(true)
        .Build();

    public AppDbContext DbContext { get; private set; } = null!;
    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        DbContext = new AppDbContext(options);
        await DbContext.Database.MigrateAsync();   // real migrations, not EnsureCreated
    }

    public async Task DisposeAsync()
    {
        await DbContext.DisposeAsync();
        await _container.DisposeAsync();
    }
}

[CollectionDefinition(nameof(SqlServerCollection))]
public class SqlServerCollection : ICollectionFixture<SqlServerFixture> { }
```

## Reset between tests — Respawn

Transaction rollback (see SKILL.md) is faster, but it cannot cover code that
opens its own transaction or commits internally. Respawn deletes data instead:

```csharp
[Collection(nameof(SqlServerCollection))]
public class OrderRepositoryTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;
    private Respawner _respawner = null!;

    public OrderRepositoryTests(SqlServerFixture fixture) => _fixture = fixture;

    public async Task InitializeAsync()
    {
        _respawner = await Respawner.CreateAsync(_fixture.ConnectionString, new RespawnerOptions
        {
            TablesToIgnore = ["__EFMigrationsHistory"],
            SchemasToInclude = ["dbo"]
        });
    }

    public async Task DisposeAsync() => await _respawner.ResetAsync(_fixture.ConnectionString);

    [Fact]
    public async Task Add_PersistsOrder()
    {
        // Arrange
        var order = Order.Create(customerId: Guid.NewGuid());

        // Act
        await _fixture.DbContext.Orders.AddAsync(order);
        await _fixture.DbContext.SaveChangesAsync();

        // Assert
        var persisted = await _fixture.DbContext.Orders.FindAsync(order.Id);
        persisted.Should().NotBeNull();
    }
}
```

## Choosing the reset strategy

| Strategy | Speed | Use when |
|---|---|---|
| Transaction rollback | Fastest | Test code never commits its own transaction |
| Respawn | Fast | Code under test commits, or spans multiple connections |
| Container per class | Slowest | Tests mutate schema or server-level settings |

## CI considerations

- Docker must be available on the agent. `ubuntu-latest` on Azure Pipelines and
  GitHub Actions has it; self-hosted agents often do not.
- Pin the image tag. `latest` turns an unrelated SQL Server release into a
  red build on a Monday morning.
- First pull costs 1–3 minutes. Cache the image on self-hosted agents, or accept
  it as the price of a real database.
- Set `TESTCONTAINERS_RYUK_DISABLED=false` (the default) so orphaned containers
  are reaped when a run is cancelled.

## Never do this

- ❌ A shared team integration database — parallel runs corrupt each other and
  failures become "works on my machine" arguments
- ❌ `UseInMemoryDatabase` as a SQL Server stand-in — it accepts queries SQL
  Server rejects and silently ignores constraints, so the tests prove nothing
- ❌ `EnsureCreated()` instead of `MigrateAsync()` — it bypasses the migration
  path production actually runs
