using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class ThemeDotSlot : MonoBehaviour
{
    [SerializeField] private Image filledImage;
    [SerializeField] private Image emptyImage;
    [SerializeField] private float animDuration = 0.2f;
    
    public void SetFilled(bool filled, bool animate = false)
    {
        if(filledImage == null || emptyImage == null)
            return;
        
        if(filledImage.gameObject.activeSelf != filled)
            filledImage.gameObject.SetActive(filled);
        
        if(emptyImage.gameObject.activeSelf == filled)
            emptyImage.gameObject.SetActive(!filled);

        if (animate && filled)
        {
            transform.DOKill();
            transform
                .DOPunchScale(Vector3.one * 0.4f, animDuration, vibrato: 5)
                .SetUpdate(true);
        }
    }

    private void OnDestroy() => transform.DOKill();
}