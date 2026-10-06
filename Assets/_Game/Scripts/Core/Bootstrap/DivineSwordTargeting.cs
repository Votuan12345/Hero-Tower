using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Booster
{
    public class DivineSwordTargeting : MonoBehaviour
    {
        [Header("References")] 
        [SerializeField] private Transform swordModel;
        [SerializeField] private GameObject vfxSword;
        [SerializeField] private GameObject vfxGround;
        [SerializeField] private SpriteRenderer swordSpriteRenderer;
        
        [Header("Animation")] 
        [SerializeField] private float swordModelY = 9f;
        [SerializeField] private float flyOffsetY = 2.5f;
        [SerializeField] private float fallOffsetY = -4.25f;
        [SerializeField] private float swordFlyDuration = 0.2f;
        [Tooltip("Thời gian kiếm lơ lửng ở đỉnh trước khi rơi (anticipation).")]
        [SerializeField, Min(0f)] private float swordHangDuration = 0.1f;
        [SerializeField] private float swordFallDuration = 0.2f;
        [SerializeField] private Ease swordFallEase = Ease.InExpo;
        [Tooltip("Thời gian kiếm cắm trên đất trước khi mờ dần.")]
        [SerializeField] private float delayBeforeFade = 0.35f;
        [SerializeField] private float fadeSwordDuration = 0.2f;
        [SerializeField] private float vfxSwordDuration = 1f;
        [SerializeField] private float vfxGroundDuration = 3f;
        [SerializeField] private float vfxGroundDelay = 0f;
        
        private Tween _moveTween;
        private Tween _swordTween;
        private Tween _fadeTween;

        public Vector3 SwordWorldPosition => swordModel != null ? swordModel.position : transform.position;

        public void SetSwordAlpha(float alpha)
        {
            if (swordSpriteRenderer == null) return;

            _fadeTween?.Kill();
            Color c = swordSpriteRenderer.color;
            c.a = alpha;
            swordSpriteRenderer.color = c;
        }

        // Kiếm relic (Last Resort): hiện dần 0 → 1.
        public async UniTask FadeInAsync(float duration, CancellationToken token)
        {
            if (swordSpriteRenderer == null) return;

            _fadeTween?.Kill();
            _fadeTween = swordSpriteRenderer.DOFade(1f, duration);
            await _fadeTween.ToUniTask(cancellationToken: token);
        }

        public void Show(Vector3 playerPos)
        {
            StopTween();

            transform.position = playerPos;
            transform.localScale = Vector3.one;

            if (swordModel != null)
            {
                ShowDivineSwordTween();
            }
            
            gameObject.SetActive(true);
            if(vfxSword != null && vfxSword.activeSelf)  vfxSword.SetActive(false);
            if(vfxGround != null && vfxGround.activeSelf) vfxGround.SetActive(false);
        }

        public void Hide()
        {
            StopTween();
            
            gameObject.SetActive(false);
            if(vfxSword != null && vfxSword.gameObject.activeSelf) vfxSword.SetActive(false);
            if(vfxGround != null && vfxGround.activeSelf) vfxGround.SetActive(false);
        }

        public void TweenToEnemy(Vector3 enemyPos, float duration)
        {
            _moveTween?.Kill();

            _moveTween = transform
                .DOMove(enemyPos, duration)
                .SetEase(Ease.OutQuad)
                .SetUpdate(false);
        }

        public void ReturnToPlayer(Vector3 playerPos)
        {
            ResetDivineSwordOffsetY();
            
            _moveTween?.Kill();
            
            _moveTween = transform
                .DOMove(playerPos, 0.1f)
                .SetEase(Ease.OutQuad)
                .SetUpdate(false);
        }

        public void UpdateDivineSwordOffsetY(float offsetY)
        {
            if(offsetY <= 0f) return;
            
             if (swordModel != null)
             {
                 Vector3 pos = swordModel.localPosition;
                 pos.y = offsetY;
                 swordModel.localPosition = pos;
             }
        }

        private void ResetDivineSwordOffsetY()
        {
            if (swordModel != null)
            {
                Vector3 pos = swordModel.localPosition;
                pos.y = swordModelY;
                swordModel.localPosition = pos;
            }
        }
        
        private void ShowDivineSwordTween()
        {
            swordModel.gameObject.SetActive(true);
            swordModel.localPosition = new Vector3(0f, swordModelY, 0f);
            ResetColorModel();

            _swordTween = swordModel.DOLocalMoveY(swordModelY + 1f, 0.8f)
                                    .SetEase(Ease.InOutSine)
                                    .SetLoops(-1, LoopType.Yoyo);                  
        }

        public async UniTask PlayDivineSwordAsync(MapNode targetNode, CancellationToken token)
        {
            if(swordModel == null) return;
            
            _swordTween?.Kill();

            _swordTween = swordModel.DOLocalMoveY(swordModelY + flyOffsetY, swordFlyDuration)
                .SetEase(Ease.OutQuad);

            await _swordTween.ToUniTask(cancellationToken: token);

            _swordTween?.Kill();

            if (swordHangDuration > 0f)
                await UniTask.Delay(System.TimeSpan.FromSeconds(swordHangDuration), cancellationToken: token);

            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxSwordBooster);
            
            var worldPos = targetNode.transform.position;
            Vector3 localPos = swordModel.InverseTransformPoint(worldPos);
            
            _swordTween = swordModel.DOLocalMoveY(localPos.y + fallOffsetY, swordFallDuration)
                            .SetEase(swordFallEase);
                            
            await _swordTween.ToUniTask(cancellationToken: token);
        }

        public async UniTask PlayDisableSwordAsync(CancellationToken token)
        {
            if (swordModel == null) return;
            
            await UniTask.Delay(System.TimeSpan.FromSeconds(delayBeforeFade), cancellationToken: token);
            
            _swordTween?.Kill();
            _swordTween = swordSpriteRenderer.DOFade(0f, fadeSwordDuration);
            
            await _swordTween.ToUniTask(cancellationToken: token);
            
            DisableSwordModel();
            ResetColorModel();
        }
        
        public void DisableSwordModel()
        {
            swordModel.gameObject.SetActive(false);
            swordModel.localPosition = new Vector3(0f, swordModelY, 0f);
        }

        public async UniTask PlayerSwordVFXAsync(CancellationToken token)
        {
            if (vfxSword == null) return;
            vfxSword.SetActive(true);
            
            await UniTask.Delay(System.TimeSpan.FromSeconds(vfxSwordDuration), cancellationToken: token);
            
            vfxSword.SetActive(false);
        }

        public async UniTask PlayerGroundVfxAsync(CancellationToken token)
        {
            if (vfxGroundDelay > 0f)
                await UniTask.Delay(System.TimeSpan.FromSeconds(vfxGroundDelay), cancellationToken: token);
            vfxGround.SetActive(true);
            await  UniTask.Delay(System.TimeSpan.FromSeconds(vfxGroundDuration), cancellationToken: token);
            vfxGround.SetActive(false);
        }

        private void ResetColorModel()
        {
            Color a = swordSpriteRenderer.color;
            a.a = 1f;
            swordSpriteRenderer.color = a;
        }
        
        private void StopTween()
        {
            _moveTween?.Kill();
            _moveTween = null;

            _swordTween?.Kill();
            _swordTween = null;

            _fadeTween?.Kill();
            _fadeTween = null;
        }

        private void OnDisable()
        {
            StopTween();
        }
    }
}