using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class ObjectPool<T> where T : class
{
    private readonly Queue<T> inactivePool = new();
    private readonly Func<T> createFunc;
    private readonly Action<T> onGet;
    private readonly Action<T> onRelease;
    private readonly Action<T> onDestroy;

    private readonly int maxSize;
    private readonly bool isUnityObject;
    private readonly Transform parent;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private readonly HashSet<T> activeObjects = new();
#endif

    /// <summary>
    /// Number of inactive objects currently in pool.
    /// </summary>
    public int CountInactive => inactivePool.Count;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public int CountActive => activeObjects.Count;
    public int CountAll => CountInactive + CountActive;
#endif

    #region Constructors

    /// <summary>
    /// Create pool from prefab (GameObject or Component).
    /// </summary>
    public ObjectPool(
        T prefab,
        Transform parent = null,
        int prewarm = 0,
        Action<T> onGet = null,
        Action<T> onRelease = null,
        Action<T> onDestroy = null,
        int maxSize = 10000)
    {
        if (prefab == null)
            throw new ArgumentNullException(nameof(prefab));

        this.parent = parent;
        this.onGet = onGet;
        this.onRelease = onRelease;
        this.onDestroy = onDestroy;
        this.maxSize = maxSize;

        isUnityObject = prefab is GameObject || prefab is Component;

        if (!isUnityObject)
            throw new ArgumentException("Prefab constructor only supports GameObject or Component.");

        createFunc = () =>
        {
            GameObject go;

            if (prefab is GameObject pGo)
                go = UnityEngine.Object.Instantiate(pGo, parent);
            else
                go = UnityEngine.Object.Instantiate(
                    ((Component)(object)prefab).gameObject, parent);

            if (typeof(T) == typeof(GameObject))
                return go as T;

            return go.GetComponent<T>();
        };

        Prewarm(prewarm);
    }

    /// <summary>
    /// Create pool from factory method (pure C# object).
    /// </summary>
    public ObjectPool(
        Func<T> factoryMethod,
        int prewarm = 0,
        Action<T> onGet = null,
        Action<T> onRelease = null,
        Action<T> onDestroy = null,
        int maxSize = int.MaxValue)
    {
        createFunc = factoryMethod ?? throw new ArgumentNullException(nameof(factoryMethod));
        this.onGet = onGet;
        this.onRelease = onRelease;
        this.onDestroy = onDestroy;
        this.maxSize = maxSize;

        isUnityObject = false;

        Prewarm(prewarm);
    }

    #endregion

    #region Core API

    public T Get()
    {
        T obj = inactivePool.Count > 0
            ? inactivePool.Dequeue()
            : CreateNew();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!activeObjects.Add(obj))
        {
            Debug.LogError(
                $"[ObjectPool<{typeof(T).Name}>] Object already active. Pool corruption detected.");
        }
#endif

        SetActive(obj, true);
        onGet?.Invoke(obj);
        return obj;
    }

    public void Release(T obj)
    {
        if (obj == null)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.LogWarning($"[ObjectPool<{typeof(T).Name}>] Release(null) ignored.");
#endif
            return;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!activeObjects.Remove(obj))
        {
            Debug.LogError(
                $"[ObjectPool<{typeof(T).Name}>] Double release or foreign object detected.");
            return;
        }
#endif

        if (inactivePool.Count >= maxSize)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.LogWarning(
                $"[ObjectPool<{typeof(T).Name}>] MaxSize exceeded ({maxSize}). Destroying object.");
#endif
            DestroyObject(obj);
            return;
        }

        onRelease?.Invoke(obj);
        SetActive(obj, false);
        inactivePool.Enqueue(obj);
    }

    #endregion

    #region Pool Management

    public void Prewarm(int count)
    {
        if (count <= 0)
            return;

        if (count > maxSize)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.LogWarning(
                $"[ObjectPool<{typeof(T).Name}>] Prewarm clamped to maxSize ({maxSize}).");
#endif
            count = maxSize;
        }

        for (int i = 0; i < count; i++)
        {
            var obj = CreateNew();
            SetActive(obj, false);
            inactivePool.Enqueue(obj);
        }
    }

    public void Clear()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (activeObjects.Count > 0)
        {
            Debug.LogWarning(
                $"[ObjectPool<{typeof(T).Name}>] Clearing pool while {activeObjects.Count} objects are still active.");
            activeObjects.Clear();
        }
#endif

        foreach (var obj in inactivePool)
        {
            DestroyObject(obj);
        }

        inactivePool.Clear();
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public void ReleaseAllActive()
    {
        var temp = new List<T>(activeObjects);
        foreach (var obj in temp)
        {
            Release(obj);
        }
    }
#endif

    public void Dispose()
    {
        Clear();
    }

    #endregion

    #region Internal Helpers

    private T CreateNew()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        try
        {
            return createFunc();
        }
        catch (Exception e)
        {
            Debug.LogError(
                $"[ObjectPool<{typeof(T).Name}>] Failed to create object.\n{e}");
            throw;
        }
#else
        return createFunc();
#endif
    }

    private void DestroyObject(T obj)
    {
        if (obj == null)
            return;

        onDestroy?.Invoke(obj);

        if (!isUnityObject)
            return;

        if (obj is Component comp)
            UnityEngine.Object.Destroy(comp.gameObject);
        else if (obj is GameObject go)
            UnityEngine.Object.Destroy(go);
    }

    private void SetActive(T obj, bool active)
    {
        if (!isUnityObject || obj == null)
            return;

        if (obj is Component comp)
            comp.gameObject.SetActive(active);
        else if (obj is GameObject go)
            go.SetActive(active);
    }

    #endregion
}
