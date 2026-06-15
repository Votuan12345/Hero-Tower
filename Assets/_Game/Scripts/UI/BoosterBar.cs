using System.Collections.Generic;
using HeroTower.Booster;
using HeroTower.Core;
using HeroTower.Events;
using UnityEngine;

public class BoosterBar : MonoBehaviour
{
    [SerializeField] private BoosterDatabaseSO database;
    [SerializeField] private List<BoosterSlot> slots; 
    
    private void OnEnable()
    {
        EventBus<LevelStartedEvent>.Subscribe(OnLevelStarted);
    }

    private void OnDisable()
    {
        EventBus<LevelStartedEvent>.Unsubscribe(OnLevelStarted);
    }
    
    private void OnLevelStarted(LevelStartedEvent evt)
    {
        var allBoosters = database.GetAll();
        for (int i = 0; i < slots.Count; i++)
        {
            if (i >= allBoosters.Count) { slots[i].gameObject.SetActive(false); continue; }
            slots[i].gameObject.SetActive(true);
            slots[i].Setup(allBoosters[i], evt.LevelId);
        }
    }

    public void SetInteractable(bool interactable, int indexSlots = 0)
    {
        if (indexSlots >= slots.Count) return;
        
        slots[indexSlots].SetInteractable(interactable);
    }
}
