using System.Threading;
using Cysharp.Threading.Tasks;

namespace HeroTower.Ads
{
    public static class RewardedAdsAwaiter
    {
        public static async UniTask<bool> ShowAsync(string placement, CancellationToken ct)
        {
            if (ManagerAds.ins == null)
                return true;

            var tcs = new UniTaskCompletionSource<bool>();

            ManagerAds.ins.ShowRewarded(success =>
            {
                tcs.TrySetResult(success);
            }, placement);

            return await tcs.Task.AttachExternalCancellation(ct);
        }
    }
}