using JetBrains.Annotations;
using MikesMagicToolbox.BulkRename.Utilities;
using UnityEngine.UIElements;

namespace MikesMagicToolbox.BulkRename.Operations
{
    [UsedImplicitly]
    public class AddPrefix : IRenameOperation
    {
        private string _prefix = string.Empty;

        public void ResetOperation()
        {
        }

        public string ExecuteOperation(string input)
        {
            return this._prefix + input;
        }

        public VisualElement BuildEditorPanel(out Button removeButton)
        {
            VisualElement template = RenameUITemplates.BuildOperationBase("Add Prefix Operation", out VisualElement operationContainer, out removeButton);

            var prefixInput = new TextField("Prefix");
            prefixInput.SetValueWithoutNotify(this._prefix);

            operationContainer.Add(prefixInput);

            prefixInput.RegisterValueChangedCallback(evt => this._prefix = evt.newValue);

            return template;
        }
    }
}