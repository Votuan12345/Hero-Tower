using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HeroTower.Pet
{
    [CreateAssetMenu(fileName = "Pet_FrostFox", menuName = "HeroTower/Pet/Frost Fox")]
    public class FrostFoxPetSO : PetDataSO
    {
        [Min(0)] public int powerBonus = 10;

        [Header("Roar")]
        public string mouthBone = "fox_head_4";
        public Vector2 mouthOffset;
        public string breathEvent = "roar_start";
        [Tooltip("Spawn ở miệng, trục +X hướng về hero.")]
        public GameObject breathVfx;
        public GameObject snowFlyVfx;
        [Tooltip("Rung / SFX lúc breathEvent (bắt đầu gầm).")]
        public PetMomentFeedback breathFeedback = new() { hitEvent = "" };
        [Min(0f)] public float snowFlyDuration = 0.25f;

        [Header("Shield")]
        public GameObject shieldFormVfx;
        [Range(0f, 1f)] public float shieldStartScale = 0.3f;
        [Min(0f)] public float shieldFormDuration = 0.85f;
        [Tooltip("Lúc roar_end: khiên co vào tâm hero trong khoảng này rồi mới vỡ + cộng sức mạnh.")]
        [Min(0f)] public float shieldCollapseDuration = 0.25f;
        public GameObject shieldCompleteVfx;
        [Tooltip("Rung / SFX lúc khiên vỡ và cộng sức mạnh.")]
        public PetMomentFeedback burstFeedback = new() { hitEvent = "" };

        public override PetTalent CreateTalent() => new FrostFoxTalent(this);
    }

    public static class FrostShieldScale
    {
        public static float Evaluate(float elapsed, float duration, float startScale)
            => duration <= 0f ? 1f : Mathf.Lerp(startScale, 1f, elapsed / duration);

        public static float Collapse(float elapsed, float duration)
        {
            if (duration <= 0f) return 0f;

            float t = Mathf.Clamp01(elapsed / duration);
            return 1f - t * t;
        }
    }

    // Phần hình ảnh của tiếng gầm, dùng chung cho talent và scene preview.
    public sealed class FrostRoarVfx
    {
        private readonly FrostFoxPetSO _data;
        private readonly Renderer _sortingReference;
        private readonly float _breathScale;
        private readonly CancellationTokenSource _growCts = new();
        private GameObject _shield;

        public FrostRoarVfx(FrostFoxPetSO data, Renderer sortingReference, float breathScale = 1f)
        {
            _data = data;
            _sortingReference = sortingReference;
            _breathScale = breathScale;
        }

        public void Breath(Vector3 mouth, Vector3 target, CancellationToken ct)
        {
            var breath = PetVfx.Scale(PetVfx.Spawn(_data.breathVfx, mouth, Quaternion.FromToRotation(Vector3.right, target - mouth)), _breathScale);
            PetVfx.MatchSorting(breath, _sortingReference);
            PetVfx.FlyAsync(_data.snowFlyVfx, mouth, target, _data.snowFlyDuration, ct, _sortingReference, _breathScale)
                .SuppressCancellationThrow().Forget();

            if (_shield != null || _data.shieldFormVfx == null || _growCts.IsCancellationRequested) return;

            _shield = Object.Instantiate(_data.shieldFormVfx, target, Quaternion.identity);
            PetVfx.MatchSorting(_shield, _sortingReference);
            GrowAsync(_shield.transform, _growCts.Token).Forget();
        }

        public async UniTask CollapseAsync(Vector3 target, CancellationToken ct)
        {
            _growCts.Cancel();
            if (_shield != null)
            {
                var shield = _shield.transform;
                var from = shield.localScale;
                for (float t = 0f; t < _data.shieldCollapseDuration; t += Time.deltaTime)
                {
                    if (shield == null) break;
                    shield.localScale = from * FrostShieldScale.Collapse(t, _data.shieldCollapseDuration);
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                }
            }

            Dispose();
            PetVfx.MatchSorting(PetVfx.Spawn(_data.shieldCompleteVfx, target), _sortingReference);
        }

        public void Dispose()
        {
            _growCts.Cancel();
            if (_shield != null) Object.Destroy(_shield);
            _shield = null;
        }

        private async UniTaskVoid GrowAsync(Transform shield, CancellationToken ct)
        {
            var baseScale = shield.localScale;
            for (float t = 0f; ; t += Time.deltaTime)
            {
                if (shield == null) return;
                shield.localScale = baseScale * FrostShieldScale.Evaluate(t, _data.shieldFormDuration, _data.shieldStartScale);
                if (await UniTask.Yield(PlayerLoopTiming.Update, ct).SuppressCancellationThrow()) return;
            }
        }
    }

    public class FrostFoxTalent : PetTalent, IPetEnterTalent
    {
        private readonly FrostFoxPetSO _data;

        public FrostFoxTalent(FrostFoxPetSO data) : base(data) => _data = data;

        public bool RunsEveryPhase => false;

        public async UniTask RunAsync(PetEnterContext ctx, IPetActor actor, CancellationToken ct)
        {
            var player = ctx.Player;
            if (player == null) return;

            actor.FaceTarget(player.transform.position);
            actor.HasAnimEvent(PetAnimRole.Skill, _data.breathEvent);

            var vfx = new FrostRoarVfx(_data, player.SpineAnimator != null ? player.SpineAnimator.MainRenderer : null, actor.VisualScale);
            var burst = UniTask.CompletedTask;
            try
            {
                await actor.PlayAnimAsync(PetAnimRole.Skill, ct,
                    onHit: () => burst = BurstAsync(vfx, actor, player, ct).Preserve(),
                    onEvent: name =>
                    {
                        if (name != _data.breathEvent) return;
                        actor.PlayFeedback(_data.breathFeedback);
                        vfx.Breath(actor.GetBonePoint(_data.mouthBone, _data.mouthOffset), player.GetCenterPosition(), ct);
                    });
                await burst;
            }
            finally
            {
                vfx.Dispose();
            }
        }

        private async UniTask BurstAsync(FrostRoarVfx vfx, IPetActor actor, Player.PlayerController player, CancellationToken ct)
        {
            await vfx.CollapseAsync(player.GetCenterPosition(), ct);
            actor.PlayFeedback(_data.burstFeedback);
            player.SetPower(player.CurrentPower + _data.powerBonus);
            actor.ShowPlayerGain(_data.powerBonus);
        }
    }
}
