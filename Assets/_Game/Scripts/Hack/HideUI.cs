using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Hack
{
    public class HideUI : MonoBehaviour
    {
        [SerializeField] private Button hideButton;
        [SerializeField] private List<GameObject> objectsToHide;
        
        private bool isHide;

        private void Start()
        {
            if (ManagerAds.ins == null || !ManagerAds.ins.isMarketing)
            {
                gameObject.SetActive(false);
                return;
            }
            
            isHide = true;
            hideButton.onClick.AddListener(OnClickHideButton);
        }

        private void OnClickHideButton()
        {
            foreach (GameObject gachaObject in objectsToHide)
            {
                gachaObject.SetActive(!isHide);
            }
            
            isHide = !isHide;
        }
    }
}
