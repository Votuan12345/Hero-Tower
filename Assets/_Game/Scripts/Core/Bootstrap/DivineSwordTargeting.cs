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

        [Header("Animation")] 
        [SerializeField] private float swordModelY = 5f;
        [SerializeField] private float moveDuration = 0.25f;
        [SerializeField] private float swordFallDuration = 0.4f;
        [SerializeField] private float vfxDuration = 1f;
        
        private Vector3 _playerPosition;
        private Tween _moveTween;
        private Tween _swordTween;
        
        public void Show(Vector3 playerPos)
        {
            _playerPosition = playerPos;
            transform.position = playerPos;
            transform.localScale = Vector3.one;

            if (swordModel != null)
            {
                swordModel.gameObject.SetActive(true);
                swordModel.localPosition = new Vector3(0f, swordModelY, 0f);
            }
            
            gameObject.SetActive(true);
            if(vfxSword != null && vfxSword.gameObject.activeSelf)  vfxSword.SetActive(false);
        }

        public void Hide()
        {
            _moveTween?.Kill();
            _swordTween?.Kill();
            
            gameObject.SetActive(false);
            if(vfxSword != null && vfxSword.gameObject.activeSelf) vfxSword.SetActive(false);
        }

        public void TweenToEnemy(Vector3 enemyPos, float duration)
        {
            _moveTween?.Kill();

            _moveTween = transform
                .DOMove(enemyPos, duration)
                .SetEase(Ease.OutQuad)
                .SetUpdate(false);
        }

        public void ReturnToPlayer()
        {
            _moveTween?.Kill();

            _moveTween = transform
                .DOMove(_playerPosition, 0.1f)
                .SetEase(Ease.OutQuad)
                .SetUpdate(false);
        }
        
        public async UniTask PlayDivineSwordAsync(MapNode targetNode, CancellationToken token)
        {
            if(swordModel == null) return;
            
            _swordTween?.Kill();
            _swordTween = swordModel.DOMoveY(targetNode.transform.position.y, swordFallDuration)
                            .SetEase(Ease.InCubic);
                            
            await _swordTween.ToUniTask(cancellationToken: token);
            
            swordModel.gameObject.SetActive(false);
            swordModel.localPosition = new Vector3(0f, swordModelY, 0f);
        }

        public async UniTask PlayerSwordVFXAsync(CancellationToken token)
        {
            if (vfxSword == null) return;
            vfxSword.SetActive(true);
            
            await UniTask.Delay(System.TimeSpan.FromSeconds(vfxDuration), cancellationToken: token);
            
            vfxSword.SetActive(false);
        }

        private void OnDestroy()
        {
            _moveTween?.Kill();
            _swordTween?.Kill();
        }
    }
}