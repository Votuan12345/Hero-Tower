using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Map
{
    [Serializable]
    public class MapNodeData
    {
        public string id;
        public Vector3 localPosition;
        public List<string> neighborIds = new();
    }
}
