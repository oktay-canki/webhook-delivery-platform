
using Microsoft.Extensions.DependencyInjection;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Application.Events;
using WebhookDeliveryPlatform.UnitTests.BuildingBlocks.Application.Events.TestFixtures;

namespace WebhookDeliveryPlatform.UnitTests.BuildingBlocks.Application.Events;

public sealed class ApplicationEventDispatcherTests
{
    private static ServiceProvider CreateServiceProvider(
        params IApplicationEventHandler<TestApplicationEvent>[] handlers)
    {
        var services = new ServiceCollection();

        services.AddScoped<
            IApplicationEventDispatcher,
            ApplicationEventDispatcher>();

        foreach (var handler in handlers)
        {
            services.AddSingleton(handler);
        }

        return services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true
            });
    }

    [Fact]
    public async Task DispatchAsync_ShouldDispatchEventToRegisteredHandler()
    {
        // Arrange
        var handler = new TestApplicationEventHandler();

        await using var serviceProvider = CreateServiceProvider(handler);
        await using var scope = serviceProvider.CreateAsyncScope();

        var dispatcher = scope.ServiceProvider
            .GetRequiredService<IApplicationEventDispatcher>();

        var applicationEvent = new TestApplicationEvent(Guid.NewGuid());

        // Act
        await dispatcher.DispatchAsync(applicationEvent);

        // Assert
        Assert.Same(applicationEvent, handler.ReceivedEvent);
    }

    [Fact]
    public async Task DispatchAsync_ShouldDispatchEventToAllRegisteredHandlers()
    {
        // Arrange
        var firstHandler = new TestApplicationEventHandler();
        var secondHandler = new TestApplicationEventHandler();

        await using var serviceProvider = CreateServiceProvider(
            firstHandler,
            secondHandler);

        await using var scope = serviceProvider.CreateAsyncScope();

        var dispatcher = scope.ServiceProvider
            .GetRequiredService<IApplicationEventDispatcher>();

        var applicationEvent = new TestApplicationEvent(Guid.NewGuid());

        // Act
        await dispatcher.DispatchAsync(applicationEvent);

        // Assert
        Assert.Same(applicationEvent, firstHandler.ReceivedEvent);
        Assert.Same(applicationEvent, secondHandler.ReceivedEvent);
    }

    [Fact]
    public async Task DispatchAsync_ShouldExecuteHandlersSequentially()
    {
        // Arrange
        var executionLog = new List<string>();

        var firstHandlerStarted = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var releaseFirstHandler = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var firstHandler = new SequentialTestApplicationEventHandler(
            "first",
            executionLog,
            async () =>
            {
                firstHandlerStarted.TrySetResult(true);
                await releaseFirstHandler.Task;
            });

        var secondHandler = new SequentialTestApplicationEventHandler(
            "second",
            executionLog);

        await using var serviceProvider = CreateServiceProvider(
            firstHandler,
            secondHandler);

        await using var scope = serviceProvider.CreateAsyncScope();

        var dispatcher = scope.ServiceProvider
            .GetRequiredService<IApplicationEventDispatcher>();

        var applicationEvent = new TestApplicationEvent(Guid.NewGuid());

        // Act
        var dispatchTask = dispatcher.DispatchAsync(applicationEvent);

        await firstHandlerStarted.Task;

        var secondHandlerStartedBeforeFirstCompleted =
            executionLog.Contains("second-started");

        releaseFirstHandler.TrySetResult(true);

        await dispatchTask;

        // Assert
        Assert.False(secondHandlerStartedBeforeFirstCompleted);

        Assert.Equal(
            [
                "first-started",
                "first-completed",
                "second-started",
                "second-completed"
            ],
            executionLog);
    }

    [Fact]
    public async Task DispatchAsync_ShouldCompleteSuccessfullyWhenNoHandlersAreRegistered()
    {
        // Arrange
        await using var serviceProvider = CreateServiceProvider();
        await using var scope = serviceProvider.CreateAsyncScope();

        var dispatcher = scope.ServiceProvider
            .GetRequiredService<IApplicationEventDispatcher>();

        var applicationEvent = new TestApplicationEvent(Guid.NewGuid());

        // Act & Assert
        await dispatcher.DispatchAsync(applicationEvent);
    }

    [Fact]
    public async Task DispatchAsync_ShouldStopExecutingHandlersWhenAHandlerThrows()
    {
        // Arrange
        var throwingHandler = new ThrowingTestApplicationEventHandler();
        var subsequentHandler = new TestApplicationEventHandler();

        await using var serviceProvider = CreateServiceProvider(
            throwingHandler,
            subsequentHandler);

        await using var scope = serviceProvider.CreateAsyncScope();

        var dispatcher = scope.ServiceProvider
            .GetRequiredService<IApplicationEventDispatcher>();

        var applicationEvent = new TestApplicationEvent(Guid.NewGuid());

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => dispatcher.DispatchAsync(applicationEvent));

        // Assert
        Assert.Null(subsequentHandler.ReceivedEvent);
    }

    [Fact]
    public async Task DispatchAsync_ShouldPropagateHandlerExceptionToPublisher()
    {
        // Arrange
        var throwingHandler = new ThrowingTestApplicationEventHandler();

        await using var serviceProvider = CreateServiceProvider(throwingHandler);
        await using var scope = serviceProvider.CreateAsyncScope();

        var dispatcher = scope.ServiceProvider
            .GetRequiredService<IApplicationEventDispatcher>();

        var applicationEvent = new TestApplicationEvent(Guid.NewGuid());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => dispatcher.DispatchAsync(applicationEvent));

        // Assert
        Assert.Equal(
            ThrowingTestApplicationEventHandler.ErrorMessage,
            exception.Message);
    }

    [Fact]
    public async Task DispatchAsync_ShouldPropagateCancellationTokenToHandlers()
    {
        // Arrange
        var handler = new CancellationTestApplicationEventHandler();

        await using var serviceProvider = CreateServiceProvider(handler);
        await using var scope = serviceProvider.CreateAsyncScope();

        var dispatcher = scope.ServiceProvider
            .GetRequiredService<IApplicationEventDispatcher>();

        var applicationEvent = new TestApplicationEvent(Guid.NewGuid());

        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        // Act
        await dispatcher.DispatchAsync(applicationEvent, cancellationToken);

        // Assert
        Assert.Equal(cancellationToken, handler.ReceivedCancellationToken);
    }

    [Fact]
    public async Task DispatchAsync_ShouldStopExecutingHandlersWhenCancellationOccurs()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();

        var firstHandler = new CancellingTestApplicationEventHandler(
            cancellationTokenSource);

        var secondHandler = new TestApplicationEventHandler();

        await using var serviceProvider = CreateServiceProvider(
            firstHandler,
            secondHandler);

        await using var scope = serviceProvider.CreateAsyncScope();

        var dispatcher = scope.ServiceProvider
            .GetRequiredService<IApplicationEventDispatcher>();

        var applicationEvent = new TestApplicationEvent(Guid.NewGuid());

        // Act
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => dispatcher.DispatchAsync(
                applicationEvent,
                cancellationTokenSource.Token));

        // Assert
        Assert.Null(secondHandler.ReceivedEvent);
    }
}
