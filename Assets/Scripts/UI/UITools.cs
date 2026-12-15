using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class UITools
{
    public static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeep(root.GetChild(i), name);
            if (found != null) return found;
        }

        return null;
    }

    public static Transform FindPath(Transform root, string path)
    {
        if (root == null || string.IsNullOrEmpty(path)) return null;

        Transform current = root;
        string[] parts = path.Split('/');

        for (int i = 0; i < parts.Length; i++)
        {
            if (current == null) return null;

            Transform next = current.Find(parts[i]);
            if (next == null) next = FindDeep(current, parts[i]);

            current = next;
        }

        return current;
    }

    public static TextMeshProUGUI FindText(Transform root, string name)
    {
        Transform found = FindDeep(root, name);
        return found != null ? found.GetComponent<TextMeshProUGUI>() : null;
    }

    public static TextMeshProUGUI Text(Transform root, string path)
    {
        Transform found = FindPath(root, path);
        return found != null ? found.GetComponent<TextMeshProUGUI>() : null;
    }

    public static Image FindImage(Transform root, string name)
    {
        Transform found = FindDeep(root, name);
        return found != null ? found.GetComponent<Image>() : null;
    }

    public static Image ImageAt(Transform root, string path)
    {
        Transform found = FindPath(root, path);
        return found != null ? found.GetComponent<Image>() : null;
    }

    public static Button FindButton(Transform root, string name)
    {
        Transform found = FindDeep(root, name);
        return found != null ? found.GetComponent<Button>() : null;
    }

    public static Button ButtonAt(Transform root, string path)
    {
        Transform found = FindPath(root, path);
        if (found == null) return null;

        Button button = found.GetComponent<Button>();
        if (button == null) button = found.GetComponentInChildren<Button>(true);

        return button;
    }

    public static RectTransform FindRect(Transform root, string name)
    {
        return FindDeep(root, name) as RectTransform;
    }

    public static RectTransform RectAt(Transform root, string path)
    {
        return FindPath(root, path) as RectTransform;
    }

    public static Slider FindSlider(Transform root, string name)
    {
        Transform found = FindDeep(root, name);
        return found != null ? found.GetComponent<Slider>() : null;
    }

    public static Slider SliderAt(Transform root, string path)
    {
        Transform found = FindPath(root, path);
        return found != null ? found.GetComponent<Slider>() : null;
    }
}
