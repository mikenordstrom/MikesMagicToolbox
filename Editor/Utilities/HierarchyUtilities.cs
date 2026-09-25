using UnityEditor;
using UnityEngine;

namespace MikesMagicToolbox.Utilities
{
    public static class HierarchyUtilities
    {
        public static void CreateParent()
        {
            Undo.IncrementCurrentGroup();

            var selectedTransforms = Selection.transforms;
            if (selectedTransforms.Length == 0)
            {
                return;
            }
            
            var newParent = new GameObject {transform = {position = selectedTransforms[0].position, rotation = selectedTransforms[0].rotation}};
            Undo.RegisterCreatedObjectUndo(newParent.gameObject, "Created Parent");
            
            newParent.transform.SetParent(selectedTransforms[0].parent, true);
            newParent.name = selectedTransforms[0].name;
            foreach (Transform selectedTransform in selectedTransforms)
            {
                Undo.SetTransformParent(selectedTransform, newParent.transform, true, "Set Parent");
            }

            Selection.activeTransform = newParent.transform;
        }

        public static void CreateIndividualParents()
        {
            Undo.IncrementCurrentGroup();

            var selectedTransforms = Selection.transforms;
            if (selectedTransforms.Length == 0)
            {
                return;
            }
            
            foreach (Transform selectedTransform in selectedTransforms)
            {
                var newParent = new GameObject {transform = {position = selectedTransform.position, rotation = selectedTransform.rotation}};
                Undo.RegisterCreatedObjectUndo(newParent.gameObject, "Created Parent");
                newParent.transform.SetParent(selectedTransform.parent, true);
                newParent.name = selectedTransform.name;
                Undo.SetTransformParent(selectedTransform, newParent.transform, true, "Set Parent");
            }
        }

        public static void CreateEmpty()
        {
            Undo.IncrementCurrentGroup();
            
            Transform selectedTransform = Selection.activeTransform;
            Vector3 position = selectedTransform ? selectedTransform.position : Vector3.zero;
            Quaternion rotation = selectedTransform ? selectedTransform.rotation : Quaternion.identity;

            Transform empty = new GameObject().transform;
            empty.SetParent(selectedTransform ? selectedTransform : null);
            empty.name = "Empty";
            empty.position = position;
            empty.rotation = rotation;
            empty.localScale = Vector3.one;

            Selection.activeTransform = empty;
            Undo.RegisterCreatedObjectUndo(empty.gameObject, "Created Empty");
        }

        public static void CreateCube()
        {
            Undo.IncrementCurrentGroup();
            
            Transform selectedTransform = Selection.activeTransform;
            Vector3 position = selectedTransform ? selectedTransform.position : Vector3.zero;
            Quaternion rotation = selectedTransform ? selectedTransform.rotation : Quaternion.identity;

            Transform cube = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            cube.SetParent(selectedTransform ? selectedTransform : null);
            cube.name = "Cube";
            cube.position = position;
            cube.rotation = rotation;
            cube.localScale = Vector3.one;

            Selection.activeTransform = cube;
            Undo.RegisterCreatedObjectUndo(cube.gameObject, "Created Cube");
        }
    }
}