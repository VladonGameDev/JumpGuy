using System;
using UnityEngine;
using UnityEngine.UI;

public class UIPanelRegistry : MonoBehaviour
{
    [Serializable]
    public class PanelBinding
    {
        public UIPanelType type = UIPanelType.None;
        public Button trigger;
    }

    public PanelBinding[] bindings;
    public UIPanel[] panels;

    private readonly System.Collections.Generic.List<UIPanel> opened = new System.Collections.Generic.List<UIPanel>();

    void Awake()
    {
        InitializeAll();
        WireTriggers();
        EnsurePressAnimation();
    }

    void InitializeAll()
    {
        if (panels == null) return;

        for (int i = 0; i < panels.Length; i++)
        {
            UIPanel panel = panels[i];
            if (panel == null) continue;

            panel.Initialize();
            panel.CloseImmediate();
        }
    }

    void WireTriggers()
    {
        if (bindings == null) return;

        for (int i = 0; i < bindings.Length; i++)
        {
            PanelBinding binding = bindings[i];
            if (binding == null || binding.trigger == null) continue;
            if (binding.type == UIPanelType.None) continue;

            UIPanelType captured = binding.type;
            binding.trigger.onClick.AddListener(() => Toggle(captured));
        }
    }

    void EnsurePressAnimation()
    {
        Button[] all = GetComponentsInChildren<Button>(true);
        for (int i = 0; i < all.Length; i++)
        {
            // Выключенные кнопки (например, неактивная аватарка) не должны
            // получать анимацию нажатия — иначе они снова становятся живыми.
            if (!all[i].enabled || !all[i].interactable) continue;

            if (all[i].GetComponent<UIButtonPress>() == null) all[i].gameObject.AddComponent<UIButtonPress>();
        }
    }

    public UIPanel Get(UIPanelType type)
    {
        if (panels == null) return null;

        for (int i = 0; i < panels.Length; i++)
        {
            if (panels[i] != null && panels[i].panelType == type) return panels[i];
        }

        return null;
    }

    public void Toggle(UIPanelType type)
    {
        UIPanel panel = Get(type);
        if (panel == null) return;

        if (panel.IsOpen) Close(type);
        else Open(type);
    }

    public void Open(UIPanelType type)
    {
        UIPanel panel = Get(type);
        if (panel == null) return;

        CloseAll();
        panel.Open();
        if (!opened.Contains(panel)) opened.Add(panel);
    }

    public void Close(UIPanelType type)
    {
        UIPanel panel = Get(type);
        if (panel == null) return;

        if (opened.Contains(panel)) opened.Remove(panel);
        panel.Close();
    }

    public void CloseAll()
    {
        for (int i = opened.Count - 1; i >= 0; i--)
        {
            if (opened[i] != null) opened[i].Close();
        }

        opened.Clear();
    }

    public bool IsAnyOpen()
    {
        for (int i = 0; i < opened.Count; i++)
        {
            if (opened[i] != null && opened[i].IsOpen) return true;
        }

        return false;
    }
}
