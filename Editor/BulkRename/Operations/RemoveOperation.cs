using JetBrains.Annotations;
using MikesMagicToolbox.BulkRename.Utilities;
using UnityEngine.UIElements;

namespace MikesMagicToolbox.BulkRename.Operations
{
    [UsedImplicitly]
    public class RemoveOperation : IRenameOperation
    {
        private string _removeText = string.Empty;

        public void ResetOperation()
        {
        }

        public string ExecuteOperation(string input)
        {
            if (this._removeText.Length == 0)
            {
                return input;
            }

            return input.Replace(this._removeText, string.Empty);
        }

        public VisualElement BuildEditorPanel(out Button removeButton)
        {
            VisualElement template = RenameUITemplates.BuildOperationBase("Remove Operation", out VisualElement operationContainer, out removeButton);

            var removeInput = new TextField("Remove");
            removeInput.SetValueWithoutNotify(this._removeText);

            operationContainer.Add(removeInput);

            removeInput.RegisterValueChangedCallback(evt => this._removeText = evt.newValue);

            return template;
        }
    }
}