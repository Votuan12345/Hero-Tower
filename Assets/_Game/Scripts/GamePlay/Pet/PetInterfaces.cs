using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HeroTower.Pet
{
    public interface IPetEnterTalent
    {
        bool RunsEveryPhase { get; }
        UniTask RunAsync(PetEnterContext ctx, IPetActor actor, CancellationToken ct);
    }

    public interface IPetKillRewardBonus
    {
        int BonusPerKill { get; }
    }

    public interface IPetDeathGuard
    {
        bool CanGuard { get; }
        void Consume();
    }

    // Pet tự diễn màn hồi sinh; gọi revive() đúng 1 lần ở thời điểm hero sống lại.
    public interface IPetReviveShow
    {
        UniTask PlayReviveAsync(PetReviveContext ctx, IPetActor actor, System.Action revive, CancellationToken ct);
    }

    public interface IPetSneakShotGuard { }

    public interface IPetTrapShooter { }

    public interface IPetAmbushGuard { }

    public interface IPetActor
    {
        Vector3 Position { get; }
        Vector3 BlockPoint { get; }
        float VisualScale { get; }
        void FaceTarget(Vector3 worldPos);
        void MoveToGuardPosition(Vector3 worldPos);
        // heightAboveGround: pet cách mặt đất bao nhiêu ở worldPos (để đặt bóng); bản không có = độ cao bay thường.
        void MoveToGuardPosition(Vector3 worldPos, float heightAboveGround);
        void PlayMoveLoop();
        void SetHidden(bool hidden);
        UniTask PlayAnimAsync(PetAnimRole role, CancellationToken ct, System.Action onHit = null,
            System.Action<string> onEvent = null);
        Vector3 GetBonePoint(string bone, Vector2 localOffset);
        bool HasAnimEvent(PetAnimRole role, string eventName);
        void PlayFeedback(PetMomentFeedback feedback);
        UniTask ShootAsync(Vector3 target, CancellationToken ct);
        void ShowPlayerGain(int amount);
        void ShowEnemyLoss(Entities.EnemyEntity enemy, int amount);
        void ShowBlock();
    }
}
