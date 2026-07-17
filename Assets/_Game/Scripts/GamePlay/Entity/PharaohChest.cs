using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using DOTweenIso;
using Sirenix.OdinInspector;
using UnityEngine;

public class PharaohChest : MonoBehaviour
{
    [SerializeField] private Transform target;

    private Vector3 _originPosition;
    private bool _isCachePosition = false;

    private Tween _moveTween;

    private void Awake()
    {
        CachePosition();
    }

    [Button("Tween ISO")]
    public Tween Animation(IsoDirection dir = IsoDirection.Down, float distance = 5f, float duration = 0.5f,
        Ease ease = Ease.OutQuad, Action callback = null)
    {
        CachePosition();
        StopTween();

        var trans = this.target != null ? this.target : transform;

        _moveTween = trans.DOIsoMove(dir, distance, duration, ease)
            .OnComplete(() => callback?.Invoke());

        return _moveTween;
    }

    public void ResetPosition()
    {
        transform.position = _originPosition;
    }

    public void StopTween()
    {
        if (_moveTween != null)
        {
            _moveTween.Kill();
            _moveTween = null;
        }
    }

    private void CachePosition()
    {
        if (_isCachePosition) return;
        _isCachePosition = true;

        _originPosition = transform.position;
    }

    private void OnDisable()
    {
        StopTween();
    }
}