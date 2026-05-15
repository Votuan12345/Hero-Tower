using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class RotateEffect : MonoBehaviour
{
    [SerializeField] private float rotateDuration = 5f;
    [SerializeField] private Vector3 rotateDirection = new Vector3(0f, 0f, 360f);
    
    private Tween _rotateTween;
    
    private void Rotate()
    {
        transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        
        _rotateTween?.Kill();
        _rotateTween = transform
            .DORotate(rotateDirection, rotateDuration, RotateMode.FastBeyond360)
            .SetEase(Ease.Linear)
            .SetUpdate(true)
            .SetLoops(-1, LoopType.Restart);
    }

    private void OnEnable()
    {
        Rotate();
    }

    private void OnDisable()
    {
        _rotateTween?.Kill();
    }
}
