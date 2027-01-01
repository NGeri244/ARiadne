using UnityEngine;

public class MotionHook : MonoBehaviour
{
    public virtual void OnMotionComplete(int token)
    {
    }
}

public class UiMotion : MonoBehaviour
{
    // Every chevron can animate at once, with room left for the HUD.
    public const int Capacity = ChevronPool.MaxSize + 8;

    public static UiMotion Current { get; private set; }

    [SerializeField] AnimationCurve curve;

    readonly Slot[] slots = new Slot[Capacity];
    int running;

    void Awake()
    {
        if (curve == null || curve.length == 0)
            curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        for (int i = 0; i < Capacity; i++)
            slots[i] = new Slot();
    }

    void OnEnable()
    {
        Current = this;
    }

    void OnDisable()
    {
        if (Current == this)
            Current = null;
    }

    void Update()
    {
        if (running == 0)
            return;

        float delta = Time.unscaledDeltaTime;
        for (int i = 0; i < Capacity; i++)
        {
            Slot slot = slots[i];
            if (!slot.active)
                continue;

            slot.elapsed += delta;
            float u = slot.duration <= 0f ? 1f : Mathf.Clamp01(slot.elapsed / slot.duration);
            float eased = curve.Evaluate(u);
            Apply(slot, eased);
            if (u >= 1f)
                Finish(slot);
        }

        // Counted after the loop because a completion hook can start a new animation in a slot already visited.
        running = 0;
        for (int i = 0; i < Capacity; i++)
        {
            if (slots[i].active)
                running++;
        }
    }

    public void Play(RectTransform rect, Vector2 toPosition, CanvasGroup group, float toAlpha, GameObject deactivate, MotionHook hook, int token, float duration)
    {
        Slot slot = Reserve(rect != null ? rect.transform : null);
        slot.active = true;
        slot.elapsed = 0f;
        slot.duration = duration;
        slot.rect = rect;
        slot.move = rect != null;
        slot.fromPosition = rect != null ? rect.anchoredPosition : Vector2.zero;
        slot.toPosition = toPosition;
        slot.group = group;
        slot.fade = group != null;
        slot.fromAlpha = group != null ? group.alpha : 1f;
        slot.toAlpha = toAlpha;
        slot.scaleTarget = null;
        slot.scale = false;
        slot.deactivate = deactivate;
        slot.hook = hook;
        slot.token = token;
        running++;
    }

    public void PlayScale(Transform target, Vector3 toScale, float duration)
    {
        PlayScale(target, toScale, duration, null, 0);
    }

    public void PlayScale(Transform target, Vector3 toScale, float duration, MotionHook hook, int token)
    {
        if (target == null)
            return;

        Slot slot = Reserve(target);
        slot.active = true;
        slot.elapsed = 0f;
        slot.duration = duration;
        slot.rect = null;
        slot.move = false;
        slot.group = null;
        slot.fade = false;
        slot.scaleTarget = target;
        slot.scale = true;
        slot.fromScale = target.localScale;
        slot.toScale = toScale;
        slot.deactivate = null;
        slot.hook = hook;
        slot.token = token;
        running++;
    }

    public void Cancel(Transform target)
    {
        if (target == null)
            return;

        for (int i = 0; i < Capacity; i++)
        {
            Slot slot = slots[i];
            if (!slot.active)
                continue;

            bool sameRect = slot.rect != null && slot.rect.transform == target;
            bool sameScale = slot.scaleTarget == target;
            if (!sameRect && !sameScale)
                continue;

            slot.active = false;
            if (running > 0)
                running--;
        }
    }

    Slot Reserve(Transform target)
    {
        if (target != null)
        {
            for (int i = 0; i < Capacity; i++)
            {
                Slot slot = slots[i];
                if (!slot.active)
                    continue;

                bool sameRect = slot.rect != null && slot.rect.transform == target;
                bool sameScale = slot.scaleTarget == target;
                if (sameRect || sameScale)
                {
                    if (running > 0)
                        running--;
                    return slot;
                }
            }
        }

        for (int i = 0; i < Capacity; i++)
        {
            if (!slots[i].active)
                return slots[i];
        }

        if (slots[0].active && running > 0)
            running--;
        slots[0].active = false;
        return slots[0];
    }

    static void Apply(Slot slot, float eased)
    {
        if (slot.move && slot.rect != null)
            slot.rect.anchoredPosition = Vector2.LerpUnclamped(slot.fromPosition, slot.toPosition, eased);
        if (slot.fade && slot.group != null)
            slot.group.alpha = Mathf.LerpUnclamped(slot.fromAlpha, slot.toAlpha, eased);
        if (slot.scale && slot.scaleTarget != null)
            slot.scaleTarget.localScale = Vector3.LerpUnclamped(slot.fromScale, slot.toScale, eased);
    }

    static void Finish(Slot slot)
    {
        Apply(slot, 1f);
        slot.active = false;
        if (slot.group != null && slot.deactivate != null)
        {
            slot.group.blocksRaycasts = false;
            slot.group.interactable = false;
        }

        if (slot.deactivate != null)
            slot.deactivate.SetActive(false);
        if (slot.hook != null)
            slot.hook.OnMotionComplete(slot.token);
    }

    sealed class Slot
    {
        public bool active;
        public float elapsed;
        public float duration;
        public RectTransform rect;
        public bool move;
        public Vector2 fromPosition;
        public Vector2 toPosition;
        public CanvasGroup group;
        public bool fade;
        public float fromAlpha;
        public float toAlpha;
        public Transform scaleTarget;
        public bool scale;
        public Vector3 fromScale;
        public Vector3 toScale;
        public GameObject deactivate;
        public MotionHook hook;
        public int token;
    }
}
