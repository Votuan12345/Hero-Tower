using UnityEngine;

namespace Adverty5.Examples
{
    public class AdBannerRotation : MonoBehaviour
    {
        public float Speed = 15;

        private void Update()
        {
            transform.Rotate(Vector3.up, Speed * Time.deltaTime);
        }
    }
}
