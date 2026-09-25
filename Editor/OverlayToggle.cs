using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;

namespace MikesMagicToolbox
{
    [EditorToolbarElement(ID, typeof(SceneView))]
    public sealed class OverlayToggle : EditorToolbarToggle
    {
        private const string ID = "OverlayToggle";
        private readonly Overlay _overlayInstance;
        
        public OverlayToggle(Overlay overlayInstance, bool compactView, Texture2D icon)
        {
            this.text = compactView ? "" : overlayInstance.displayName;
            this._overlayInstance = overlayInstance;
            
            if (compactView)
            {
                this.icon = icon;
                this.offIcon = icon;
            }
            
            this.RegisterValueChangedCallback(this.ToggleOverlay);
            
            // Using delayCall to ensure value is correctly initialized after overlays have been created
            EditorApplication.delayCall += () =>
            {
                this.value = this._overlayInstance.displayed;
            };
        }

        private void ToggleOverlay(ChangeEvent<bool> evt)
        {
            if (this._overlayInstance == null)
            {
                return;
            }
            
            this._overlayInstance.displayed = evt.newValue;
        }
    }
}