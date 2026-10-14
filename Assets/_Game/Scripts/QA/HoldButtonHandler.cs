using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;
using UnityEngine.EventSystems;

public class HoldButtonHandler : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler,
    IPointerExitHandler
{
    private System.Action _onTick;
    private float         _holdDelay;
    private float         _holdInterval;

    private CancellationTokenSource _cts;
    private bool _isHolding;

    public void Init(System.Action onTick, float holdDelay, float holdInterval)
    {
        _onTick       = onTick;
        _holdDelay    = holdDelay;
        _holdInterval = holdInterval;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _onTick?.Invoke(); 
        StartHold();
    }

    public void OnPointerUp(PointerEventData eventData)   => StopHold();
    public void OnPointerExit(PointerEventData eventData) => StopHold();

    private void StartHold()
    {
        StopHold();
        _cts = new CancellationTokenSource();
        HoldLoop(_cts.Token).Forget();
    }

    private void StopHold()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    private async UniTaskVoid HoldLoop(CancellationToken token)
    {
        try
        {
            await UniTask.Delay(
                System.TimeSpan.FromSeconds(_holdDelay),
                cancellationToken: token);
            
            while (true)
            {
                _onTick?.Invoke();
                await UniTask.Delay(
                    System.TimeSpan.FromSeconds(_holdInterval),
                    cancellationToken: token);
            }
        }
        catch (System.OperationCanceledException) { }
    }

    private void OnDisable() => StopHold();
    private void OnDestroy() => StopHold();
}