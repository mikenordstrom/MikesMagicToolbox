using UnityEngine.UIElements;

namespace MikesMagicToolbox.BulkRename
{
    public interface IRenameOperation
    {
        public void ResetOperation();
        public string ExecuteOperation(string input);
        public VisualElement BuildEditorPanel(out Button removeButton);
    }
}