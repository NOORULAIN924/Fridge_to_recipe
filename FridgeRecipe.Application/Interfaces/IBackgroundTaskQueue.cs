namespace FridgeRecipe.Application.Interfaces;

public interface IBackgroundTaskQueue
{
    ValueTask QueueAsync(
        Func<IServiceProvider, CancellationToken, ValueTask> workItem,
        CancellationToken cancellationToken = default);
}
