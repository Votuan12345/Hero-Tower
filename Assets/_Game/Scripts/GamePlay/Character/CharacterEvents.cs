using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CharacterEvents : MonoBehaviour
{
    private ICharacterActor actor;

    public virtual void Init(ICharacterActor actor)
    {
        this.actor = actor;
    }
    
    public virtual void OnMoveSfx()
    {
        if (!actor.IsPlayer) return;
        //AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxMove, 0.9f);
    }
}
