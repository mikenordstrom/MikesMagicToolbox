using System;
using System.Collections.Generic;
using System.Linq;
using MikesMagicToolbox.BulkRename.Operations;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace MikesMagicToolbox.BulkRename
{
    public class BulkRenameEditor : EditorWindow
    {
        private readonly List<IRenameOperation> _currentOperations = new();
        private List<Object> _selectedObjects = new();
        private readonly List<string> _newNames = new();

        private Button _addOperation;
        private ListView _afterList;
        private ListView _beforeList;
        private Button _executeRename;

        private ListView _operationList;

        public void CreateGUI()
        {
            VisualElement root = this.rootVisualElement;
            var visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                ToolboxToolbar.GetRelativePath("BulkRename/BulkRenameEditor.uxml"));
            visualTreeAsset.CloneTree(root);

            this._operationList = root.Q<ListView>("OperationList");
            this._beforeList = root.Q<ListView>("PreviousNameList");
            this._afterList = root.Q<ListView>("NewNameList");

            this._addOperation = root.Q<Button>("AddOperation");
            this._executeRename = root.Q<Button>("ExecuteOperation");

            this._operationList.makeItem = MakeOperationItem;
            this._operationList.bindItem = this.BindOperationItem;
            this._operationList.itemIndexChanged += (_, _) => this.RebuildPreviews();

            this._beforeList.makeItem = MakeLabelItem;
            this._beforeList.bindItem = this.BindBeforeItem;

            this._afterList.makeItem = MakeLabelItem;
            this._afterList.bindItem = this.BindAfterItem;

            this._operationList.itemsSource = this._currentOperations;
            this._beforeList.itemsSource = this._selectedObjects;
            this._afterList.itemsSource = this._selectedObjects;

            // Add context menu to the Add Operation button
            // Add click event to the Add Operation button for left-click context menu
            this._addOperation.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.button == 0) // Check if left mouse button (0) was clicked
                {
                    var menu = new GenericMenu();
                    this.PopulateContextMenu(menu);
                    menu.DropDown(new Rect(evt.position, Vector2.zero));
                }
            });

            this._executeRename.clicked += this.ExecuteRenameOnClicked;
            
            this.AddOperation(typeof(ReplaceOperation));
            this.OnSelectionChange();
        }

        private void OnSelectionChange()
        {
            this._selectedObjects = new List<Object>(Selection.objects);
            this.RebuildPreviews();
        }

        private void RebuildPreviews()
        {
            this._beforeList.itemsSource = this._selectedObjects;
            this._afterList.itemsSource = this._newNames;
            
            this._newNames.Clear();

            foreach (IRenameOperation operation in this._currentOperations)
            {
                operation.ResetOperation();
            }
            
            foreach (Object selectedObject in this._selectedObjects)
            {
                string newName = selectedObject.name;
                foreach (IRenameOperation operation in this._currentOperations)
                {
                    newName = operation.ExecuteOperation(newName);
                }
                
                this._newNames.Add(newName);
            }
            
            this._beforeList.Rebuild();
            this._afterList.Rebuild();
        }

        private void ExecuteRenameOnClicked()
        {
            if (this._newNames.Any(newNameString => newNameString.Length == 0))
            {
                Debug.LogError("Can't renamed with empty strings");
                return;
            }

            if (this._selectedObjects.Any(AssetDatabase.Contains))
            {
                if (HasDuplicates(this._newNames))
                {
                    EditorUtility.DisplayDialog("Warning", "Asset names can't contain duplicates", "Oh, I see");
                    return;
                }
                
                // Is an asset file
                if (!EditorUtility.DisplayDialog("Confirm Action", "You can't undo asset renames, are you sure you wish to do this?", "Yes", "No"))
                {
                    return; 
                }
            }

            for (int i = 0; i < this._selectedObjects.Count; i++)
            {
                Object currentObject = this._selectedObjects[i];
                string currentNewName = this._newNames[i];

                if (AssetDatabase.Contains(currentObject))
                {
                    string path = AssetDatabase.GetAssetPath(currentObject);
                    AssetDatabase.RenameAsset(path, currentNewName);
                }

                if (currentObject is GameObject gameObject && gameObject.scene.IsValid())
                {
                    // Is a gameObject in a scene
                    Undo.RecordObject(gameObject, "Rename Object");
                    gameObject.name = currentNewName;
                }
            }
        }

        private static bool HasDuplicates(IEnumerable<string> stringList)
        {
            var nameSet = new HashSet<string>();
            return stringList.Any(stringEntry => !nameSet.Add(stringEntry));
        }

        private static VisualElement MakeLabelItem()
        {
            return new Label();
        }

        private void BindBeforeItem(VisualElement arg1, int arg2)
        {
            if (arg1 is not Label label)
            {
                return;
            }

            label.text = this._selectedObjects[arg2].name;
        }
        
        private void BindAfterItem(VisualElement arg1, int arg2)
        {
            if (arg1 is not Label label)
            {
                return;
            }

            label.text = this._newNames[arg2];
        }

        private static VisualElement MakeOperationItem()
        {
            return new VisualElement {name = "Container"};
        }

        private void BindOperationItem(VisualElement element, int index)
        {
            if (index < 0 || index >= this._currentOperations.Count)
            {
                return;
            }

            IRenameOperation operation = this._currentOperations[index];
            element.Clear();
            element.Add(operation.BuildEditorPanel(out Button removeButton));
            element.RegisterCallback<ChangeEvent<string>>(_ => this.RebuildPreviews());
            element.RegisterCallback<ChangeEvent<int>>(_ => this.RebuildPreviews());
            element.RegisterCallback<ChangeEvent<bool>>(_ => this.RebuildPreviews());
            removeButton.clicked += () =>
            {
                this._currentOperations.Remove(operation);
                this._operationList.Rebuild();
                this.RebuildPreviews();
            };
        }

        private static IEnumerable<Type> GetIRenameOperationImplementations()
        {
            return TypeCache.GetTypesDerivedFrom<IRenameOperation>().Where(t => t.IsClass && !t.IsAbstract);
        }

        private void PopulateContextMenu(GenericMenu menu)
        {
            var types = GetIRenameOperationImplementations();
            foreach (Type type in types)
            {
                menu.AddItem(new GUIContent(type.Name), false, () => this.AddOperation(type));
            }
        }

        private void AddOperation(Type type)
        {
            if (Activator.CreateInstance(type) is not IRenameOperation instance)
            {
                return;
            }

            this._currentOperations.Add(instance);
            this._operationList.Rebuild();
            this.RebuildPreviews();
        }
        
        public static void ShowWindow()
        {
            var wnd = GetWindow<BulkRenameEditor>(utility: false, title: "Bulk Rename");
            wnd.titleContent = new GUIContent("Bulk Rename");
        }
    }
}