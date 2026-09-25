using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace MikesMagicToolbox.TodoList
{
    public class TodoListEditor : EditorWindow
    {
        private static readonly string PrefsKeyItems = $"TodoListItems{Application.dataPath.GetHashCode()}";
        private static readonly string PrefsKeySort = $"TodoListSort{Application.dataPath.GetHashCode()}";

        private ListView _list;
        private bool _sortDoneToBottom;

        private List<TodoItem> _todoItems = new();

        private void CreateGUI()
        {
            VisualElement root = this.rootVisualElement;

            // Create editor toolbar
            var toolbar = new Toolbar();
            toolbar.style.flexDirection = FlexDirection.Row;
            toolbar.style.alignItems = Align.Center;
            toolbar.style.justifyContent = Justify.SpaceBetween;
            var leftToolbar = new VisualElement();
            leftToolbar.style.flexDirection = FlexDirection.Row;
            leftToolbar.style.alignItems = Align.FlexStart;
            var rightToolbar = new VisualElement();
            rightToolbar.style.flexDirection = FlexDirection.Row;
            rightToolbar.style.alignItems = Align.FlexEnd;
            toolbar.Add(leftToolbar);
            toolbar.Add(rightToolbar);
            root.Add(toolbar);

            // Create add item button
            var addButton = new EditorToolbarButton(this.AddNewTodoItem) {text = "New"};
            leftToolbar.Add(addButton);
            
            // Create a sort toggle
            var sortToggle = new EditorToolbarToggle {text = "Sort Done"};
            leftToolbar.Add(sortToggle);

            // Load and setup sort toggle
            this._sortDoneToBottom = EditorPrefs.GetBool(PrefsKeySort, false);
            sortToggle.SetValueWithoutNotify(this._sortDoneToBottom);
            sortToggle.RegisterValueChangedCallback(evt =>
            {
                this._sortDoneToBottom = evt.newValue;
                EditorPrefs.SetBool(PrefsKeySort, this._sortDoneToBottom);
                this.SortListIfNeeded();
                this._list.RefreshItems();
            });
            
            // Create a clear button
            var clearDoneButton = new EditorToolbarButton(this.ClearDoneItems) {text = "Clear Done"};
            rightToolbar.Add(clearDoneButton);

            // Create a clear button
            var clearButton = new EditorToolbarButton(() =>
            {
                if (EditorUtility.DisplayDialog("Clear All Items", "Are you sure you want to clear all todo items?", "Clear All", "Cancel"))
                {
                    this.ClearAllItems();
                }
            }) {text = "Clear All"};
            rightToolbar.Add(clearButton);
            
            this._todoItems = LoadEditorPrefsObjectList();

            // Create and setup list views
            this._list = new ListView
            {
                style =
                {
                    flexGrow = 1,
                    marginTop = 5f,
                    marginBottom = 5f,
                    marginLeft = 5f,
                    marginRight = 5f
                },
                itemsSource = this._todoItems,
                makeItem = MakeItem,
                bindItem = this.BindItem,
                selectionType = SelectionType.None,
                reorderable = true,
                virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight
            };

            this._list.itemIndexChanged += (from, to) =>
            {
                SaveEditorPrefsObjectList(this._todoItems);
            };

            this._list.RefreshItems();
            root.Add(this._list);
        }

        public static void ShowWindow()
        {
            //Show the existing window instance. If one doesn't exist, make one.
            GetWindow(typeof(TodoListEditor), false, "Todo List", true);
        }

        // Method used to create new instances of a list entry. This is an empty template instance that needs populating of data.
        private static VisualElement MakeItem()
        {
            var element = new VisualElement();
            var uiAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ToolboxToolbar.GetRelativePath("/TodoList/TodoListEntry.uxml"));
            uiAsset.CloneTree(element);
            return element;
        }

        // Method used to populate the list item with data. List items can be reused when scrolling or refreshing.
        // Therefore, no value caching should be happening here.
        private void BindItem(VisualElement arg1, int arg2)
        {
            if (this._list.itemsSource[arg2] is not TodoItem listObject)
            {
                return;
            }

            var checkbox = arg1.Q<Toggle>("TodoCheckBox");
            var textField = arg1.Q<TextField>("TodoTextField");
            var removeButton = arg1.Q<Button>("RemoveButton");

            // Unregister previous callbacks (recycled items)
            if (checkbox.userData is EventCallback<ChangeEvent<bool>> oldToggleCb)
            {
                checkbox.UnregisterValueChangedCallback(oldToggleCb);
            }

            if (textField.userData is EventCallback<ChangeEvent<string>> oldTextCb)
            {
                textField.UnregisterValueChangedCallback(oldTextCb);
            }

            // Set current values without triggering events
            checkbox.SetValueWithoutNotify(listObject.isDone);
            textField.SetValueWithoutNotify(listObject.text);

            // Register fresh callbacks
            EventCallback<ChangeEvent<bool>> toggleCb = evt =>
            {
                TodoItem item = this._todoItems[arg2];
                item.isDone = evt.newValue;
                this._todoItems[arg2] = item;
                SaveEditorPrefsObjectList(this._todoItems);
                this.SortListIfNeeded();
                this._list.RefreshItems();
            };
            checkbox.RegisterValueChangedCallback(toggleCb);
            checkbox.userData = toggleCb;

            EventCallback<ChangeEvent<string>> textCb = evt =>
            {
                // update backing list string
                TodoItem item = this._todoItems[arg2];
                item.text = evt.newValue;
                this._todoItems[arg2] = item;
                SaveEditorPrefsObjectList(this._todoItems);
            };
            textField.RegisterValueChangedCallback(textCb);
            textField.userData = textCb;

            removeButton.clickable = new Clickable(() =>
            {
                this._todoItems.Remove(listObject);
                this._list.RefreshItems();
                SaveEditorPrefsObjectList(this._todoItems);
            });
        }

        private static void SaveEditorPrefsObjectList(List<TodoItem> objects)
        {
            string json = JsonUtility.ToJson(new TodoItemListWrapper {items = objects});
            EditorPrefs.SetString(PrefsKeyItems, json);
        }

        private static List<TodoItem> LoadEditorPrefsObjectList()
        {
            if (!EditorPrefs.HasKey(PrefsKeyItems))
            {
                return new List<TodoItem>();
            }

            string json = EditorPrefs.GetString(PrefsKeyItems);
            var wrapper = JsonUtility.FromJson<TodoItemListWrapper>(json);
            return wrapper?.items ?? new List<TodoItem>();
        }

        private void AddNewTodoItem()
        {
            var newItem = new TodoItem {text = "", isDone = false};
            this._todoItems.Add(newItem);
            this._list.RefreshItems();
            SaveEditorPrefsObjectList(this._todoItems);
        }

        private void ClearAllItems()
        {
            this._todoItems.Clear();
            this._list.RefreshItems();
            SaveEditorPrefsObjectList(this._todoItems);
        }

        private void ClearDoneItems()
        {
            this._todoItems.RemoveAll(item => item.isDone);
            this._list.RefreshItems();
            SaveEditorPrefsObjectList(this._todoItems);
        }

        private void SortListIfNeeded()
        {
            if (this._sortDoneToBottom)
            {
                this._todoItems.Sort((a, b) =>
                {
                    if (a.isDone == b.isDone)
                    {
                        return 0;
                    }

                    return a.isDone ? 1 : -1;
                });
            }
        }

        [Serializable]
        private struct TodoItem : IEquatable<TodoItem>
        {
            public string text;
            public bool isDone;

            public bool Equals(TodoItem other)
            {
                return this.text == other.text && this.isDone == other.isDone;
            }

            public override bool Equals(object obj)
            {
                return obj is TodoItem other && this.Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(this.text, this.isDone);
            }
        }

        [Serializable]
        private class TodoItemListWrapper
        {
            public List<TodoItem> items = new();
        }
    }
}