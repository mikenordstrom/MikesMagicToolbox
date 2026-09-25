using System;
using MikesMagicToolbox.Utilities;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace MikesMagicToolbox
{
    [Overlay(typeof(SceneView), ID, "Randomizer")]
    public class Randomizer : Overlay
    {
        public const string ID = "Randomizer";
        private readonly StyleEnum<DisplayStyle> _displayFlex = new(DisplayStyle.Flex);
        private readonly StyleEnum<DisplayStyle> _displayNone = new(DisplayStyle.None);
        private readonly StyleEnum<FlexDirection> _rowDirection = new(FlexDirection.Row);
        private VisualElement _positionContainer;

        private Vector3 _positionMax;
        private Vector3 _positionMin;
        private Vector3 _positionSnap;
        private ToolbarToggle _positionToggle;

        private Button _randomizeButton;
        private VisualElement _rotationContainer;

        private Vector3 _rotationMax;
        private Vector3 _rotationMin;
        private Vector3 _rotationSnap;
        private ToolbarToggle _rotationToggle;
        private VisualElement _scaleContainer;

        private Vector3 _scaleMax;
        private Vector3 _scaleMin;
        private Vector3 _scaleSnap;
        private ToolbarToggle _scaleToggle;
        private Transform[] _selectedTransforms;

        public override VisualElement CreatePanelContent()
        {
            Selection.selectionChanged -= this.OnSelectionChange;
            Selection.selectionChanged += this.OnSelectionChange;

            // Setup of root & window size;
            var root = new VisualElement();
            root.style.minWidth = 260f;
            root.style.minHeight = 100f;
            root.style.paddingBottom = 5f;
            root.style.paddingLeft = 5f;
            root.style.paddingRight = 5f;
            root.style.paddingTop = 5f;

            // Toggle Buttons for selecting which attributes to randomize
            var toggleContainer = new VisualElement();
            toggleContainer.style.flexDirection = this._rowDirection;
            this._positionToggle = CreateToggleButton("Position", 3);
            this._rotationToggle = CreateToggleButton("Rotation", 3);
            this._scaleToggle = CreateToggleButton("Scale", 3);

            this._positionToggle.RegisterValueChangedCallback(this.ToggleButtonCallback);
            this._rotationToggle.RegisterValueChangedCallback(this.ToggleButtonCallback);
            this._scaleToggle.RegisterValueChangedCallback(this.ToggleButtonCallback);

            toggleContainer.Add(this._positionToggle);
            toggleContainer.Add(this._rotationToggle);
            toggleContainer.Add(this._scaleToggle);

            // Load prefs needs to happen after the toggles are created but before the containers are created due to data binding
            this.LoadEditorPrefs();

            // Container Creation for value callbacks
            this._positionContainer = CreateContainer("Position", this._positionMin, this._positionMax, this._positionSnap, evt =>
            {
                this._positionMin = evt.newValue;
                this.SaveEditorPrefs();
            }, evt =>
            {
                this._positionMax = evt.newValue;
                this.SaveEditorPrefs();
            }, evt =>
            {
                this._positionSnap = evt.newValue;
                this.SaveEditorPrefs();
            });

            this._rotationContainer = CreateContainer("Rotation", this._rotationMin, this._rotationMax, this._rotationSnap, evt =>
            {
                this._rotationMin = evt.newValue;
                this.SaveEditorPrefs();
            }, evt =>
            {
                this._rotationMax = evt.newValue;
                this.SaveEditorPrefs();
            }, evt =>
            {
                this._rotationSnap = evt.newValue;
                this.SaveEditorPrefs();
            });

            this._scaleContainer = CreateContainer("Scale", this._scaleMin, this._scaleMax, this._scaleSnap, evt =>
            {
                this._scaleMin = evt.newValue;
                this.SaveEditorPrefs();
            }, evt =>
            {
                this._scaleMax = evt.newValue;
                this.SaveEditorPrefs();
            }, evt =>
            {
                this._scaleSnap = evt.newValue;
                this.SaveEditorPrefs();
            });

            // execute button creation
            this._randomizeButton = new Button(this.OnRandomized) {text = "Randomize"};

            // Tree setup
            root.Add(toggleContainer);
            root.Add(this._positionContainer);
            root.Add(this._rotationContainer);
            root.Add(this._scaleContainer);
            root.Add(this._randomizeButton);

            // Call selection change & Toggle change straight away;
            this.ToggleButtonCallback(null);
            this.OnSelectionChange();
            return root;
        }

        private void OnRandomized()
        {
            // ReSharper disable once CoVariantArrayConversion
            Undo.RecordObjects(this._selectedTransforms, "Randomized Transform");
            foreach (Transform transform in this._selectedTransforms)
            {
                if (this._positionToggle.value)
                {
                    Vector3 delta = GetRandomVector3(this._positionMin, this._positionMax);
                    delta = SnapVector3ToIncrement(delta, this._positionSnap);
                    transform.localPosition += delta;
                }

                if (this._rotationToggle.value)
                {
                    Vector3 delta = GetRandomVector3(this._rotationMin, this._rotationMax);
                    Vector3 eulerAngles = transform.localEulerAngles + delta;
                    eulerAngles = SnapVector3ToIncrement(eulerAngles, this._rotationSnap);
                    transform.localRotation = Quaternion.Euler(eulerAngles);
                }

                if (this._scaleToggle.value)
                {
                    Vector3 delta = GetRandomVector3(this._scaleMin, this._scaleMax);
                    delta = SnapVector3ToIncrement(delta, this._scaleSnap);
                    transform.localScale += delta;
                }
            }
        }
        
        private static Vector3 SnapVector3ToIncrement(Vector3 value, Vector3 snap)
        {
            return new Vector3(
                snap.x != 0f ? Mathf.Round(value.x / snap.x) * snap.x : value.x,
                snap.y != 0f ? Mathf.Round(value.y / snap.y) * snap.y : value.y,
                snap.z != 0f ? Mathf.Round(value.z / snap.z) * snap.z : value.z
            );
        }

        private static Vector3 GetRandomVector3(Vector3 min, Vector3 max)
        {
            return new Vector3(Random.Range(min.x, max.x), Random.Range(min.y, max.y), Random.Range(min.z, max.z));
        }

        private static VisualElement CreateContainer(
            string title, Vector3 minValue, Vector3 maxValue, Vector3 snapValue, EventCallback<ChangeEvent<Vector3>> callbackMin,
            EventCallback<ChangeEvent<Vector3>> callbackMax, EventCallback<ChangeEvent<Vector3>> callbackSnap)
        {
            float minLabelWidth = 35f;
            var newContainer = new VisualElement {style = {paddingTop = 5f}};
            var titleContainer = new Label(title);
            var minContainer = new VisualElement {style = {flexDirection = new StyleEnum<FlexDirection>(FlexDirection.Row)}};
            var minLabel = new Label("Min") {style = {minWidth = minLabelWidth, unityTextAlign = new StyleEnum<TextAnchor>(TextAnchor.MiddleRight)}};
            minContainer.Add(minLabel);
            minContainer.Add(CreateVector3Field(minValue, callbackMin));
            var maxContainer = new VisualElement {style = {flexDirection = new StyleEnum<FlexDirection>(FlexDirection.Row)}};
            var maxLabel = new Label("Max") {style = {minWidth = minLabelWidth, unityTextAlign = new StyleEnum<TextAnchor>(TextAnchor.MiddleRight)}};
            maxContainer.Add(maxLabel);
            maxContainer.Add(CreateVector3Field(maxValue, callbackMax));
            var snapContainer = new VisualElement {style = {flexDirection = new StyleEnum<FlexDirection>(FlexDirection.Row)}};
            var snapLabel = new Label("Snap") {style = {minWidth = minLabelWidth, unityTextAlign = new StyleEnum<TextAnchor>(TextAnchor.MiddleRight)}};
            snapContainer.Add(snapLabel);
            snapContainer.Add(CreateVector3Field(snapValue, callbackSnap));

            newContainer.Add(titleContainer);
            newContainer.Add(minContainer);
            newContainer.Add(maxContainer);
            newContainer.Add(snapContainer);
            return newContainer;
        }

        private static Vector3Field CreateVector3Field(Vector3 defaultValue, EventCallback<ChangeEvent<Vector3>> onChangeCallback)
        {
            var field = new Vector3Field();
            field.style.flexGrow = 1f;
            UIElementUtilities.RecursivelyHideLabels(field);
            field.RegisterCallback(onChangeCallback);
            field.value = defaultValue;
            return field;
        }

        private void ToggleButtonCallback(ChangeEvent<bool> evt)
        {
            this._positionContainer.style.display = this._positionToggle.value ? this._displayFlex : this._displayNone;
            this._rotationContainer.style.display = this._rotationToggle.value ? this._displayFlex : this._displayNone;
            this._scaleContainer.style.display = this._scaleToggle.value ? this._displayFlex : this._displayNone;

            bool attributeVisible = this._positionToggle.value || this._rotationToggle.value || this._scaleToggle.value;
            // Add label if not visible

            this._selectedTransforms ??= Array.Empty<Transform>();
            this._randomizeButton.SetEnabled(attributeVisible && this._selectedTransforms.Length > 0);

            if (evt != null)
            {
                this.SaveEditorPrefs();
            }
        }

        private void OnSelectionChange()
        {
            this._selectedTransforms = Selection.transforms;
            this.ToggleButtonCallback(null);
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

        private void SaveEditorPrefs()
        {
            EditorPrefs.SetBool("PositionToggle", this._positionToggle.value);
            EditorPrefs.SetString("PositionMin", JsonUtility.ToJson(this._positionMin));
            EditorPrefs.SetString("PositionMax", JsonUtility.ToJson(this._positionMax));
            EditorPrefs.SetString("PositionSnap", JsonUtility.ToJson(this._positionSnap));
            EditorPrefs.SetBool("RotationToggle", this._rotationToggle.value);
            EditorPrefs.SetString("RotationMin", JsonUtility.ToJson(this._rotationMin));
            EditorPrefs.SetString("RotationMax", JsonUtility.ToJson(this._rotationMax));
            EditorPrefs.SetString("RotationSnap", JsonUtility.ToJson(this._rotationSnap));
            EditorPrefs.SetBool("ScaleToggle", this._scaleToggle.value);
            EditorPrefs.SetString("ScaleMin", JsonUtility.ToJson(this._scaleMin));
            EditorPrefs.SetString("ScaleMax", JsonUtility.ToJson(this._scaleMax));
            EditorPrefs.SetString("ScaleSnap", JsonUtility.ToJson(this._scaleSnap));
        }

        private void LoadEditorPrefs()
        {
            if (EditorPrefs.HasKey("PositionToggle"))
            {
                this._positionToggle.value = EditorPrefs.GetBool("PositionToggle");
            }

            if (EditorPrefs.HasKey("PositionMin"))
            {
                this._positionMin = JsonUtility.FromJson<Vector3>(EditorPrefs.GetString("PositionMin"));
            }

            if (EditorPrefs.HasKey("PositionMax"))
            {
                this._positionMax = JsonUtility.FromJson<Vector3>(EditorPrefs.GetString("PositionMax"));
            }

            if (EditorPrefs.HasKey("PositionSnap"))
            {
                this._positionSnap = JsonUtility.FromJson<Vector3>(EditorPrefs.GetString("PositionSnap"));
            }

            if (EditorPrefs.HasKey("RotationToggle"))
            {
                this._rotationToggle.value = EditorPrefs.GetBool("RotationToggle");
            }

            if (EditorPrefs.HasKey("RotationMin"))
            {
                this._rotationMin = JsonUtility.FromJson<Vector3>(EditorPrefs.GetString("RotationMin"));
            }

            if (EditorPrefs.HasKey("RotationMax"))
            {
                this._rotationMax = JsonUtility.FromJson<Vector3>(EditorPrefs.GetString("RotationMax"));
            }
            
            if (EditorPrefs.HasKey("RotationSnap"))
            {
                this._rotationSnap = JsonUtility.FromJson<Vector3>(EditorPrefs.GetString("RotationSnap"));
            }

            if (EditorPrefs.HasKey("ScaleToggle"))
            {
                this._scaleToggle.value = EditorPrefs.GetBool("ScaleToggle");
            }

            if (EditorPrefs.HasKey("ScaleMin"))
            {
                this._scaleMin = JsonUtility.FromJson<Vector3>(EditorPrefs.GetString("ScaleMin"));
            }

            if (EditorPrefs.HasKey("ScaleMax"))
            {
                this._scaleMax = JsonUtility.FromJson<Vector3>(EditorPrefs.GetString("ScaleMax"));
            }
            
            if (EditorPrefs.HasKey("ScaleSnap"))
            {
                this._scaleSnap = JsonUtility.FromJson<Vector3>(EditorPrefs.GetString("ScaleSnap"));
            }
        }
    }
}