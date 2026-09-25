using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace MikesMagicToolbox.Utilities
{
    public static class InspectorUtilities
    {
        private struct TransformData
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Scale;
            public bool HasData;
        }

        private static TransformData _clipboard;
        
        public static void MoveToView()
        {
            Transform selection = Selection.activeTransform;
            if (selection == null)
            {
                return;
            }
            
            Camera editorCamera = EditorWindow.GetWindow<SceneView>().camera;
            var ray = new Ray(editorCamera.transform.position, editorCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, 10f))
            {
                Undo.RecordObject(selection, "Move To View");
                selection.position = hit.point;
            }
            else
            {
                selection.position = editorCamera.transform.position + editorCamera.transform.forward * 4f;
            }
        }
        
        public static void ZeroTransform()
        {
            Transform selection = Selection.activeTransform;

            Quaternion parentRotation = selection.localRotation;
            Vector3 parentScale = selection.localScale;
            Matrix4x4 matrix = selection.localToWorldMatrix;

            for (int i = 0; i < selection.childCount; i++)
            {
                Transform child = selection.GetChild(i);
                Undo.RecordObject(child, "Zero Transform");

                child.position = matrix.MultiplyPoint3x4(child.position);
                child.rotation = matrix.rotation * parentRotation * child.localRotation;
                child.localScale = Vector3.Scale(child.localScale, parentScale);
            }

            Undo.RecordObject(selection, "Zero Transform");
            selection.localPosition = Vector3.zero;
            selection.localRotation = Quaternion.identity;
            selection.localScale = Vector3.one;
            
            var so = new SerializedObject(selection);
            SerializedProperty eulerHint = so.FindProperty("m_LocalEulerAnglesHint");

            if (eulerHint != null)
            {
                eulerHint.vector3Value = Vector3.zero;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        [MenuItem("Tools/Transform/Copy Transform #&C")]
        public static void CopyTransform()
        {
            Transform selection = Selection.activeTransform;
            if (selection == null)
            {
                return;
            }
            
            ComponentUtility.CopyComponent(selection);
            _clipboard = new TransformData
            {
                Position = selection.position,
                Rotation = selection.rotation,
                Scale = selection.localScale,
                HasData = true
            };
        }

        [MenuItem("Tools/Transform/Paste Transform #&V")]
        public static void PasteTransform()
        {
            var selection = Selection.gameObjects;
            if (selection == null || selection.Length == 0)
            {
                return;
            }

            foreach (GameObject selectedObject in selection)
            {
                ComponentUtility.PasteComponentValues(selectedObject.transform);
            }
        }

        public static void PastePosition()
        {
            var selection = Selection.gameObjects;
            if (selection == null || selection.Length == 0 || !_clipboard.HasData)
            {
                return;
            }

            foreach (GameObject selectedGameObject in selection)
            {
                Undo.RecordObject(selectedGameObject.transform, "Paste Position");
                selectedGameObject.transform.position = _clipboard.Position;
            }
        }

        public static void PasteRotation()
        {
            var selection = Selection.gameObjects;
            if (selection == null || selection.Length == 0 || !_clipboard.HasData)
            {
                return;
            }

            foreach (GameObject selectedGameObject in selection)
            {
                Undo.RecordObject(selectedGameObject.transform, "Paste Rotation");
                selectedGameObject.transform.rotation = _clipboard.Rotation;
            }
        }

        public static void PasteScale()
        {
            var selection = Selection.gameObjects;
            if (selection == null || selection.Length == 0 || !_clipboard.HasData)
            {
                return;
            }

            foreach (GameObject selectedGameObject in selection)
            {
                Undo.RecordObject(selectedGameObject.transform, "Paste Scale");
                selectedGameObject.transform.localScale = _clipboard.Scale;
            }
        }

        public static void SnapToGround()
        {
            var sortedObjects = Selection.gameObjects.OrderBy(obj => obj.transform.position.y).ToArray();

            foreach (GameObject obj in sortedObjects)
            {
                if (Physics.Raycast(obj.transform.position, Vector3.down, out RaycastHit hit, 1000f))
                {
                    Undo.RecordObject(obj.transform, "Drop To Ground");
                    obj.transform.position = hit.point;
                }
                else
                {
                    Debug.LogWarning($"No Ground beneath {obj.name} to drop selection to.");
                }
            }
        }
    }
}