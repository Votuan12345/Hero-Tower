using UnityEngine;

public interface ICharacterActor
{
    bool IsPlayer { get; set; }
    Transform Transform { get; }
    StateMachine Fsm { get; }
}
