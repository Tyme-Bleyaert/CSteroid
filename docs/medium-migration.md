# Migrating MediatR to CSteroid.Medium

Medium v1 supports a mechanical migration for closed request/command and
notification/message handlers. It is not a drop-in MediatR compatibility layer:
unsupported dispatch and processing features must be redesigned or left on
MediatR during a staged migration.

The examples below use one order workflow. They cover a response request, a
non-response request, notification handlers, constructor-injected interfaces,
a closed logging and validation behavior with scoped state, and real DI scopes.

## Messages and handlers

The declarations below show the contract changes. The MediatR version uses
`IRequest<Unit>` so the removal of `Unit` is visible.

**Before: MediatR**

```csharp
public sealed record CreateOrder(string Sku) : IRequest<OrderReceipt>;
public sealed record OrderReceipt(Guid OrderId, string Sku);
public sealed record RecordOrder(Guid OrderId) : IRequest<Unit>;
public record OrderCreated(Guid OrderId) : INotification;
```

**After: Medium**

```csharp
public sealed record CreateOrder(string Sku) : ICommand<OrderReceipt>;
public sealed record OrderReceipt(Guid OrderId, string Sku);
public sealed record RecordOrder(Guid OrderId) : ICommand;
public record OrderCreated(Guid OrderId) : IMessage;
```

A response handler keeps its shape apart from the closed interface and return
type:

**Before**

```csharp
public sealed class CreateOrderHandler : IRequestHandler<CreateOrder, OrderReceipt>
{
    public Task<OrderReceipt> Handle(
        CreateOrder request,
        CancellationToken cancellationToken)
    {
        // Scoped state logging omitted for brevity.
        return Task.FromResult(new OrderReceipt(Guid.NewGuid(), request.Sku));
    }
}
```

**After**

```csharp
public sealed class CreateOrderHandler : ICommandHandler<CreateOrder, OrderReceipt>
{
    public ValueTask<OrderReceipt> Handle(
        CreateOrder command,
        CancellationToken cancellationToken)
    {
        // Scoped state logging omitted for brevity.
        return new ValueTask<OrderReceipt>(new OrderReceipt(Guid.NewGuid(), command.Sku));
    }
}
```

Scoped-state dependencies are omitted only to keep the guide focused on the
contract change.

The non-response migration removes both the response generic argument and the
`Unit` result:

**Before**

```csharp
public sealed class RecordOrderHandler : IRequestHandler<RecordOrder, Unit>
{
    public Task<Unit> Handle(RecordOrder request, CancellationToken cancellationToken)
    {
        // Work omitted here.
        return Task.FromResult(Unit.Value);
    }
}
```

**After**

```csharp
public sealed class RecordOrderHandler : ICommandHandler<RecordOrder>
{
    public ValueTask Handle(RecordOrder command, CancellationToken cancellationToken)
    {
        // Work omitted here.
        return default;
    }
}
```

For genuinely asynchronous work, change `async Task`/`async Task<T>` to
`async ValueTask`/`async ValueTask<T>`. Do not add `Unit.Value` or a response cast.
`INotificationHandler<OrderCreated>` similarly becomes
`IMessageHandler<OrderCreated>`, with `Task` changed to `ValueTask`.

## Pipeline behavior

This example uses one behavior closed over `CreateOrder` and `OrderReceipt`. It
validates the SKU and records calls immediately before and after the handler.
This is a closed behavior in the source and in DI; Medium also supports
assembly-declared open generic behavior definitions, which it selects and closes
at generation time.

**Before: `Task`, a parameterless continuation, and DI registration**

```csharp
public async Task<OrderReceipt> Handle(
    CreateOrder request,
    RequestHandlerDelegate<OrderReceipt> next,
    CancellationToken cancellationToken)
{
    if (string.IsNullOrWhiteSpace(request.Sku))
        throw new ArgumentException("SKU is required.", nameof(request));

    var response = await next().ConfigureAwait(false);
    return response;
}
```

```csharp
services.AddMediatR(configuration =>
    configuration.RegisterServicesFromAssembly(typeof(OrderWorkflow).Assembly));
services.AddTransient<IPipelineBehavior<CreateOrder, OrderReceipt>, CreateOrderBehavior>();
```

**After: `ValueTask`, explicit message/token forwarding, and an assembly declaration**

```csharp
public async ValueTask<OrderReceipt> Handle(
    CreateOrder message,
    MediumNext<CreateOrder, OrderReceipt> next,
    CancellationToken cancellationToken)
{
    if (string.IsNullOrWhiteSpace(message.Sku))
        throw new ArgumentException("SKU is required.", nameof(message));

    var response = await next(message, cancellationToken).ConfigureAwait(false);
    return response;
}
```

```csharp
using CSteroid.Medium;

[assembly: MediumCompositionRoot]
[assembly: MediumBehavior(typeof(CreateOrderBehavior), Order = 100)]
```

The continuation accepts the message and token so behaviors can forward or
 deliberately replace either value. There is no parameterless `next()` overload.
