using Cysharp.Threading.Tasks;
using DG.Tweening;
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class RewardCollector : MonoBehaviour
{
    [Header("Spawn setup")]
    [SerializeField] private Transform spawnParent;
    [SerializeField] private Transform spawnOrigin;
    [SerializeField] private float flyDuration = 0.5f;

    [Header("Random offset (world space)")]
    [SerializeField] private float minX = -0.5f;
    [SerializeField] private float maxX = 0.5f;
    [SerializeField] private float minY = -0.5f;
    [SerializeField] private float maxY = 0.5f;

    [Header("Timing")]
    [SerializeField] private float spawnStaggerDelay = 0.05f;
    [SerializeField] private float collectStaggerDelay = 0.05f;

    private readonly List<RewardValue> activeRewards = new List<RewardValue>();

    // Events
    public event Action OnAllRewardsCollected;
    public event Action<int> OnRewardCollected;

    public async UniTask CollectRewards(RectTransform target, int amount, RewardValue prefab)
    {
        var cts = this.GetCancellationTokenOnDestroy();

        CleanupActiveRewards();

        if (amount <= 0 || prefab == null || target == null)
        {
            Debug.LogWarning("CollectRewards: Invalid parameters");
            return;
        }

        if (spawnParent == null || spawnOrigin == null)
        {
            Debug.LogError("CollectRewards: Missing spawn references");
            return;
        }

        try
        {
            int spawnCount = Mathf.Min(amount, 10);
            int baseValue = amount / spawnCount;
            int remainder = amount % spawnCount;

            var values = new List<int>(spawnCount);
            for (int i = 0; i < spawnCount; i++)
            {
                values.Add(baseValue);
            }

            for (int r = 0; r < remainder; r++)
            {
                values[r]++;
            }

            Shuffle(values);

            // Spawn rewards
            var spawnTasks = new List<UniTask>();
            for (int i = 0; i < spawnCount; i++)
            {
                var reward = Instantiate(prefab, spawnParent);
                reward.Value = values[i];

                // Random position
                float x = spawnOrigin.position.x + Random.Range(minX, maxX);
                float y = spawnOrigin.position.y + Random.Range(minY, maxY);
                reward.transform.position = new Vector3(x, y, 0);

                // Punch animation
                spawnTasks.Add(
                    reward.transform
                        .DOPunchPosition(new Vector3(0, 10, 0), Random.Range(0.2f, 0.5f))
                        .SetLink(reward.gameObject)
                        .SetEase(Ease.InOutElastic)
                        .ToUniTask()
                );

                activeRewards.Add(reward);

                // Stagger spawn
                await UniTask.Delay(TimeSpan.FromSeconds(spawnStaggerDelay), cancellationToken: cts);
            }

            await UniTask.WhenAll(spawnTasks).AttachExternalCancellation(cts);

            await MoveRewardsToTarget(target, cts);
        }
        catch (OperationCanceledException)
        {
            CleanupActiveRewards();
            Debug.Log("CollectRewards cancelled");
        }
        catch (Exception ex)
        {
            Debug.LogError($"CollectRewards error: {ex.Message}");
            CleanupActiveRewards();
        }
    }

    private async UniTask MoveRewardsToTarget(Transform target, System.Threading.CancellationToken ct)
    {
        var moveTasks = new List<UniTask>();

        for (int i = 0; i < activeRewards.Count; i++)
        {
            var reward = activeRewards[i];
            if (reward != null)
            {
                moveTasks.Add(MoveSingleReward(reward, target, i * collectStaggerDelay, ct));
            }
        }

        await UniTask.WhenAll(moveTasks).AttachExternalCancellation(ct);

        activeRewards.Clear();
        OnAllRewardsCollected?.Invoke();
    }

    private async UniTask MoveSingleReward(RewardValue reward, Transform target, float delay, System.Threading.CancellationToken ct)
    {
        if (reward == null) return;

        int rewardValue = reward.Value;

        try
        {
            await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: ct);

            if (reward == null || target == null) return;

            await reward.transform
                .DOMove(target.position, flyDuration)
                .SetLink(reward.gameObject)
                .SetEase(Ease.InBack)
                .ToUniTask()
                .AttachExternalCancellation(ct);

            if (reward != null)
            {
                Destroy(reward.gameObject);
            }

            if (target == null) return;

            target.DOKill(complete: true);

            // Punch scale effect
            await target
                .DOPunchScale(new Vector3(0.3f, 0.3f, 0.3f), 0.15f, 5, 0.5f)
                .SetLink(target.gameObject)
                .SetUpdate(true)
                .ToUniTask()
                .AttachExternalCancellation(ct);

            OnRewardCollected?.Invoke(rewardValue);
        }
        catch (OperationCanceledException)
        {
            if (reward != null)
            {
                Destroy(reward.gameObject);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"MoveSingleReward error: {ex.Message}");
        }
    }

    private void CleanupActiveRewards()
    {
        foreach (var reward in activeRewards)
        {
            if (reward != null)
            {
                Destroy(reward.gameObject);
            }
        }
        activeRewards.Clear();
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private void OnDestroy()
    {
        CleanupActiveRewards();
    }
}