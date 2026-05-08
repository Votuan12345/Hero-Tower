using System.Collections;
using System.Collections.Generic;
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
}
