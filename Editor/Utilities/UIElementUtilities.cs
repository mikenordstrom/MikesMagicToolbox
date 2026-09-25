using UnityEngine.UIElements;

namespace MikesMagicToolbox.Utilities
{
    public static class UIElementUtilities
    {
        public static void RecursivelyHideLabels(VisualElement element)
        {
            foreach (VisualElement child in element.Children())
            {
                if (child is Label)
                {
                    child.style.display = DisplayStyle.None;
                }
                else
                {
                    RecursivelyHideLabels(child);
                }
            }
        }
    }
}