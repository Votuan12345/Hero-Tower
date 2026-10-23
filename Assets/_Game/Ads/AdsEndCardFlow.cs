using System;
using UnityEngine;

/// <summary>
/// EndCard cho Inter: Max đóng xong, nếu Native Inter đã sẵn sàng thì hiện tiếp Native.
/// Lớp phủ đen che game từ lúc show Max (nếu Native đã sẵn sàng) tới khi Native đóng.
/// Không có Max → ManagerAds tự hiện Native như cũ, không qua flow này. Reward không dùng.
/// </summary>
public class AdsEndCardFlow
{
    // Native không bắn Opened trong khoảng này → huỷ, kết thúc luồng (tránh kẹt isAdsShowing).
    public const float OpenTimeoutSec = 3f;

    private enum State
    {
        Idle,
        MaxShowing,
        WaitingNativeOpen,
        NativeShowing,
    }

    private readonly GameObject _overlay;
    private readonly Func<bool> _isNativeReady;
    private readonly Action _showNative;
    private readonly Action _abortNative;

    private State _state;
    private float _waitTime;

    public bool IsActive => _state != State.Idle;

    public AdsEndCardFlow(GameObject overlay, Func<bool> isNativeReady, Action showNative, Action abortNative)
    {
        _overlay = overlay;
        _isNativeReady = isNativeReady;
        _showNative = showNative;
        _abortNative = abortNative;
        SetOverlay(false);
    }

    // Gọi ngay trước khi show Inter Max.
    public void Arm()
    {
        _state = State.MaxShowing;
        if (IsNativeReady())
            SetOverlay(true);
        Debug.Log("[EndCard] Armed");
    }

    // Gọi khi Inter Max đóng. true = đang hiện Native, ManagerAds giữ isAdsShowing và chưa hiện banner.
    public bool TryShowAfterMax()
    {
        if (_state != State.MaxShowing)
            return false;

        if (!IsNativeReady())
        {
            Debug.Log("[EndCard] Native not ready, skip");
            Reset();
            return false;
        }

        SetOverlay(true);
        _state = State.WaitingNativeOpen;
        _waitTime = 0f;
        Debug.Log("[EndCard] Showing Native after Max");
        _showNative?.Invoke();
        return true;
    }

    public void NotifyNativeOpened()
    {
        if (_state == State.WaitingNativeOpen)
            _state = State.NativeShowing;
    }

    // Native đóng / show lỗi (cũng được gọi khi Native hiện riêng, lúc đó flow đang Idle → bỏ qua).
    public void NotifyNativeFinished()
    {
        if (_state != State.WaitingNativeOpen && _state != State.NativeShowing)
            return;

        Debug.Log("[EndCard] Native finished");
        Reset();
    }

    // Max hiển thị lỗi.
    public void Cancel()
    {
        if (_state == State.Idle)
            return;

        Debug.Log("[EndCard] Cancel");
        Reset();
    }

    public void Tick(float unscaledDeltaTime)
    {
        if (_state != State.WaitingNativeOpen)
            return;

        _waitTime += unscaledDeltaTime;
        if (_waitTime < OpenTimeoutSec)
            return;

        Debug.LogWarning("[EndCard] Native did not open in time, abort");
        Reset();
        _abortNative?.Invoke();
    }

    public void Dispose() => Reset();

    private bool IsNativeReady() => _isNativeReady != null && _isNativeReady();

    private void Reset()
    {
        _state = State.Idle;
        _waitTime = 0f;
        SetOverlay(false);
    }

    private void SetOverlay(bool on)
    {
        if (_overlay != null && _overlay.activeSelf != on)
            _overlay.SetActive(on);
    }
}
