using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class ThemeDotSlot : MonoBehaviour
{
    [SerializeField] private float animDuration = 0.2f;
    
    public void SetFilled(bool filled, bool animate = false)
    {
        if(gameObject.activeSelf != filled)
            gameObject.SetActive(filled);

        if (animate && filled)
        {
            transform.DOKill();
            transform
                .DOPunchScale(Vector3.one * 0.4f, animDuration, vibrato: 5)
                .SetUpdate(true);
        }
    }

    private void OnDisable()
    {
        transform.DOKill();
        transform.localScale = Vector3.one;
    }

    private void OnDestroy() => transform.DOKill();
}