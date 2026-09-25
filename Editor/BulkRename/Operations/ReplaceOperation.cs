using JetBrains.Annotations;
using MikesMagicToolbox.BulkRename.Utilities;
using UnityEngine.UIElements;

namespace MikesMagicToolbox.BulkRename.Operations
{
    [UsedImplicitly]
    public class ReplaceOperation : IRenameOperation
    {
        private string _findText = string.Empty;
        private string _replaceText = string.Empty;

        public void ResetOperation()
        {
        }

        public string ExecuteOperation(string input)
        {
            return this._findText.Length == 0 ? input : input.Replace(this._findText, this._replaceText);
        }

        public VisualElement BuildEditorPanel(out Button removeButton)
        {
            VisualElement template = RenameUITemplates.BuildOperationBase("ReplaceOperation", out VisualElement operationContainer, out removeButton);

            var findInput = new TextField("Find");
            var replaceInput = new TextField("Replace");

            findInput.SetValueWithoutNotify(this._findText);
            replaceInput.SetValueWithoutNotify(this._replaceText);

            operationContainer.Add(findInput);
            operationContainer.Add(replaceInput);

            findInput.RegisterValueChangedCallback(evt => this._findText = evt.newValue);
            replaceInput.RegisterValueChangedCallback(evt => this._replaceText = evt.newValue);

            return template;
        }
    }
}