Behavior interfaces are invariant; applicability is decided for each closed
route during generation.

## Composition root and constructor injection

Ordinary application-service registration remains ordinary DI registration.
Replace scanning plus individual behavior registration with the root assembly
attribute, behavior attributes, and one generated registration call:

**Before**

```csharp
var services = new ServiceCollection();
services.AddScoped<SliceState>();
services.AddScoped<OrderWorkflow>();
services.AddMediatR(configuration =>
    configuration.RegisterServicesFromAssembly(typeof(OrderWorkflow).Assembly));
services.AddTransient<IPipelineBehavior<CreateOrder, OrderReceipt>, CreateOrderBehavior>();
```

**After**

```csharp
var services = new ServiceCollection();
services.AddScoped<SliceState>();
services.AddScoped<OrderWorkflow>();
services.AddMedium();
```

The application project references `CSteroid.Medium` normally and references
`CSteroid.Generator.Medium` and `CSteroid.Generator.Shared` as analyzers. The
composition-root assembly owns generated routing and registration. Referenced
handler libraries are imported through their generated manifests rather than
runtime assembly scans.

Inject the narrowest interface the consumer needs. This example takes all three
to show the mechanical rename:

**Before**

```csharp
public OrderWorkflow(
    IMediator mediator,
    ISender sender,
    IPublisher publisher,
    SliceState state)
```

**After**

```csharp
public OrderWorkflow(
    IMedium mediator,
    ISender sender,
    IPublisher publisher,
    SliceState state)
```

`ISender` and `IPublisher` keep their names but move to the
`CSteroid.Medium` namespace. `Send` and `Publish` calls remain awaitable.
For the non-response command, the after workflow simply awaits the non-generic
`ValueTask`; it no longer receives or discards `Unit`.

The scoped mediator resolves concrete handlers from the current scope, so
services such as scoped state are shared within that scope.

## Mechanical mapping

| MediatR | Medium | Required change |
| --- | --- | --- |
| `IRequest<TResponse>` | `ICommand<TResponse>` | Rename the interface; response commands are invariant. |
| Non-response `IRequest` or `IRequest<Unit>` | `ICommand` | Rename the interface and remove the response argument. |
| `INotification` | `IMessage` | Rename the interface. |
| `IStreamRequest<T>` | `IStreamCommand<T>` | Rename the interface and keep the item type as `T`. |
| `IRequestHandler<TRequest,TResponse>` | `ICommandHandler<TCommand,TResponse>` | Rename and return `ValueTask<TResponse>`. |
| `IRequestHandler<TRequest>` or `IRequestHandler<TRequest,Unit>` | `ICommandHandler<TCommand>` | Rename, return non-generic `ValueTask`, and remove `Unit`. |
| `INotificationHandler<T>` | `IMessageHandler<T>` | Rename and return non-generic `ValueTask`. |
| `IStreamRequestHandler<TRequest,T>` | `IStreamCommandHandler<TCommand,T>` | Rename the interface and keep the `IAsyncEnumerable<T>` return type. |
| `Task` / `Task<T>` handler methods | `ValueTask` / `ValueTask<T>` | Return `default`/`new ValueTask<T>(result)` for synchronous completion or use `async ValueTask`. |
| `Unit.Value` | No value | Return `default` from a synchronous non-response handler; remove caller-side `Unit` handling. |
| `IPipelineBehavior<TRequest,TResponse>` | `IPipelineBehavior<TMessage,TResponse>` | Change the namespace, return `ValueTask<TResponse>`, and use the Medium continuation. |
| `RequestHandlerDelegate<TResponse>` and `next()` | `MediumNext<TMessage,TResponse>` and `next(message, ct)` | Forward or deliberately replace both message and token. Non-response pipelines use `MediumNext<TMessage>`. |
| `IStreamPipelineBehavior<TRequest,T>` | `IStreamPipelineBehavior<TMessage,T>` | Change the namespace and use `MediumStreamNext<TMessage,T>`. Forward the message and token to `next(message, ct)`. |
| `CreateStream(...)` | `Stream(...)` | Rename the call. Inject `IStreamSender` when the consumer only creates streams. |
| Open-generic `IPipelineBehavior<,>` service registration | `[assembly: MediumBehavior(typeof(MyBehavior<,>))]` | Move selection/registration to an assembly declaration; the generator emits closed registrations. Closed behaviors use `typeof(MyBehavior)`, as shown above. |
| `AddMediatR(...RegisterServicesFromAssembly...)` | `[assembly: MediumCompositionRoot]` plus `services.AddMedium()` | Replace runtime scanning with generated handler and behavior registration in the root assembly. |
| `IMediator` | `IMedium` | Rename the injected contract and field. |
| `ISender` / `IPublisher` | `ISender` / `IPublisher` | Change the namespace/package; call shape stays familiar. Medium also has `IStreamSender` for stream-only consumers. |
| Mocked `IMediator`, `ISender`, or `IPublisher` | Mocked `IMedium`, `ISender`, or `IPublisher` | Rename the mocked contract and configure `ValueTask` results; no real container is required. |
| Directly constructed handler tests | Directly constructed handler tests | Keep the test structure; update only constructor arguments and handler signatures as needed. |

