using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HeroTower.Level
{
    // Phần chạy đồng bộ (trước await đầu tiên) phải khoá HUD ở startValue,
    // vì caller cộng data ngay sau khi gọi và chỉ await ở cuối.
    public interface IRewardFlyPresenter
    {
        UniTask PlayCoinFlyAsync(int startValue, int amount, Vector3 worldPosition, CancellationToken ct);
        UniTask PlayKeyFlyAsync(int startValue, int amount, Vector3 worldPosition, CancellationToken ct);
    }
}
