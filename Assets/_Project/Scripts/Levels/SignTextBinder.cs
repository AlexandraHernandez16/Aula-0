using UnityEngine;

namespace Aula0.Levels
{
    /// <summary>
    /// Los TextMesh usan el atlas de una fuente dinámica que se reconstruye en ejecución. Este componente enlaza el
    /// atlas actual al material de los rótulos (shader con prueba de profundidad) y lo actualiza si se reconstruye.
    /// Usa una instancia de material en memoria para no modificar el asset del proyecto.
    /// </summary>
    public class SignTextBinder : MonoBehaviour
    {
        Material runtimeMaterial;

        void Awake()
        {
            Font.textureRebuilt += OnRebuilt;
            Bind();
        }

        void OnDestroy() => Font.textureRebuilt -= OnRebuilt;

        void OnRebuilt(Font font) => Bind();

        void Bind()
        {
            foreach (var tm in FindObjectsByType<TextMesh>())
            {
                if (tm.font == null) continue;
                var renderer = tm.GetComponent<MeshRenderer>();
                if (renderer == null || renderer.sharedMaterial == null) continue;

                if (runtimeMaterial == null) runtimeMaterial = new Material(renderer.sharedMaterial) { name = "M_SignText (runtime)" };
                tm.font.RequestCharactersInTexture(tm.text, tm.fontSize, tm.fontStyle);
                runtimeMaterial.mainTexture = tm.font.material.mainTexture;
                renderer.sharedMaterial = runtimeMaterial;
            }
        }
    }
}
