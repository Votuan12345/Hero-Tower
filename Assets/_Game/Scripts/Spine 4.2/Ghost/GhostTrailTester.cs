using Sirenix.OdinInspector;
using UnityEngine;

namespace GhostTrail
{
    public sealed class GhostTrailTester : MonoBehaviour
    {
        [SerializeField] private GhostTrailController ghostTrail;
        [SerializeField] private bool autoMove;
        [SerializeField] private float speed = 5f;
        
        [Title("Debug")]

        [Button(ButtonSizes.Large)]
        private void StartTrail()
        {
            ghostTrail.StartTrail();
        }

        [Button(ButtonSizes.Large)]
        private void StopTrail()
        {
            ghostTrail.StopTrail();
        }

        [Button(ButtonSizes.Large)]
        private void SpawnGhost()
        {
            ghostTrail.SpawnGhost();
        }

        [Button(ButtonSizes.Large)]
        private void Spawn10Ghosts()
        {
            for (int i = 0; i < 10; i++)
            {
                ghostTrail.SpawnGhost();
            }
        }
        
        private void Update()
        {
            if (!autoMove)
                return;

            transform.position += Vector3.right * speed * Time.deltaTime;
        }
    }
}