## Dispatch and publication boundaries

### Exact runtime-type routing and invariance

Medium looks up the exact concrete `message.GetType()`. It never falls back
to a base-class or interface route. For example, if an application has handlers
for `OrderCreated` but none for a derived message:

```csharp
public sealed record DerivedOrderCreated(Guid OrderId) : OrderCreated(OrderId);

await publisher.Publish(new DerivedOrderCreated(Guid.NewGuid()), CancellationToken.None);
// No IMessageHandler<OrderCreated> runs.
```

No base-message handler or behavior runs. Publishing a message with no exact
handlers completes without invoking a handler or behavior. A command sent
through `Send` or `Stream` still requires exactly one handler for its exact concrete command
type. Do not expect a base command handler to absorb derived commands. A concrete
Stream use without a valid handler produces CSM021.

`ICommand<TResponse>` is deliberately invariant. For example, an
`ICommand<DerivedResponse>` is not an `ICommand<BaseResponse>`. Contravariance on
a handler's command parameter also does not create additional routes. Migrate
covariant response assumptions to one exact response contract.

### Generic and object-based Send

The generic **response** API is supported:

```csharp
ValueTask<TResponse> Send<TResponse>(
    ICommand<TResponse> command,
    CancellationToken cancellationToken = default);

ValueTask Send(
    ICommand command,
    CancellationToken cancellationToken = default);
```

Generic **message or handler implementation types** are not supported in v1.
MediatR's object-based `Send(object request)` escape hatch has no Medium
equivalent. Introduce closed command contracts instead of relying on object-based
request discovery or generic handler definitions.

### Sequential ordered Publish, failure, and cancellation

Medium publishes sequentially in ascending `MessageHandlerAttribute.Order` order.
The default is zero. Handlers with equal values run in ordinal order by
assembly-aware concrete handler identity. Medium awaits one handler before
resolving and invoking the next. An asynchronous handler completes before the
next handler runs.

If the first handler throws, generator execution tests verify all of the following:

- the original exception propagates, without an `AggregateException` wrapper;
- the second handler is not invoked;
- publication is fail-fast rather than best-effort or parallel.

MediatR 12.5.0's default publisher also runs sequentially and fails fast. That
does not make custom publication strategies portable. Parallel
publishers, custom `INotificationPublisher` implementations, and
`Task.WhenAll`-style fan-out have no v1 equivalent and require an explicit design
decision.

Every selected behavior and handler receives the supplied cancellation token.
`next(message, ct)` forwards the token through the chain. Medium inserts no
synthetic `ThrowIfCancellationRequested` checks: passing an already-canceled token
does not interrupt code that never observes it. Handlers must observe the token
or pass it to cancellation-aware APIs. A fault stops later sequential handlers;
a message behavior, when declared, wraps the entire fan-out once rather than each
subscriber separately.

## Features that do not migrate transparently

- **Pre/post processors and exception plugins:** MediatR pre-processors,
  post-processors, exception handlers, and exception actions have no automatic
  equivalent. Put required logic in explicit pipeline behaviors or application
  code, or retain MediatR for that slice during a staged migration.
- **Polymorphic dispatch:** base-class/interface fallback and covariance-based
  subscriber fan-out are intentionally absent. Publish the exact message type or
  invoke the required routes explicitly.

- **Parallel/custom publication:** only sequential fail-fast publication is
  supported. Do not preserve a custom publisher behind `IPublisher` and assume its
  ordering, exception aggregation, or concurrency survives.
- **Generic handlers and object Send:** closed message and handler types are
  required; there is no object-based Send compatibility surface.

These are semantic boundaries, not mechanical rename steps. Assess the required
redesign for each affected application feature.

## Unit tests after migration

Handlers remain plain classes. A direct handler test needs neither the generated
mediator nor a service provider:

```csharp
var state = new SliceState();
var handler = new CreateOrderHandler(state);

var receipt = await handler.Handle(
    new CreateOrder("SKU-123"),
    CancellationToken.None);

if (receipt.Sku != "SKU-123")
    throw new InvalidOperationException("Unexpected receipt.");
```

Constructor-injected consumers can still use mocks. In a separate test project
using Moq, for example:

```csharp
var mediator = new Mock<IMedium>();
var sender = new Mock<ISender>();
var publisher = new Mock<IPublisher>();

var workflow = new OrderWorkflow(
    mediator.Object,
    sender.Object,
    publisher.Object,
    new SliceState());
```

The before test differs only by mocking `MediatR.IMediator` instead of
`IMedium`; narrow `ISender` and `IPublisher` mocks retain their interface
names. Configure handler-independent consumer tests with `ValueTask` or
`ValueTask<T>` results after migration. Direct handler tests and narrow mocks do
not need a composition root; integration tests that exercise generated routing
should use `AddMedium` and real scopes with a real service provider.
