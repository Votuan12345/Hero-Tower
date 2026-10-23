using UnityEngine;
public class Test : MonoBehaviour
{
    // Start is called before the first frame update
    [SerializeField] protected 
    void Start()
    {
        Debug.Log($"deviceName: {SystemInfo.deviceName}");
        Debug.Log($"deviceModel: {SystemInfo.deviceModel}");
        Debug.Log($"deviceType: {SystemInfo.deviceType}");
        Debug.Log($"deviceUniqueIdentifier: {SystemInfo.deviceUniqueIdentifier}");
        Debug.Log($"operatingSystem: {SystemInfo.operatingSystem}");
        Debug.Log($"operatingSystemFamily: {SystemInfo.operatingSystemFamily}");
        Debug.Log($"processorType: {SystemInfo.processorType}");
        Debug.Log($"processorCount: {SystemInfo.processorCount}");
        Debug.Log($"systemMemorySize: {SystemInfo.systemMemorySize}");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
