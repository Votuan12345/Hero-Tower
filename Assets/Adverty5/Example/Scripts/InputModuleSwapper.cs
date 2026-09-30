using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(EventSystem))]
public class InputModuleSwapper : MonoBehaviour
{
    private void Awake()
    {
#if ENABLE_INPUT_SYSTEM && ADVERTY_USE_INPUT_SYSTEM
        AddNewInputSystemModule();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        AddLegacyImputModule();
#endif
#if !ENABLE_INPUT_SYSTEM
        RemoveNewInputSystemModule();
#endif
#if !ENABLE_LEGACY_INPUT_MANAGER
        RemoveLegacyInputModule();
#endif
    }

    private void AddLegacyImputModule()
    {
        if (gameObject.GetComponent<StandaloneInputModule>() == null)
        {
            gameObject.AddComponent<StandaloneInputModule>();
        }
    }

    private void AddNewInputSystemModule()
    {
#if ENABLE_INPUT_SYSTEM && ADVERTY_USE_INPUT_SYSTEM
        if (gameObject.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
        {
            gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
#endif
    }

    private void RemoveLegacyInputModule()
    {
        var legacyModule = gameObject.GetComponent<StandaloneInputModule>();
        if (legacyModule != null)
        {
            Destroy(legacyModule);
        }
    }

    private void RemoveNewInputSystemModule()
    {
        var type = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        if (type == null)
        {
            return;
        }

        var newInputModule = GetComponent(type);
        if (newInputModule != null)
        {
            Destroy(newInputModule);
        }
    }
}
