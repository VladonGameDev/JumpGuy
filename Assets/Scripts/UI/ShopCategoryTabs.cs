using UnityEngine;
using UnityEngine.UI;

public class ShopCategoryTabs : MonoBehaviour
{
    [System.Serializable]
    public class Category
    {
        public Button tab;
        public GameObject normalVisual;
        public GameObject focusVisual;
        public GameObject[] sectionObjects;
    }

    public Category[] categories;
    public int defaultIndex = 0;

    private int currentIndex = -1;

    void Awake()
    {
        if (categories == null || categories.Length == 0) return;

        for (int i = 0; i < categories.Length; i++)
        {
            Category category = categories[i];
            if (category == null || category.tab == null) continue;

            int captured = i;
            category.tab.onClick.RemoveAllListeners();
            category.tab.onClick.AddListener(() => Select(captured));
        }

        Select(defaultIndex);
    }

    public void Select(int index)
    {
        if (categories == null || index < 0 || index >= categories.Length) return;

        currentIndex = index;

        for (int i = 0; i < categories.Length; i++)
        {
            Category category = categories[i];
            if (category == null) continue;

            bool active = i == index;

            if (category.focusVisual != null) category.focusVisual.SetActive(active);
            if (category.normalVisual != null) category.normalVisual.SetActive(!active);

            if (category.sectionObjects == null) continue;

            for (int j = 0; j < category.sectionObjects.Length; j++)
            {
                if (category.sectionObjects[j] == null) continue;
                category.sectionObjects[j].SetActive(active);
            }
        }
    }

    public int CurrentIndex { get { return currentIndex; } }
}
