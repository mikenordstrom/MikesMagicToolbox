using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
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

        private const long UndoBarDurationMs = 10000;

        private static readonly Regex CheckboxLineRegex = new(@"^\s*[-*+]\s+\[(?<state>[ xX])\]\s?(?<text>.*)$");
        private static readonly Regex BulletLineRegex = new(@"^\s*[-*+]\s+(?<text>.*)$");

        private ListView _list;
        private bool _sortDoneToBottom;

        private List<TodoItem> _todoItems = new();

        // Undo state for the most recent removal (single remove, clear done or clear all)
        private List<RemovedEntry> _lastRemoved = new();
        private VisualElement _undoBar;
        private Label _undoLabel;
        private IVisualElementScheduledItem _undoHideTask;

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

            // Create the Markdown export/import dropdown
            var markdownDropdown = new EditorToolbarDropdown {text = "Markdown"};
            markdownDropdown.clicked += () => this.ShowMarkdownMenu(markdownDropdown.worldBound);
            leftToolbar.Add(markdownDropdown);

            // Create a clear done button
            var clearDoneButton = new EditorToolbarButton(this.ClearDoneItems) {text = "Clear Done"};
            rightToolbar.Add(clearDoneButton);

            // Create a clear all button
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

            root.Add(this.CreateUndoBar());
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

            string itemId = listObject.id;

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

            // Register fresh callbacks. Items are looked up by id so the callbacks stay correct
            // even if the list was reordered or modified since this element was bound.
            EventCallback<ChangeEvent<bool>> toggleCb = evt =>
            {
                int index = this.IndexOfItem(itemId);
                if (index < 0)
                {
                    return;
                }

                TodoItem item = this._todoItems[index];
                item.isDone = evt.newValue;
                this._todoItems[index] = item;
                SaveEditorPrefsObjectList(this._todoItems);
                this.SortListIfNeeded();
                this._list.RefreshItems();
            };
            checkbox.RegisterValueChangedCallback(toggleCb);
            checkbox.userData = toggleCb;

            EventCallback<ChangeEvent<string>> textCb = evt =>
            {
                int index = this.IndexOfItem(itemId);
                if (index < 0)
                {
                    return;
                }

                // update backing list string
                TodoItem item = this._todoItems[index];
                item.text = evt.newValue;
                this._todoItems[index] = item;
                SaveEditorPrefsObjectList(this._todoItems);
            };
            textField.RegisterValueChangedCallback(textCb);
            textField.userData = textCb;

            removeButton.clickable = new Clickable(() => this.RemoveItem(itemId));
        }

        private int IndexOfItem(string id)
        {
            return this._todoItems.FindIndex(item => item.id == id);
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
            List<TodoItem> items = wrapper?.items ?? new List<TodoItem>();

            // Items saved before ids existed have no id: assign one so removal targets the right item
            bool assignedIds = false;
            for (int i = 0; i < items.Count; i++)
            {
                if (string.IsNullOrEmpty(items[i].id))
                {
                    TodoItem item = items[i];
                    item.id = NewId();
                    items[i] = item;
                    assignedIds = true;
                }
            }

            if (assignedIds)
            {
                SaveEditorPrefsObjectList(items);
            }

            return items;
        }

        private static string NewId()
        {
            return Guid.NewGuid().ToString("N");
        }

        private static TodoItem CreateItem(string text, bool isDone)
        {
            return new TodoItem {id = NewId(), text = text, isDone = isDone};
        }

        private void AddNewTodoItem()
        {
            this._todoItems.Add(CreateItem("", false));
            this._list.RefreshItems();
            SaveEditorPrefsObjectList(this._todoItems);
        }

        private void RemoveItem(string id)
        {
            int index = this.IndexOfItem(id);
            if (index < 0)
            {
                return;
            }

            TodoItem removed = this._todoItems[index];
            this._todoItems.RemoveAt(index);
            this._list.RefreshItems();
            SaveEditorPrefsObjectList(this._todoItems);

            this.ShowUndo(new List<RemovedEntry> {new(index, removed)}, "Item removed");
        }

        private void ClearAllItems()
        {
            this.RemoveWhere(_ => true, "All items cleared");
        }

        private void ClearDoneItems()
        {
            this.RemoveWhere(item => item.isDone, "Done items cleared");
        }

        private void RemoveWhere(Predicate<TodoItem> predicate, string undoMessage)
        {
            var removed = new List<RemovedEntry>();
            for (int i = 0; i < this._todoItems.Count; i++)
            {
                if (predicate(this._todoItems[i]))
                {
                    removed.Add(new RemovedEntry(i, this._todoItems[i]));
                }
            }

            if (removed.Count == 0)
            {
                return;
            }

            this._todoItems.RemoveAll(predicate);
            this._list.RefreshItems();
            SaveEditorPrefsObjectList(this._todoItems);

            this.ShowUndo(removed, removed.Count == 1 ? undoMessage.Replace("items", "item") : $"{undoMessage} ({removed.Count})");
        }

        private void SortListIfNeeded()
        {
            if (this._sortDoneToBottom)
            {
                // Stable sort so the user's manual order is preserved within done / not done groups
                List<TodoItem> sorted = this._todoItems.OrderBy(item => item.isDone).ToList();
                this._todoItems.Clear();
                this._todoItems.AddRange(sorted);
            }
        }

        #region Undo

        private VisualElement CreateUndoBar()
        {
            this._undoBar = new VisualElement
            {
                style =
                {
                    flexDirection = FlexDirection.Row,
                    alignItems = Align.Center,
                    flexShrink = 0,
                    paddingLeft = 6f,
                    paddingRight = 3f,
                    paddingTop = 3f,
                    paddingBottom = 3f,
                    borderTopWidth = 1f,
                    borderTopColor = new Color(0f, 0f, 0f, 0.4f),
                    backgroundColor = new Color(0.25f, 0.25f, 0.25f, 1f),
                    display = DisplayStyle.None
                }
            };

            this._undoLabel = new Label {style = {flexGrow = 1, unityTextAlign = TextAnchor.MiddleLeft}};
            this._undoBar.Add(this._undoLabel);

            var undoButton = new Button(this.UndoLastRemoval) {text = "Undo"};
            this._undoBar.Add(undoButton);

            var dismissButton = new Button(this.HideUndo) {text = "X", tooltip = "Dismiss"};
            this._undoBar.Add(dismissButton);

            return this._undoBar;
        }

        private void ShowUndo(List<RemovedEntry> removed, string message)
        {
            this._lastRemoved = removed;
            this._undoLabel.text = message;
            this._undoBar.style.display = DisplayStyle.Flex;

            this._undoHideTask?.Pause();
            this._undoHideTask = this._undoBar.schedule.Execute(this.HideUndo).StartingIn(UndoBarDurationMs);
        }

        private void HideUndo()
        {
            this._undoHideTask?.Pause();
            this._undoHideTask = null;
            this._lastRemoved = new List<RemovedEntry>();
            if (this._undoBar != null)
            {
                this._undoBar.style.display = DisplayStyle.None;
            }
        }

        private void UndoLastRemoval()
        {
            // Re-insert in ascending index order so each item lands back in its original position
            foreach (RemovedEntry entry in this._lastRemoved.OrderBy(e => e.index))
            {
                int index = Mathf.Clamp(entry.index, 0, this._todoItems.Count);
                this._todoItems.Insert(index, entry.item);
            }

            this.SortListIfNeeded();
            this._list.RefreshItems();
            SaveEditorPrefsObjectList(this._todoItems);
            this.HideUndo();
        }

        #endregion

        #region Markdown

        private void ShowMarkdownMenu(Rect buttonRect)
        {
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("Copy as Markdown"), false, () =>
            {
                EditorGUIUtility.systemCopyBuffer = this.ToMarkdown();
                this.ShowNotification(new GUIContent($"Copied {this._todoItems.Count} item(s)"));
            });
            menu.AddItem(new GUIContent("Export to File..."), false, this.ExportToFile);
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Import from Clipboard"), false, () => this.ImportMarkdown(EditorGUIUtility.systemCopyBuffer));
            menu.AddItem(new GUIContent("Import from File..."), false, this.ImportFromFile);
            menu.DropDown(buttonRect);
        }

        private string ToMarkdown()
        {
            var builder = new StringBuilder();
            builder.Append("# Todo List - ").Append(Application.productName).Append('\n').Append('\n');

            foreach (TodoItem item in this._todoItems)
            {
                string[] lines = (item.text ?? string.Empty).Replace("\r\n", "\n").Split('\n');
                builder.Append(item.isDone ? "- [x] " : "- [ ] ").Append(lines[0]).Append('\n');

                // Continuation lines of multiline items are indented so they stay part of the item
                for (int i = 1; i < lines.Length; i++)
                {
                    builder.Append("  ").Append(lines[i]).Append('\n');
                }
            }

            return builder.ToString();
        }

        private void ExportToFile()
        {
            string path = EditorUtility.SaveFilePanel("Export Todo List", "", "TodoList.md", "md");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            File.WriteAllText(path, this.ToMarkdown());
            this.ShowNotification(new GUIContent($"Exported {this._todoItems.Count} item(s)"));
        }

        private void ImportFromFile()
        {
            string path = EditorUtility.OpenFilePanel("Import Todo List", "", "md,txt");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            this.ImportMarkdown(File.ReadAllText(path));
        }

        private void ImportMarkdown(string markdown)
        {
            List<TodoItem> imported = ParseMarkdown(markdown);
            if (imported.Count == 0)
            {
                this.ShowNotification(new GUIContent("No todo items found"));
                return;
            }

            // Imported items are appended to the existing list
            this._todoItems.AddRange(imported);
            this.SortListIfNeeded();
            this._list.RefreshItems();
            SaveEditorPrefsObjectList(this._todoItems);
            this.ShowNotification(new GUIContent($"Imported {imported.Count} item(s)"));
        }

        // Parses "- [ ] text" / "- [x] text" checklist lines. Plain bullets ("- text") and other plain lines
        // become open items, headings are skipped, and indented lines continue the previous item.
        private static List<TodoItem> ParseMarkdown(string markdown)
        {
            var items = new List<TodoItem>();
            if (string.IsNullOrEmpty(markdown))
            {
                return items;
            }

            TodoItem? current = null;

            void Flush()
            {
                if (current.HasValue)
                {
                    TodoItem item = current.Value;
                    item.text = item.text.TrimEnd('\n');
                    items.Add(item);
                    current = null;
                }
            }

            foreach (string rawLine in markdown.Replace("\r\n", "\n").Split('\n'))
            {
                string line = rawLine.TrimEnd();

                Match checkbox = CheckboxLineRegex.Match(line);
                bool isIndented = rawLine.StartsWith("  ") || rawLine.StartsWith("\t");

                // Every checklist line (nested ones included) becomes its own item
                if (checkbox.Success)
                {
                    Flush();
                    current = CreateItem(checkbox.Groups["text"].Value, checkbox.Groups["state"].Value != " ");
                    continue;
                }

                if (current.HasValue && isIndented)
                {
                    // Continuation of a multiline item (export indents these lines by two spaces)
                    TodoItem item = current.Value;
                    string continuation = rawLine.StartsWith("\t") ? rawLine.Substring(1) : rawLine.Substring(2);
                    item.text += "\n" + continuation.TrimEnd();
                    current = item;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(line))
                {
                    Flush();
                    continue;
                }

                if (line.TrimStart().StartsWith("#"))
                {
                    Flush();
                    continue;
                }

                Flush();
                Match bullet = BulletLineRegex.Match(line);
                current = CreateItem(bullet.Success ? bullet.Groups["text"].Value : line.Trim(), false);
            }

            Flush();
            return items;
        }

        #endregion

        [Serializable]
        private struct TodoItem : IEquatable<TodoItem>
        {
            public string id;
            public string text;
            public bool isDone;

            public bool Equals(TodoItem other)
            {
                return this.id == other.id;
            }

            public override bool Equals(object obj)
            {
                return obj is TodoItem other && this.Equals(other);
            }

            public override int GetHashCode()
            {
                return this.id != null ? this.id.GetHashCode() : 0;
            }
        }

        private readonly struct RemovedEntry
        {
            public readonly int index;
            public readonly TodoItem item;

            public RemovedEntry(int index, TodoItem item)
            {
                this.index = index;
                this.item = item;
            }
        }

        [Serializable]
        private class TodoItemListWrapper
        {
            public List<TodoItem> items = new();
        }
    }
}
