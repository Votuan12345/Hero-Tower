using DG.Tweening;
using UnityEngine;

namespace DOTweenIso
{
    public enum IsoDirection
    {
        Left,
        Right,
        Up,
        Down
    }
    
    public static class DoTweenIsoExtensions
    {
        private const float CellWidth = 0.8f;
        private const float CellHeight = 0.4f;

        private static readonly Vector2 IsoAxisX;
        private static readonly Vector2 IsoAxisY;

        static DoTweenIsoExtensions()
        {
            float halfW = CellWidth * 0.5f;
            float halfH = CellHeight * 0.5f;
            
            IsoAxisX = new Vector2(halfW, halfH).normalized;
            
            IsoAxisY = new Vector2(-halfW, halfH).normalized;
        }

        public static Tweener DOIsoMove(
            this Transform target,
            IsoDirection direction,
            float distance,
            float duration,
            Ease ease = Ease.OutQuad)
        {
            Vector2 dir = direction switch
            {
                IsoDirection.Left  => -IsoAxisX,
                IsoDirection.Right => IsoAxisX,
                IsoDirection.Up    => IsoAxisY,
                IsoDirection.Down  => -IsoAxisY,
                _ => Vector2.zero
            };

            Vector3 endPos = target.position + (Vector3)(dir * distance);

            return target
                .DOMove(endPos, duration)
                .SetEase(ease)
                .SetLink(target.gameObject);
        }

        public static Tweener DOIsoMoveLocal(this Transform target,
            IsoDirection direction,
            float distance,
            float duration,
            Ease ease = Ease.OutQuad)
        {
            Vector2 dir = direction switch
            {
                IsoDirection.Left  => -IsoAxisX,
                IsoDirection.Right => IsoAxisX,
                IsoDirection.Up    => IsoAxisY,
                IsoDirection.Down  => -IsoAxisY,
                _ => Vector2.zero
            };

            Vector3 endPos = target.localPosition + (Vector3)(dir * distance);

            return target
                .DOLocalMove(endPos, duration)
                .SetEase(ease)
                .SetLink(target.gameObject);
        }

        public static Tweener DOIsoMove(
            this Transform target,
            Vector3 startPos,
            IsoDirection direction,
            float distance,
            float duration,
            Ease ease = Ease.OutQuad)
        {
            Vector2 dir = direction switch
            {
                IsoDirection.Left  => -IsoAxisX,
                IsoDirection.Right => IsoAxisX,
                IsoDirection.Up    => IsoAxisY,
                IsoDirection.Down  => -IsoAxisY,
                _ => Vector2.zero
            };

            Vector3 endPos = startPos + (Vector3)(dir * distance);

            target.position = startPos;

            return target
                .DOMove(endPos, duration)
                .SetEase(ease)
                .SetLink(target.gameObject);
        }
    }
}