using UnityEngine;
using UnityEngine.UI;

public class BottomNavBar : MonoBehaviour
{
    public enum NavTarget
    {
        None = 0,
        Shop = 1,
        Inventory = 2
    }

    [System.Serializable]
    public class NavEntry
    {
        public Button button;
        public GameObject normalVisual;
        public GameObject focusVisual;
        public NavTarget target = NavTarget.None;
    }

    public NavEntry[] entries;
    public UIPanelRegistry registry;
    public NavTarget initialTarget = NavTarget.Shop;

    private NavTarget current = NavTarget.None;

    void Awake()
    {
        if (registry == null) registry = FindObjectOfType<UIPanelRegistry>();

        if (entries != null)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                NavEntry entry = entries[i];
                if (entry == null || entry.button == null) continue;

                NavTarget captured = entry.target;
                entry.button.onClick.RemoveAllListeners();
                entry.button.onClick.AddListener(() => Activate(captured));
            }
        }

        ApplyVisuals(initialTarget);
    }

    void OnEnable()
    {
        ApplyVisuals(initialTarget);
    }

    public void Activate(NavTarget target)
    {
        if (target == NavTarget.None) return;

        ApplyVisuals(target);

        if (registry == null) registry = FindObjectOfType<UIPanelRegistry>();
        if (registry == null) return;

        registry.Open(target == NavTarget.Shop ? UIPanelType.Shop : UIPanelType.Inventory);
    }

    public void ApplyVisuals(NavTarget target)
    {
        current = target;
        if (entries == null) return;

        for (int i = 0; i < entries.Length; i++)
        {
            NavEntry entry = entries[i];
            if (entry == null) continue;

            bool active = entry.target == target && target != NavTarget.None;
            if (entry.focusVisual != null) entry.focusVisual.SetActive(active);
            if (entry.normalVisual != null) entry.normalVisual.SetActive(!active);
        }
    }

    public NavTarget Current { get { return current; } }
}
