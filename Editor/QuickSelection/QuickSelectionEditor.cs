using System;
using System.Collections.Generic;
using MikesMagicToolbox.Utilities;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace MikesMagicToolbox.QuickSelection
{
    public class QuickSelectionEditor : EditorWindow
    {
        private static readonly string PrefsKey = $"QuickSearchFavorites{Application.dataPath.GetHashCode()}";

        private static readonly StyleEnum<FlexDirection> RowDirection = new(FlexDirection.Row);
        private static readonly StyleEnum<DisplayStyle> DisplayNone = new(DisplayStyle.None);
        private static readonly StyleEnum<DisplayStyle> DisplayFlex = new(DisplayStyle.Flex);

        private readonly List<Object> _recentItems = new();

        private ListType _currentScope;
        private List<Object> _favoriteItems = new();
        private Label _favoritesInstruction;
        private ToolbarToggle _favoriteToggle;
        private ListView _list;
        private ToolbarToggle _recentToggle;

        private void CreateGUI()
        {
            VisualElement root = this.rootVisualElement;

            // Create and Setup Toggles
            var toggleContainer = new VisualElement {style = {flexDirection = RowDirection, flexShrink = 0}};
            this._recentToggle = CreateToggleButton("Recent", 2);
            this._favoriteToggle = CreateToggleButton("Favorites", 2);

            this._recentToggle.RegisterValueChangedCallback(_ => this.ScopeChanged(ListType.Recent));
            this._favoriteToggle.RegisterValueChangedCallback(_ => this.ScopeChanged(ListType.Favorite));

            toggleContainer.Add(this._recentToggle);
            toggleContainer.Add(this._favoriteToggle);

            // Create and setup list views
            this._list = new ListView
            {
                style =
                {
                    flexGrow = 1,
                    marginTop = 10f,
                    marginBottom = 10f,
                    marginLeft = 10f,
                    marginRight = 10f
                },
                itemsSource = this._recentItems,
                makeItem = MakeItem,
                bindItem = this.BindItem,
                selectionType = SelectionType.Single
            };

            this._list.selectionChanged -= ListOnSelectionChanged;
            this._list.selectionChanged += ListOnSelectionChanged;

            // Create and setup instruction labels
            this._favoritesInstruction =
                new Label("Drag and Drop to add favorites") {style = {flexGrow = 1, unityTextAlign = new StyleEnum<TextAnchor>(TextAnchor.MiddleCenter)}};

            root.Add(toggleContainer);
            root.Add(this._list);
            root.Add(this._favoritesInstruction);

            // Load saved favorites
            this._favoriteItems = LoadEditorPrefsObjectList();

            this.SetupFavoritesDragAndDrop(this._list);
            this.SetupFavoritesDragAndDrop(this._favoritesInstruction);
            this.ScopeChanged(ListType.Favorite);
        }

        // This is so that items which are deleted are removed from the recents or favorites list. This also applies to when a scene is loaded and 
        // instanced gameObjects are unloaded.
        private void OnHierarchyChange()
        {
            if (Application.isPlaying)
            {
                return;
            }

            this.ReBuildList();
        }

        // This is so that assets that are deleted get removed from the quickSelection list
        private void OnProjectChange()
        {
            this.ReBuildList();
        }

        // This is reactive to when the user is changing their selection of assets in the unity editor.
        private void OnSelectionChange()
        {
            if (!Selection.activeObject || PrefabStageUtility.GetCurrentPrefabStage())
            {
                return;
            }

            if (this._recentItems.Contains(Selection.activeObject))
            {
                this._recentItems.Remove(Selection.activeObject);
            }

            this._recentItems.Insert(0, Selection.activeObject);

            if (this._currentScope == ListType.Recent)
            {
                this._list.RefreshItems();
            }
        }

        private void ReBuildList()
        {
            bool listChanged = false;
            for (int index = this._recentItems.Count - 1; index >= 0; index--)
            {
                Object item = this._recentItems[index];
                if (!item)
                {
                    this._recentItems.Remove(item);
                    listChanged = true;
                }
            }

            for (int index = this._favoriteItems.Count - 1; index >= 0; index--)
            {
                Object item = this._favoriteItems[index];
                if (!item)
                {
                    this._favoriteItems.Remove(item);
                    listChanged = true;
                }
            }

            if (listChanged)
            {
                this._list?.Rebuild();
            }
        }

        // This is reacting to when the user is selecting an list item (recent or favorite depends on the scope)
        private static void ListOnSelectionChanged(IEnumerable<object> obj)
        {
            if (obj == null)
            {
                Debug.LogError("Object is null");
                return;
            }

            foreach (object item in obj)
            {
                if (item is DefaultAsset defaultAsset)
                {
                    string defaultAssetPath = AssetDatabase.GetAssetPath(defaultAsset);
                    if (AssetDatabase.IsValidFolder(defaultAssetPath))
                    {
                        EditorUtilities.OpenFolder(defaultAssetPath);
                        return;
                    }
                }

                EditorGUIUtility.PingObject((Object) item);
            }
        }

        // Method used to create new instances of a list entry. This is an empty template instance that needs populating of data.
        private static VisualElement MakeItem()
        {
            var element = new VisualElement();
            var uiAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ToolboxToolbar.GetRelativePath("/QuickSelection/ListEntry.uxml"));
            uiAsset.CloneTree(element);
            return element;
        }

        // Method used to populate the list item with data. List items can be reused when scrolling or refreshing
        // therefore no value caching should be happening here.
        private void BindItem(VisualElement arg1, int arg2)
        {
            var listObject = this._list.itemsSource[arg2] as Object;
            if (listObject == null)
            {
                return;
            }

            var label = arg1.Q<Label>("ObjectName");
            var openButton = arg1.Q<Button>("OpenButton");
            var removeButton = arg1.Q<Button>("RemoveButton");
            var icon = arg1.Q<VisualElement>("Icon");

            label.text = listObject.name;

            removeButton.clickable = new Clickable(() =>
            {
                switch (this._currentScope)
                {
                    case ListType.Recent:
                        this._recentItems.Remove(listObject);
                        break;
                    case ListType.Favorite:
                        this._favoriteItems.Remove(listObject);
                        SaveEditorPrefsObjectList(this._favoriteItems);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                this._list.RefreshItems();
            });

            Texture2D iconTexture;
            bool showButton = false;
            switch (listObject)
            {
                case GameObject gameObject:
                    switch (PrefabUtility.GetPrefabAssetType(gameObject))
                    {
                        case PrefabAssetType.Regular:
                            showButton = true;
                            iconTexture = (Texture2D) EditorGUIUtility.IconContent("Prefab Icon").image;
                            break;
                        case PrefabAssetType.Variant:
                            showButton = true;
                            iconTexture = (Texture2D) EditorGUIUtility.IconContent("PrefabVariant Icon").image;
                            break;
                        case PrefabAssetType.Model:
                            iconTexture = (Texture2D) EditorGUIUtility.IconContent("PrefabModel Icon").image;
                            break;
                        case PrefabAssetType.NotAPrefab:
                            iconTexture = (Texture2D) EditorGUIUtility.IconContent("GameObject Icon").image;
                            break;
                        case PrefabAssetType.MissingAsset:
                            iconTexture = (Texture2D) EditorGUIUtility.IconContent("console.erroricon").image;
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }

                    if (showButton && gameObject)
                    {
                        openButton.clickable = new Clickable(() => { PrefabStageUtility.OpenPrefab(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(gameObject)); });
                    }

                    break;
                case SceneAsset sceneAsset:
                    if (sceneAsset)
                    {
                        showButton = true;
                        string scenePath = AssetDatabase.GetAssetPath(sceneAsset);
                        openButton.clickable = new Clickable(() => { EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive); });
                    }

                    iconTexture = (Texture2D) EditorGUIUtility.IconContent("SceneAsset Icon").image;
                    break;
                case ScriptableObject:
                    iconTexture = (Texture2D) EditorGUIUtility.IconContent("ScriptableObject Icon").image;
                    break;
                case Material:
                    iconTexture = (Texture2D) EditorGUIUtility.IconContent("Material Icon").image;
                    break;
                case Texture:
                    iconTexture = (Texture2D) EditorGUIUtility.IconContent("Texture Icon").image;
                    break;
                case DefaultAsset defaultAsset:
                    string defaultAssetPath = AssetDatabase.GetAssetPath(defaultAsset);
                    if (AssetDatabase.IsValidFolder(defaultAssetPath))
                    {
                        iconTexture = (Texture2D) EditorGUIUtility.IconContent("Folder Icon").image;
                    }
                    else
                    {
                        iconTexture = (Texture2D) EditorGUIUtility.IconContent("DefaultAsset Icon").image;
                    }

                    break;
                case MonoScript:
                    iconTexture = (Texture2D) EditorGUIUtility.IconContent("cs Script Icon").image;
                    break;
                default:
                    iconTexture = (Texture2D) EditorGUIUtility.IconContent("sv_icon_dot0_pix16_gizmo").image;
                    break;
            }

            icon.style.backgroundImage = new StyleBackground(iconTexture);
            openButton.style.display = showButton ? DisplayFlex : DisplayNone;
        }

        // For creating and formating the Recent and Favorite Toggle buttons
        private static ToolbarToggle CreateToggleButton(string name, int totalButtons)
        {
            var newToggle = new ToolbarToggle {text = name, style = {width = Length.Percent(100f / totalButtons)}};
            newToggle.labelElement.style.flexGrow = 1;
            var toggleLabel = newToggle.Q<Label>();
            toggleLabel.style.flexGrow = 1f;
            toggleLabel.style.unityTextAlign = new StyleEnum<TextAnchor>(TextAnchor.MiddleCenter);
            return newToggle;
        }

        // Method called when either the recent toggle or favorites toggle is clicked.
        private void ScopeChanged(ListType listType)
        {
            this._currentScope = listType;
            this._recentToggle.SetValueWithoutNotify(listType == ListType.Recent);
            this._favoriteToggle.SetValueWithoutNotify(listType == ListType.Favorite);

            this._list.itemsSource = listType switch
            {
                ListType.Recent => this._recentItems,
                ListType.Favorite => this._favoriteItems,
                _ => throw new ArgumentOutOfRangeException(nameof(listType), listType, null)
            };

            this.SetupInstructions(listType);
            this._list.reorderable = listType == ListType.Favorite;
            this._list.Rebuild();
        }

        // Toggles various visual elements depending on whether a scope is active or a list is empty
        private void SetupInstructions(ListType listType)
        {
            switch (listType)
            {
                case ListType.Recent:
                    this._list.style.display = DisplayFlex;
                    this._favoritesInstruction.style.display = DisplayNone;
                    break;
                case ListType.Favorite:
                    if (this._favoriteItems.Count == 0)
                    {
                        this._list.style.display = DisplayNone;
                        this._favoritesInstruction.style.display = DisplayFlex;
                    }
                    else
                    {
                        this._list.style.display = DisplayFlex;
                        this._favoritesInstruction.style.display = DisplayNone;
                    }

                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(listType), listType, null);
            }
        }

        // Method that allows drag and drop functionality on target visualelements
        private void SetupFavoritesDragAndDrop(CallbackEventHandler target)
        {
            target.RegisterCallback<DragUpdatedEvent>(_ => { DragAndDrop.visualMode = DragAndDropVisualMode.Copy; });
            target.RegisterCallback<DragPerformEvent>(_ =>
            {
                DragAndDrop.AcceptDrag();
                foreach (Object draggedObject in DragAndDrop.objectReferences)
                {
                    if (this._favoriteItems.Contains(draggedObject))
                    {
                        continue;
                    }

                    this._favoriteItems.Add(draggedObject);
                }

                this._list.RefreshItems();
                this.SetupInstructions(this._currentScope);
                SaveEditorPrefsObjectList(this._favoriteItems);
            });
        }

        public static void ShowWindow()
        {
            //Show existing window instance. If one doesn't exist, make one.
            GetWindow(typeof(QuickSelectionEditor), false, "Quick Selection", true);
        }

        private static void SaveEditorPrefsObjectList(List<Object> objects)
        {
            var referenceList = new ObjectReferenceList();

            foreach (Object obj in objects)
            {
                if (obj != null)
                {
                    string path = AssetDatabase.GetAssetPath(obj);
                    if (!string.IsNullOrEmpty(path))
                    {
                        referenceList.objectReferences.Add(new ObjectReference {assetPath = path});
                    }
                }
            }

            string json = JsonUtility.ToJson(referenceList);
            EditorPrefs.SetString(PrefsKey, json);
        }

        private static List<Object> LoadEditorPrefsObjectList()
        {
            var objects = new List<Object>();

            if (!EditorPrefs.HasKey(PrefsKey))
            {
                return objects;
            }

            string json = EditorPrefs.GetString(PrefsKey);
            var referenceList = JsonUtility.FromJson<ObjectReferenceList>(json);

            foreach (ObjectReference reference in referenceList.objectReferences)
            {
                var obj = AssetDatabase.LoadAssetAtPath<Object>(reference.assetPath);
                if (obj != null)
                {
                    objects.Add(obj);
                }
            }

            return objects;
        }

        private enum ListType
        {
            Recent,
            Favorite
        }

        [Serializable]
        internal class ObjectReference
        {
            public string assetPath;
        }

        [Serializable]
        internal class ObjectReferenceList
        {
            public List<ObjectReference> objectReferences = new();
        }
    }
}