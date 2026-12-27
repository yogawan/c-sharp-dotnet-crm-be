# CQRS Handler Test Suites — Full Patterns

## The four cases every handler suite needs

| Case | What it proves |
|---|---|
| Happy path | The handler produces the expected result and persists it |
| Domain rule violation | The handler throws the *domain* exception, not a generic one |
| Missing dependency data | Not-found paths surface as a typed failure, not a `NullReferenceException` |
| Side effect dispatched | Events / integration messages are raised exactly once |

A handler with only a happy-path test is untested.

## Command handler — full suite

```csharp
public class CreateOrderCommandHandlerTests
{
    private readonly Mock<IInventoryPort> _inventory = new();
    private readonly Mock<IOrderRepository> _repository = new();
    private readonly CreateOrderCommandHandler _sut;

    public CreateOrderCommandHandlerTests()
        => _sut = new CreateOrderCommandHandler(_repository.Object, _inventory.Object);

    [Fact]
    public async Task Handle_WithAvailableStock_PersistsOrder()
    {
        // Arrange
        _inventory.Setup(x => x.IsAvailableAsync(It.IsAny<Guid>(), 2, default))
            .ReturnsAsync(true);
        var command = new CreateOrderCommand(ProductId: Guid.NewGuid(), Quantity: 2);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.OrderId.Should().NotBeEmpty();
        _repository.Verify(x => x.AddAsync(It.IsAny<Order>(), default), Times.Once);
    }

    [Fact]
    public async Task Handle_WithInsufficientStock_ThrowsDomainException()
    {
        // Arrange
        _inventory.Setup(x => x.IsAvailableAsync(It.IsAny<Guid>(), It.IsAny<int>(), default))
            .ReturnsAsync(false);
        var command = new CreateOrderCommand(Guid.NewGuid(), Quantity: 99);

        // Act
        var act = () => _sut.Handle(command, CancellationToken.None);

        // Assert — the specific domain exception, never a bare Exception
        await act.Should().ThrowAsync<InsufficientStockException>()
            .WithMessage($"*{command.ProductId}*");

        _repository.Verify(x => x.AddAsync(It.IsAny<Order>(), default), Times.Never);
    }
}
```

The negative case asserts **both** the exception and that nothing was persisted.
Asserting only the throw lets a handler that saves before validating pass.

## Theory for boundary values

```csharp
[Theory]
[InlineData(0)]
[InlineData(-1)]
[InlineData(int.MinValue)]
public async Task Handle_WithNonPositiveQuantity_ThrowsValidationException(int quantity)
{
    var command = new CreateOrderCommand(Guid.NewGuid(), quantity);

    var act = () => _sut.Handle(command, CancellationToken.None);

    await act.Should().ThrowAsync<ValidationException>();
}
```

Use `[Theory]` for the *same* assertion over different inputs. Different
assertions belong in different `[Fact]` methods — a Theory with branching
assertions is two tests wearing one name.

## Asserting raised domain events

```csharp
[Fact]
public async Task Handle_OnSuccess_RaisesOrderCreatedEvent()
{
    // Arrange
    Order? captured = null;
    _repository.Setup(x => x.AddAsync(It.IsAny<Order>(), default))
        .Callback<Order, CancellationToken>((o, _) => captured = o);

    // Act
    await _sut.Handle(new CreateOrderCommand(Guid.NewGuid(), 1), CancellationToken.None);

    // Assert
    captured!.DomainEvents.Should().ContainSingle()
        .Which.Should().BeOfType<OrderCreatedEvent>();
}
```

Assert the event was *raised on the aggregate*, not that MediatR published it.
Publication is the UnitOfWork's responsibility and belongs to its own test.

## Query handler — no mocks, real projection

```csharp
[Collection(nameof(SqlServerCollection))]
public class GetOrderByIdQueryHandlerTests
{
    private readonly SqlServerFixture _fixture;

    public GetOrderByIdQueryHandlerTests(SqlServerFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Handle_WhenOrderExists_ReturnsProjectedDto()
    {
        // Arrange
        var order = Order.Create(Guid.NewGuid());
        _fixture.DbContext.Orders.Add(order);
        await _fixture.DbContext.SaveChangesAsync();

        var sut = new GetOrderByIdQueryHandler(_fixture.DbContext);

        // Act
        var result = await sut.Handle(new GetOrderByIdQuery(order.Id), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(order.Id);
    }
}
```

Query handlers usually contain nothing but a LINQ projection. Mocking the
DbContext tests the mock's `Select`, not EF Core's translation of it — run
them against a real database.

## Testing pipeline behaviors in isolation

```csharp
[Fact]
public async Task ValidationBehavior_WithInvalidRequest_ShortCircuitsHandler()
{
    // Arrange
    var validator = new InlineValidator<CreateOrderCommand>();
    validator.RuleFor(x => x.Quantity).GreaterThan(0);

    var behavior = new ValidationPipelineBehavior<CreateOrderCommand, CreateOrderResult>([validator]);
    var handlerWasCalled = false;
    RequestHandlerDelegate<CreateOrderResult> next = () =>
    {
        handlerWasCalled = true;
        return Task.FromResult(new CreateOrderResult(Guid.NewGuid()));
    };

    // Act
    var act = () => behavior.Handle(new CreateOrderCommand(Guid.NewGuid(), 0), next, default);

    // Assert
    await act.Should().ThrowAsync<ValidationException>();
    handlerWasCalled.Should().BeFalse();
}
```

## Common mistakes

- ❌ `Mock<IMediator>` inside a handler test — the handler under test never calls MediatR
- ❌ Mocking `DbContext` or `DbSet` — you end up asserting on LINQ-to-Objects
- ❌ One test method that exercises create, update, and delete — three Acts, three tests
- ❌ `Times.AtLeastOnce()` on a side effect — an idempotency bug then passes silently; use `Times.Once`
