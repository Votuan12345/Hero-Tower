using System;
using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

public class MultiplierSliderUI : MonoBehaviour
    {
        [Header("Slots")]
        [SerializeField] private RectTransform[] slots;
        [SerializeField] private int[] multiplierValues; // same length as slots

        [Header("Indicator")]
        [SerializeField] private RectTransform indicator;

        [Header("Animation")]
        [SerializeField] private float sweepDuration = 2f; // one-way time (s)

        [Header("Juice")]
        [SerializeField] private float slotPunchStrength = 0.15f;
        [SerializeField] private float slotPunchDuration = 0.2f;

        public int CurrentMultiplier { get; private set; }
        public event Action<int> OnMultiplierChanged;

        private Tween _tween;
        private float _sliderT;
        private int _currentSlotIndex = -1;

        public void Play()
        {
            if (slots == null || slots.Length == 0 || indicator == null)
                return;

            if (multiplierValues == null || multiplierValues.Length != slots.Length)
            {
                Debug.LogWarning("[MultiplierSliderUI] multiplierValues length mismatch.");
                return;
            }

            _sliderT = 0f;
            _currentSlotIndex = -1;

            _tween?.Kill();

            UpdateIndicatorPosition();
            CheckSlotChanged();

            _tween = DOTween
                .To(
                    () => _sliderT,
                    x =>
                    {
                        _sliderT = x;
                        UpdateIndicatorPosition();
                        CheckSlotChanged();
                    },
                    slots.Length - 1f,
                    sweepDuration
                )
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }

        public void Stop()
        {
            _tween?.Kill();
            _tween = null;
            ResetSlotScales();
        }

        /// <summary>
        /// Hides every slot, then returns a sequence that pops them in one by one.
        /// Caller owns the sequence (SetUpdate / await / kill).
        /// </summary>
        public Sequence CreateSlotsIntro(float stagger, float slotDuration)
        {
            var seq = DOTween.Sequence();
            if (slots == null) return seq;

            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot == null) continue;

                slot.DOKill();
                slot.localScale = Vector3.zero;
                seq.Insert(i * stagger, slot.DOScale(Vector3.one, slotDuration).SetEase(Ease.OutBack));
            }

            return seq;
        }

        private void PunchSlot(int idx)
        {
            if (slots == null || idx < 0 || idx >= slots.Length || slots[idx] == null) return;

            var slot = slots[idx];
            slot.DOKill(true);
            slot.localScale = Vector3.one;
            slot.DOPunchScale(Vector3.one * slotPunchStrength, slotPunchDuration, vibrato: 4)
                .SetUpdate(true)
                .SetLink(slot.gameObject);
        }

        private void ResetSlotScales()
        {
            if (slots == null) return;

            foreach (var slot in slots)
            {
                if (slot == null) continue;
                slot.DOKill();
                slot.localScale = Vector3.one;
            }
        }

        private void UpdateIndicatorPosition()
        {
            if (slots == null || slots.Length < 2 || indicator == null)
                return;

            RectTransform indicatorParent = indicator.parent as RectTransform;
            if (indicatorParent == null)
                return;

            int lower = Mathf.FloorToInt(_sliderT);
            lower = Mathf.Clamp(lower, 0, slots.Length - 1);

            int upper = Mathf.Min(lower + 1, slots.Length - 1);
            float t = _sliderT - lower;

            float lowerX = GetSlotXInIndicatorParent(slots[lower], indicatorParent);
            float upperX = GetSlotXInIndicatorParent(slots[upper], indicatorParent);

            float x = Mathf.Lerp(lowerX, upperX, t);

            Vector2 pos = indicator.anchoredPosition;
            pos.x = x;              
            indicator.anchoredPosition = pos; 
        }

        private float GetSlotXInIndicatorParent(RectTransform slot, RectTransform indicatorParent)
        {
            Vector3 worldPos = slot.position;
            Vector3 localPos = indicatorParent.InverseTransformPoint(worldPos);
            return localPos.x;
        }

        private void CheckSlotChanged()
        {
            int idx = Mathf.Clamp(Mathf.RoundToInt(_sliderT), 0, slots.Length - 1);
            if (idx == _currentSlotIndex) return;

            _currentSlotIndex = idx;
            PunchSlot(idx);

            if (multiplierValues != null && idx < multiplierValues.Length)
            {
                CurrentMultiplier = multiplierValues[idx];
                OnMultiplierChanged?.Invoke(CurrentMultiplier);
            }
        }

        private void OnDisable() => Stop();
        private void OnDestroy() => Stop();
        
        #if UNITY_EDITOR
        [Button("Set Multiplier Text In Slots")]
        private void SetMutiplierTextInSlots()
        {
            if (slots == null || multiplierValues == null)
            {
                Debug.Log("Slots or multiplier values not set.");
                return;
            }
            
            if(slots.Length != multiplierValues.Length)
            {
                Debug.Log("Slots and multiplier values length mismatch.");
                return;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].gameObject.name = "Slot_" + multiplierValues[i];
                var txt = slots[i].gameObject.GetComponentInChildren<TextMeshProUGUI>();
                txt.SetText("×" + multiplierValues[i]);
            }
        }
        #endif 
    }