using System.IO;
using MikesMagicToolbox.BulkRename;
using MikesMagicToolbox.QuickSelection;
using MikesMagicToolbox.TodoList;
using MikesMagicToolbox.Utilities;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.Toolbars;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace MikesMagicToolbox
{
    [Overlay(typeof(SceneView), "Mikes Magic Toolbox")]
    internal class ToolboxToolbar : Overlay, ICreateHorizontalToolbar, ICreateVerticalToolbar
    {
        // Setup horizontal layout to only have CustomToolbarItem visual element.
        public OverlayToolbar CreateHorizontalToolbarContent()
        {
            var horizontalOverlayToolbar = new OverlayToolbar();
            horizontalOverlayToolbar.Add(new CustomToolbarItem(this.containerWindow));

            return horizontalOverlayToolbar;
        }

        // Setup vertical layout to only have OtherToolbarItem visual element.
        public OverlayToolbar CreateVerticalToolbarContent()
        {
            var verticalOverlayToolbar = new OverlayToolbar();
            verticalOverlayToolbar.Add(new CustomToolbarItem(this.containerWindow));

            return verticalOverlayToolbar;
        }

        public override VisualElement CreatePanelContent()
        {
            return new CustomToolbarItem(this.containerWindow);
        }

        private static string _rootPath;

        // Resolves the folder this script lives in, so assets load the same whether the package is
        // installed from a git URL, from disk, or embedded in the project.
        internal static string GetRelativePath()
        {
            if (!string.IsNullOrEmpty(_rootPath))
            {
                return _rootPath;
            }

            string[] guids = AssetDatabase.FindAssets($"{nameof(ToolboxToolbar)} t:Script");
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            _rootPath = $"{Path.GetDirectoryName(path)?.Replace('\\', '/')}/";

            return _rootPath;
        }

        internal static string GetRelativePath(string suffix)
        {
            return GetRelativePath() + suffix.TrimStart('/');
        }
    }

    [EditorToolbarElement("MyToolbarItem", typeof(SceneView))]
    internal class CustomToolbarItem : OverlayToolbar
    {
        public CustomToolbarItem(EditorWindow window)
        {
            string iconFolderPath = ToolboxToolbar.GetRelativePath() + "Icons/";
            
            var copyIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{iconFolderPath}Copy.png");
            this.Add(new EditorToolbarButton(copyIcon, InspectorUtilities.CopyTransform) {tooltip = "Copy Transform"});
            var pasteIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{iconFolderPath}Paste.png");
            var pasteButton = new EditorToolbarButton(pasteIcon, InspectorUtilities.PasteTransform) {tooltip = "Paste Transform"};
            this.Add(pasteButton);
            var zeroIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{iconFolderPath}Zero.png");
            this.Add(new EditorToolbarButton(zeroIcon, InspectorUtilities.ZeroTransform) {tooltip = "Zero Transform"});
            var moveToViewIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{iconFolderPath}MoveToView.png");
            this.Add(new EditorToolbarButton(moveToViewIcon, InspectorUtilities.MoveToView) {tooltip = "Move to View"});
            
            this.Add(new ToolbarSpacer());
            
            var cubeIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{iconFolderPath}Cube.png");
            this.Add(new EditorToolbarButton(cubeIcon, HierarchyUtilities.CreateCube) {tooltip = "Create Cube"});
            var emptyIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{iconFolderPath}Empty.png");
            this.Add(new EditorToolbarButton(emptyIcon, HierarchyUtilities.CreateEmpty) {tooltip = "Create Empty"});
            var parentIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{iconFolderPath}Parent.png");
            var parentButton = new EditorToolbarButton(parentIcon, HierarchyUtilities.CreateParent) {tooltip = "Create Parent"};
            this.Add(parentButton);

            this.Add(new ToolbarSpacer());
            
            var dropIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{iconFolderPath}SnapToGround.png");
            this.Add(new EditorToolbarButton(dropIcon, InspectorUtilities.SnapToGround) {tooltip = "Drop Selection to Ground"});

            this.Add(new ToolbarSpacer());
            
            window.TryGetOverlay(GridBuilder.ID, out Overlay gridBuilder);
            if (gridBuilder != null)
            {
                var gridIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{iconFolderPath}GridBuilder.png");
                this.Add(new OverlayToggle(gridBuilder, true, gridIcon) {tooltip = "Grid Builder"});
            }

            window.TryGetOverlay(AlignTool.ID, out Overlay alignTool);
            if (alignTool != null)
            {
                var alignIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{iconFolderPath}Align.png");
                this.Add(new OverlayToggle(alignTool, true, alignIcon) {tooltip = "Align Transform Tool"});
            }

            window.TryGetOverlay(Randomizer.ID, out Overlay randomizer);
            if (randomizer != null)
            {
                var randomizerIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{iconFolderPath}Randomize.png");
                this.Add(new OverlayToggle(randomizer, true, randomizerIcon) {tooltip = "Randomize Transform Tool"});
            }
            
            this.Add(new ToolbarSpacer());

            var quickSelectIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{iconFolderPath}QuickSelect.png");
            this.Add(new EditorToolbarButton(quickSelectIcon, QuickSelectionEditor.ShowWindow) {tooltip = "Quick Select Window"});
            var todoIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{iconFolderPath}Todo.png");
            this.Add(new EditorToolbarButton(todoIcon, TodoListEditor.ShowWindow) {tooltip = "Todo List Window"});
            var renameIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{iconFolderPath}Rename.png");
            this.Add(new EditorToolbarButton(renameIcon, BulkRenameEditor.ShowWindow) {tooltip = "Bulk Rename Tool"});
            var blameIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{iconFolderPath}Blame.png");
            this.Add(new EditorToolbarButton(blameIcon, GitUtility.BlameSelectedAsset) {tooltip = "Git Blame"});
            this.SetupChildrenAsButtonStrip();
            
            parentButton.AddManipulator(new ContextualMenuManipulator(evt =>
            {
                evt.menu.AppendAction("Create Grouped Parent", _ =>
                {
                    HierarchyUtilities.CreateParent();
                });

                evt.menu.AppendAction("Create Individual Parents", _ =>
                {
                    HierarchyUtilities.CreateIndividualParents();
                });
            }));
            
            pasteButton.AddManipulator(new ContextualMenuManipulator(evt =>
            {
                evt.menu.AppendAction("Paste Position", _ =>
                {
                    InspectorUtilities.PastePosition();
                });

                evt.menu.AppendAction("Paste Rotation", _ =>
                {
                    InspectorUtilities.PasteRotation();
                });
                
                evt.menu.AppendAction("Paste Scale", _ =>
                {
                    InspectorUtilities.PasteScale();
                });
            }));
        }
    }
}