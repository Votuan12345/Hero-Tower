using Cysharp.Threading.Tasks;
using HeroTower.Map;
using System;
using System.Threading;
using TMPro;
using UnityEngine;

namespace HeroTower.Entities
{
    public class PrincessEntity : BaseEntity
    {
        [SerializeField] PrincessSpineAnimator _spineAnimator;

        [Header("Help Me Box")]
        [SerializeField] private GameObject helpMeBox;
        [SerializeField] private TextMeshPro helpMeText;

        [SerializeField, Min(0.01f)] private float helpBoxVisibleDuration = 2f;
        [SerializeField, Min(0.01f)] private float helpBoxHiddenDuration = 2f;

        private CancellationTokenSource _helpBoxCts;

        public override EntityType EntityType => EntityType.Princess;
        public override int Power => 0;

        public void Initialize(PrincessDataSO data, MapNode node, float stopOffsetOverride = -1f)
        {
            base.Initialize(data, stopOffsetOverride);
            _spineAnimator.Init();
            MapController.Current?.RegisterEntity(node, this);

            helpMeText.SetText("Help Me!");
            StartHelpBoxCycle();
        }

        public override void SetOrderSorting(int order)
        {
            base.SetOrderSorting(order);
            _spineAnimator?.SetOrderSorting(order);
        }

        public override void SetFacing(bool faceRight)
        {
            base.SetFacing(!faceRight);
            helpMeText.rectTransform.localScale = new Vector3(faceRight ? -1f : 1f, 1f, 1f);
        }

        public void PlayScaredLoop()
        {
            _spineAnimator?.PlayScaredLoop();
        }

        public void PlayCrySfx()
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfx_princess_cry);
        }

        public void PlayDanceLoop()
        {
            StopHelpBoxCycle();

            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfx_princess_happy);
            _spineAnimator?.ResetMainSkeleton();
            _spineAnimator?.PlayDanceLoop();
        }
        
        public UniTask PlayDieAsync(CancellationToken ct)
        {
            StopHelpBoxCycle();

            return _spineAnimator != null ? _spineAnimator.PlayDie(ct) : UniTask.CompletedTask;
        }
            

        public override void OnRemoved()
        {
            StopHelpBoxCycle();
            base.OnRemoved();
        }

        protected override void OnDisable()
        {
            StopHelpBoxCycle();
            base.OnDisable();
        }

        private void StartHelpBoxCycle()
        {
            StopHelpBoxCycle();

            if (helpMeBox == null) return;

            _helpBoxCts = new CancellationTokenSource();
            PlayHelpBoxBlinkLoopAsync(_helpBoxCts.Token).Forget();
        }

        private void StopHelpBoxCycle()
        {
            _helpBoxCts?.Cancel();
            _helpBoxCts?.Dispose();
            _helpBoxCts = null;

            if (helpMeBox != null)
                helpMeBox.SetActive(false);
        }

        private async UniTaskVoid PlayHelpBoxBlinkLoopAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    helpMeBox.SetActive(true);
                    await UniTask.Delay(TimeSpan.FromSeconds(helpBoxVisibleDuration), cancellationToken: ct);

                    helpMeBox.SetActive(false);
                    await UniTask.Delay(TimeSpan.FromSeconds(helpBoxHiddenDuration), cancellationToken: ct);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }
    }
}
