using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace MikesMagicToolbox
{
    [Overlay(typeof(SceneView), ID, "Grid Builder")]
    public class GridBuilder : Overlay
    {
        public const string ID = "GridBuilder";
        
        private Button _buildButton;
        private IntegerField _gridXLabel;
        private FloatField _gridXSpacing;
        private IntegerField _gridYLabel;
        private FloatField _gridYSpacing;
        private IntegerField _gridZLabel;
        private FloatField _gridZSpacing;
        private Transform[] _selection;

        private Label _selectionLabel;
        private Transform _templateSelection;
        
        public override VisualElement CreatePanelContent()
        {
            Selection.selectionChanged -= this.OnSelectionChange;
            Selection.selectionChanged += this.OnSelectionChange;

            var root = new VisualElement();

            this._selectionLabel = new Label("No Selection")
            {
                style =
                {
                    marginTop = 10f,
                    marginLeft = 10f,
                    marginRight = 10f,
                    marginBottom = 10f,
                    unityTextAlign = new StyleEnum<TextAnchor>(TextAnchor.MiddleCenter)
                }
            };

            var settingsContainer = new VisualElement {style = {flexDirection = new StyleEnum<FlexDirection>(FlexDirection.Row)}};

            var inputContainer = new VisualElement {style = {width = Length.Percent(50)}};
            var gridTitle = new Label("Size") {style = {unityTextAlign = new StyleEnum<TextAnchor>(TextAnchor.MiddleRight)}};
            this._gridXLabel = new IntegerField("X") {value = 1};
            this._gridXLabel.labelElement.style.minWidth = 20f;
            this._gridYLabel = new IntegerField("Y") {value = 1};
            this._gridYLabel.labelElement.style.minWidth = 20f;
            this._gridZLabel = new IntegerField("Z") {value = 1};
            this._gridZLabel.labelElement.style.minWidth = 20f;

            var spacingContainer = new VisualElement {style = {width = Length.Percent(50)}};
            var spacingTitle = new Label("Spacing") {style = {unityTextAlign = new StyleEnum<TextAnchor>(TextAnchor.MiddleRight)}};
            this._gridXSpacing = new FloatField("X");
            this._gridXSpacing.labelElement.style.minWidth = 20f;
            this._gridYSpacing = new FloatField("Y");
            this._gridYSpacing.labelElement.style.minWidth = 20f;
            this._gridZSpacing = new FloatField("Z");
            this._gridZSpacing.labelElement.style.minWidth = 20f;

            var buttonContainer = new VisualElement {style = {flexGrow = 1}};
            this._buildButton = new Button(this.BuildGrid) {name = "BuildButton", text = "Build Grid", style = {flexGrow = 1}};

            inputContainer.Add(gridTitle);
            inputContainer.Add(this._gridXLabel);
            inputContainer.Add(this._gridYLabel);
            inputContainer.Add(this._gridZLabel);

            spacingContainer.Add(spacingTitle);
            spacingContainer.Add(this._gridXSpacing);
            spacingContainer.Add(this._gridYSpacing);
            spacingContainer.Add(this._gridZSpacing);

            settingsContainer.Add(inputContainer);
            settingsContainer.Add(spacingContainer);

            buttonContainer.Add(this._buildButton);

            root.Add(this._selectionLabel);
            root.Add(settingsContainer);
            root.Add(buttonContainer);
            root.style.minWidth = 200;
            this.OnSelectionChange();
            return root;
        }

        private void OnSelectionChange()
        {
            this._selection = Selection.transforms;

            this._templateSelection = this._selection.Length switch
            {
                0 => null,
                1 => this._selection[0],
                _ => this._templateSelection
            };

            if (this._selection.Length > 1 && this._templateSelection == null)
            {
                this._templateSelection = this._selection[0];
            }

            this._selectionLabel.text = this._selection.Length switch
            {
                0 => "No Selection",
                1 => $"{this._templateSelection!.name} is template",
                _ => $"{this._selection.Length} objects. {this._templateSelection!.name} is template"
            };

            this._buildButton.SetEnabled(this._selection.Length > 0);
        }

        private void BuildGrid()
        {
            switch (this._selection.Length)
            {
                case 0:
                    break;
                case 1:
                    Undo.IncrementCurrentGroup();
                    this.InstantiateCopies(this._templateSelection);
                    this.AlignObjectsToGrid(this._selection, this._templateSelection);
                    break;
                case > 1:
                    Undo.IncrementCurrentGroup();
                    this.AlignObjectsToGrid(this._selection, this._templateSelection);
                    break;
            }

            // ReSharper disable once CoVariantArrayConversion
            Selection.objects = this._selection.Select(x => x.gameObject).ToArray();
        }

        private void InstantiateCopies(Transform template)
        {
            int copyAmount = this._gridXLabel.value * this._gridYLabel.value * this._gridZLabel.value - 1;
            var copies = new List<Transform> {template};
            for (int i = 0; i < copyAmount; i++)
            {
                Transform newObject = Object.Instantiate(template);
                copies.Add(newObject);
                Undo.RegisterCreatedObjectUndo(newObject.gameObject, "created object for grid");
            }

            this._selection = copies.ToArray();
        }

        private void AlignObjectsToGrid(IReadOnlyList<Transform> transforms, Transform template)
        {
            Matrix4x4 contextMatrix = template.localToWorldMatrix;

            for (int i = 0; i < transforms.Count; i++)
            {
                int x = i % this._gridXLabel.value;
                int y = i / this._gridXLabel.value % this._gridYLabel.value;
                int z = i / (this._gridXLabel.value * this._gridYLabel.value);

                var newLocalPosition = new Vector3(x * this._gridXSpacing.value, y * this._gridYSpacing.value, z * this._gridZSpacing.value);

                Undo.RecordObject(transforms[i], "Aligned Transform to grid");
                transforms[i].position = contextMatrix.MultiplyPoint3x4(newLocalPosition);
                transforms[i].rotation = template.rotation;
            }
        }
    }
}