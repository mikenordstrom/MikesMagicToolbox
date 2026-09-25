using JetBrains.Annotations;
using MikesMagicToolbox.BulkRename.Utilities;
using UnityEngine.UIElements;

namespace MikesMagicToolbox.BulkRename.Operations
{
    [UsedImplicitly]
    public class IterateOperation : IRenameOperation
    {
        private int _currentValue;
        private string _formatValue = "00";
        private int _incrementValue = 1;
        private int _startingValue;

        public void ResetOperation()
        {
            this._currentValue = this._startingValue;
        }

        public string ExecuteOperation(string input)
        {
            string formattedNumber = this._currentValue.ToString().PadLeft(this._formatValue.Length, '0');
            string returnString = input + formattedNumber;
            this._currentValue += this._incrementValue;
            return returnString;
        }

        public VisualElement BuildEditorPanel(out Button removeButton)
        {
            VisualElement template = RenameUITemplates.BuildOperationBase("Iterate Operation", out VisualElement operationContainer, out removeButton);

            var formatInput = new TextField("Format");
            var startValue = new IntegerField("Start Value");
            var incrementValue = new IntegerField("Increment");

            formatInput.SetValueWithoutNotify(this._formatValue);
            startValue.SetValueWithoutNotify(this._startingValue);
            incrementValue.SetValueWithoutNotify(this._incrementValue);

            operationContainer.Add(formatInput);
            operationContainer.Add(startValue);
            operationContainer.Add(incrementValue);

            formatInput.RegisterValueChangedCallback(evt => this._formatValue = evt.newValue);
            startValue.RegisterValueChangedCallback(evt => this._startingValue = evt.newValue);
            incrementValue.RegisterValueChangedCallback(evt => this._incrementValue = evt.newValue);

            return template;
        }
    }
}