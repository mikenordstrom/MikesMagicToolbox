using JetBrains.Annotations;
using MikesMagicToolbox.BulkRename.Utilities;
using UnityEngine.UIElements;

namespace MikesMagicToolbox.BulkRename.Operations
{
    [UsedImplicitly]
    public class AddSuffix : IRenameOperation
    {
        private string _suffix = string.Empty;

        public void ResetOperation()
        {
        }

        public string ExecuteOperation(string input)
        {
            return input + this._suffix;
        }

        public VisualElement BuildEditorPanel(out Button removeButton)
        {
            VisualElement template = RenameUITemplates.BuildOperationBase("Add Suffix Operation", out VisualElement operationContainer, out removeButton);

            var suffixInput = new TextField("Suffix");
            suffixInput.SetValueWithoutNotify(this._suffix);

            operationContainer.Add(suffixInput);

            suffixInput.RegisterValueChangedCallback(evt => this._suffix = evt.newValue);

            return template;
        }
    }
}