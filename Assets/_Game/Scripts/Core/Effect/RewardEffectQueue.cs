using Cysharp.Threading.Tasks;
using System;
using System.Threading;

public class RewardEffectQueue
{
    private readonly SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);

    /// <summary>
    /// Enqueue an async reward effect. Effects are executed sequentially.
    /// </summary>
    public async UniTask Enqueue(Func<UniTask> effect)
    {
        await semaphore.WaitAsync();

        try
        {
            await effect();
        }
        finally
        {
            semaphore.Release();
        }
    }
}
