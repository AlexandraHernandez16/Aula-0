using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aula0.EditorTools
{
    /// <summary>Utilidades comunes de las herramientas de construcción del proyecto.</summary>
    public static class EdUtil
    {
        public const string Root = "Assets/_Project";

        public static void EnsureFolder(string assetPath)
        {
            assetPath = assetPath.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(assetPath));
        }

        /// <summary>Carga el asset si existe o crea uno nuevo del tipo indicado.</summary>
        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            var created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        /// <summary>Asigna un campo serializado (incluso privado con [SerializeField]) mediante SerializedObject.</summary>
        public static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[EdUtil] {target.GetType().Name} no tiene el campo serializado '{field}'."); return; }
            switch (p.propertyType)
            {
                case SerializedPropertyType.ObjectReference: p.objectReferenceValue = (Object)value; break;
                case SerializedPropertyType.String: p.stringValue = (string)value; break;
                case SerializedPropertyType.Float: p.floatValue = System.Convert.ToSingle(value); break;
                case SerializedPropertyType.Integer: p.intValue = System.Convert.ToInt32(value); break;
                case SerializedPropertyType.Boolean: p.boolValue = (bool)value; break;
                case SerializedPropertyType.Vector2: p.vector2Value = (Vector2)value; break;
                case SerializedPropertyType.Vector3: p.vector3Value = (Vector3)value; break;
                case SerializedPropertyType.Color: p.colorValue = (Color)value; break;
                case SerializedPropertyType.Enum: p.enumValueIndex = System.Convert.ToInt32(value); break;
                default: Debug.LogError($"[EdUtil] Tipo no soportado en '{field}': {p.propertyType}"); break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetObjects(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[EdUtil] {target.GetType().Name} no tiene el campo '{field}'."); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
