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

    public bool Suppressed { get; private set; }

    public void SetSuppressed(bool value)
    {
        Suppressed = value;
        if (value)
            Hide();
    }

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
        if (!Suppressed && pool != null && graphSpace != null && localPoints != null)
        {
            for (int i = 0; i + 1 < localPoints.Count && used < MaxSize; i++)
            {
                Vector3 a = graphSpace.TransformPoint(localPoints[i]);
                Vector3 b = graphSpace.TransformPoint(localPoints[i + 1]);
                Vector3 flat = b - a;
                flat.y = 0f;
                if (flat.sqrMagnitude < MinSegmentSqr)
                    continue;

                bool spawned = used == activeCount;
                if (spawned)
                {
                    active[activeCount] = pool.Get();
                    active[activeCount].localScale = Vector3.zero;
                    activeCount++;
                    if (UiMotion.Current != null)
                        UiMotion.Current.PlayScale(active[used], Vector3.one, 0.2f);
                    else
                        active[used].localScale = Vector3.one;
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
            {
                if (UiMotion.Current != null)
                    UiMotion.Current.Cancel(active[i]);
                active[i].localScale = Vector3.one;
                pool.Release(active[i]);
            }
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
