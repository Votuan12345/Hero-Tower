using System.Collections;
using System.Collections.Generic;
using HeroTower.Core;
using Sirenix.OdinInspector;
using UnityEngine;

public class Test : MonoBehaviour
{
    [Button("Check Time")]
    private void G()
    {
        var t = System.DateTime.Now.TimeOfDay;
        Debug.Log(t);
    }

    private void TestEvenBus()
    {
        EventBus<PlayerEvent>.Subscribe(OnPlayerEvent);
    }
    
    void OnPlayerEvent(PlayerEvent evt)
    {
        if (evt.Action == "Died")
            Debug.Log($"Player {evt.PlayerId} died!");
    }
}

public struct PlayerEvent
{
    public string Action;
    public int PlayerId;
}
