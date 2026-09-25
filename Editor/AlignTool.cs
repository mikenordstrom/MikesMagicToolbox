using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;

namespace MikesMagicToolbox
{
    [Overlay(typeof(SceneView), ID, "Align")]
    public class AlignTool : Overlay
    {
        public const string ID = "AlignTool";

        private static readonly StyleEnum<FlexDirection> RowDirection = new(FlexDirection.Row);
        private bool _isLocalSpace;

        public override VisualElement CreatePanelContent()
        {
            var root = new VisualElement();

            Texture2D icon = EditorGUIUtility.FindTexture("CustomTool");

            var scopeContainer = new VisualElement {style = {flexDirection = RowDirection}};
            scopeContainer.style.justifyContent = new StyleEnum<Justify>(Justify.SpaceBetween);
            scopeContainer.style.marginBottom = 5f;
            var worldToggle = new EditorToolbarToggle("World") {value = true};
            var localToggle = new EditorToolbarToggle("Local");
            worldToggle.RegisterValueChangedCallback(_ => this.ScopeChanged(worldToggle, localToggle, false));
            localToggle.RegisterValueChangedCallback(_ => this.ScopeChanged(localToggle, worldToggle, true));
            scopeContainer.Add(worldToggle);
            scopeContainer.Add(localToggle);

            var xContainer = new VisualElement {style = {flexDirection = RowDirection}};
            var xLabel = new Label("X");
            var xLeftButton = new EditorToolbarButton(icon, () => this.AlignSelection(Axis.X, Alignment.Left));
            var xCenterButton = new EditorToolbarButton(icon, () => this.AlignSelection(Axis.X, Alignment.Center));
            var xRightButton = new EditorToolbarButton(icon, () => this.AlignSelection(Axis.X, Alignment.Right));
            xContainer.Add(xLabel);
            xContainer.Add(xLeftButton);
            xContainer.Add(xCenterButton);
            xContainer.Add(xRightButton);

            var yContainer = new VisualElement {style = {flexDirection = RowDirection}};
            var yLabel = new Label("Y");
            var yLeftButton = new EditorToolbarButton(icon, () => this.AlignSelection(Axis.Y, Alignment.Left));
            var yCenterButton = new EditorToolbarButton(icon, () => this.AlignSelection(Axis.Y, Alignment.Center));
            var yRightButton = new EditorToolbarButton(icon, () => this.AlignSelection(Axis.Y, Alignment.Right));
            yContainer.Add(yLabel);
            yContainer.Add(yLeftButton);
            yContainer.Add(yCenterButton);
            yContainer.Add(yRightButton);

            var zContainer = new VisualElement {style = {flexDirection = RowDirection}};
            var zLabel = new Label("Z");
            var zLeftButton = new EditorToolbarButton(icon, () => this.AlignSelection(Axis.Z, Alignment.Left));
            var zCenterButton = new EditorToolbarButton(icon, () => this.AlignSelection(Axis.Z, Alignment.Center));
            var zRightButton = new EditorToolbarButton(icon, () => this.AlignSelection(Axis.Z, Alignment.Right));
            zContainer.Add(zLabel);
            zContainer.Add(zLeftButton);
            zContainer.Add(zCenterButton);
            zContainer.Add(zRightButton);

            root.Add(scopeContainer);
            root.Add(xContainer);
            root.Add(yContainer);
            root.Add(zContainer);

            return root;
        }

        private void ScopeChanged(EditorToolbarToggle trueToggle, EditorToolbarToggle falseToggle, bool isLocalSpace)
        {
            trueToggle.value = true;
            falseToggle.SetValueWithoutNotify(false);
            this._isLocalSpace = isLocalSpace;
        }

        private void AlignSelection(Axis axis, Alignment alignment)
        {
            Undo.IncrementCurrentGroup();

            var currentSelection = Selection.transforms;
            float newValue = this.ProcessTransforms(currentSelection, axis, alignment);

            foreach (Transform selectedTransform in currentSelection)
            {
                Vector3 position = this._isLocalSpace ? selectedTransform.localPosition : selectedTransform.position;
                
                switch (axis)
                {
                    case Axis.X:
                        position.x = newValue;
                        break;
                    case Axis.Y:
                        position.y = newValue;
                        break;
                    case Axis.Z:
                        position.z = newValue;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(axis), axis, null);
                }

                Undo.RecordObject(selectedTransform, $"Aligned Transform {alignment} in {axis} axis");
                
                if (this._isLocalSpace)
                {
                    selectedTransform.localPosition = position;
                }
                else
                {
                    selectedTransform.position = position;
                }
            }
        }

        private float ProcessTransforms(IReadOnlyCollection<Transform> transforms, Axis axis, Alignment alignment)
        {
            if (transforms == null || transforms.Count == 0)
            {
                return 0;
            }

            float result = 0;
            switch (alignment)
            {
                case Alignment.Left:
                    result = transforms.Select(transform => this.GetValueByAxis(transform, axis)).Prepend(float.MinValue).Max();
                    break;
                case Alignment.Center:
                    float sum = transforms.Sum(transform => this.GetValueByAxis(transform, axis));
                    result = sum / transforms.Count;
                    break;
                case Alignment.Right:
                    result = transforms.Select(transform => this.GetValueByAxis(transform, axis)).Prepend(float.MaxValue).Min();
                    break;
            }

            return result;
        }

        private float GetValueByAxis(Transform transform, Axis axis)
        {
            Vector3 position = this._isLocalSpace ? transform.localPosition : transform.position;
            return axis switch
            {
                Axis.X => position.x,
                Axis.Y => position.y,
                Axis.Z => position.z,
                _ => 0
            };
        }
    }
}