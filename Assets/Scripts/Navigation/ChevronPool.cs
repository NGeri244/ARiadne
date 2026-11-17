using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class ChevronPool : MonoBehaviour
{
    public const int MaxSize = 16;
    const float FloorLiftMeters = 0.02f;
    const float MinSegmentSqr = 0.0001f;

    [SerializeField] Transform prefab;
    [SerializeField] Transform graphSpace;
    [SerializeField] Transform container;

    ObjectPool<Transform> pool;
    readonly Transform[] active = new Transform[MaxSize];
    int activeCount;

    void Awake()
    {
        if (container == null)
            container = transform;

        pool = new ObjectPool<Transform>(
            CreateInstance,
            OnGet,
            OnRelease,
            OnDestroyInstance,
            collectionCheck: false,
            defaultCapacity: MaxSize,
            maxSize: MaxSize);

        var warmed = new Transform[MaxSize];
        for (int i = 0; i < MaxSize; i++)
            warmed[i] = pool.Get();
        for (int i = 0; i < MaxSize; i++)
            pool.Release(warmed[i]);
    }

    // Places one chevron per segment midpoint, reusing the chevrons that are already visible.
    public void Show(IReadOnlyList<Vector3> localPoints)
    {
        int used = 0;
        if (pool != null && graphSpace != null && localPoints != null)
        {
            for (int i = 0; i + 1 < localPoints.Count && used < MaxSize; i++)
            {
                Vector3 a = graphSpace.TransformPoint(localPoints[i]);
                Vector3 b = graphSpace.TransformPoint(localPoints[i + 1]);
                Vector3 flat = b - a;
                flat.y = 0f;
                if (flat.sqrMagnitude < MinSegmentSqr)
                    continue;

                if (used == activeCount)
                {
                    active[activeCount] = pool.Get();
                    activeCount++;
                }

                Vector3 mid = (a + b) * 0.5f;
                mid.y += FloorLiftMeters;
                active[used].SetPositionAndRotation(mid, Quaternion.LookRotation(flat, Vector3.up));
                used++;
            }
        }

        ReleaseFrom(used);
    }

    public void Hide()
    {
        ReleaseFrom(0);
    }

    void ReleaseFrom(int index)
    {
        for (int i = index; i < activeCount; i++)
        {
            if (active[i] != null && pool != null)
                pool.Release(active[i]);
            active[i] = null;
        }

        if (activeCount > index)
            activeCount = index;
    }

    Transform CreateInstance()
    {
        Transform instance = Instantiate(prefab, container);
        instance.gameObject.SetActive(false);
        return instance;
    }

    static void OnGet(Transform instance)
    {
        instance.gameObject.SetActive(true);
    }

    static void OnRelease(Transform instance)
    {
        instance.gameObject.SetActive(false);
    }

    static void OnDestroyInstance(Transform instance)
    {
        if (instance != null)
            Destroy(instance.gameObject);
    }
}
