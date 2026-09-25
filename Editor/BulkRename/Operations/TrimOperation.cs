using MikesMagicToolbox.BulkRename.Utilities;
using UnityEngine.UIElements;

namespace MikesMagicToolbox.BulkRename.Operations
{
    public class TrimOperation : IRenameOperation
    {
        private int _trimAfter;
        private int _trimBefore;

        public void ResetOperation()
        {
        }

        public string ExecuteOperation(string input)
        {
            int prefixTrimAmount = this._trimBefore > input.Length ? input.Length : this._trimBefore;
            string prefixTrim = input.Substring(prefixTrimAmount, input.Length - prefixTrimAmount);

            int suffixTrimAmount = this._trimAfter > prefixTrim.Length ? prefixTrim.Length : this._trimAfter;
            string suffixTrim = prefixTrim.Substring(0, prefixTrim.Length - suffixTrimAmount);
            return suffixTrim;
        }

        public VisualElement BuildEditorPanel(out Button removeButton)
        {
            VisualElement template = RenameUITemplates.BuildOperationBase("Trim Operation", out VisualElement operationContainer, out removeButton);

            var trimBefore = new IntegerField("Trim Count Before");
            var trimAfter = new IntegerField("Trim Count After");

            trimBefore.SetValueWithoutNotify(this._trimBefore);
            trimAfter.SetValueWithoutNotify(this._trimAfter);

            operationContainer.Add(trimBefore);
            operationContainer.Add(trimAfter);

            trimBefore.RegisterValueChangedCallback(evt => this._trimBefore = evt.newValue);
            trimAfter.RegisterValueChangedCallback(evt => this._trimAfter = evt.newValue);

            return template;
        }
    }
}