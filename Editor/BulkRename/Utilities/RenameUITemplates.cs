using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace MikesMagicToolbox.BulkRename.Utilities
{
    public static class RenameUITemplates
    {
        private const string RemoveButtonName = "RemoveButton";
        private const string OperationContentName = "OperationContent";

        public static VisualElement BuildOperationBase(string name, out VisualElement operationContainer, out Button removeButton)
        {
            var root = new VisualElement();
            var container = new VisualElement();
            var title = new Label(name);
            removeButton = new ToolbarButton() {name = RemoveButtonName, text = "X"};
            operationContainer = new VisualElement {name = OperationContentName};

            container.style.flexDirection = new StyleEnum<FlexDirection>(FlexDirection.Row);
            container.style.minHeight = 20f;
            container.style.justifyContent = new StyleEnum<Justify>(Justify.SpaceBetween);

            removeButton.style.borderLeftWidth = 0;
            removeButton.style.borderRightWidth = 0;
            removeButton.style.borderTopWidth = 0;
            removeButton.style.borderBottomWidth = 0;
            
            container.Add(title);
            container.Add(removeButton);

            root.style.flexGrow = 1f;
            root.style.marginBottom = 10f;

            var separator = new VisualElement();
            separator.style.height = 2f;
            separator.style.backgroundColor = new StyleColor(Color.black);
            separator.style.marginBottom = 5f;
            
            root.Add(separator);
            root.Add(container);
            root.Add(operationContainer);

            return root;
        }
    }
}