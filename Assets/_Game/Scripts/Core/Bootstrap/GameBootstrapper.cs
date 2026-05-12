using HeroTower.Map;
using HeroTower.Player;
using UnityEngine;

namespace HeroTower.Dev
{
    public class GameBootstrapper : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private string startNodeId;
        [SerializeField] private int startPower = 10;

        private void Start()
        {
            if (player == null)
            {
                Debug.LogError("[GameBootstrapper] PlayerController is not assigned.");
                return;
            }

            if (MapController.Current == null)
            {
                Debug.LogError("[GameBootstrapper] MapController.Current is null. Make sure MapController exists in the scene.");
                return;
            }

            var startNode = MapController.Current.GetNodeById(startNodeId);
            if (startNode == null)
            {
                Debug.LogError($"[GameBootstrapper] Start node '{startNodeId}' was not found in MapController.");
                return;
            }

            player.Initialize(startNode, startPower);
        }
    }
}
