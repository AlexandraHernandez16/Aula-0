using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Configura URP para Aula 0 sin migrar nada: añade SSAO y Decals al renderer PC existente y crea el perfil de
    /// postprocesado reutilizable (ACES, saturación reducida con tinte verde, bloom sutil, viñeta, grano).
    /// </summary>
    public static class RenderSetup
    {
        const string RendererPath = "Assets/Settings/PC_Renderer.asset";
        public const string ProfilePath = EdUtil.Root + "/Settings/PostProcessing/Aula0_PostProcess.asset";

        public static List<string> Log = new List<string>();

        public static void ConfigureRenderer()
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (data == null) { Log.Add("AVISO: no se encontró " + RendererPath + "; SSAO/Decals no configurados."); return; }

            foreach (var f in data.rendererFeatures) Log.Add("Renderer feature existente: " + (f != null ? f.GetType().Name : "null"));

            var ssao = AddFeature<ScreenSpaceAmbientOcclusion>(data, "ScreenSpaceAmbientOcclusion");
            if (ssao != null)
            {
                // Los ajustes de SSAO no son públicos en esta versión de URP: se escriben vía SerializedObject.
                var so = new SerializedObject(ssao);
                var intensity = so.FindProperty("m_Settings.Intensity");
                var radius = so.FindProperty("m_Settings.Radius");
                if (intensity != null) intensity.floatValue = 0.9f;
                if (radius != null) radius.floatValue = 0.35f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(ssao);
            }
            AddFeature<DecalRendererFeature>(data, "DecalRendererFeature");

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
        }

        static T AddFeature<T>(UniversalRendererData data, string name) where T : ScriptableRendererFeature
        {
            foreach (var f in data.rendererFeatures)
                if (f is T existing) { Log.Add(name + " ya existía en el renderer."); return existing; }

            var feature = ScriptableObject.CreateInstance<T>();
            feature.name = name;
            AssetDatabase.AddObjectToAsset(feature, data);
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId))
            {
                Log.Add("AVISO: no se pudo obtener el id local de " + name);
                return null;
            }

            var so = new SerializedObject(data);
            var features = so.FindProperty("m_RendererFeatures");
            var map = so.FindProperty("m_RendererFeatureMap");
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            so.ApplyModifiedPropertiesWithoutUndo();
            Log.Add(name + " añadido al renderer PC.");
            return feature;
        }

        public static VolumeProfile CreateVolumeProfile()
        {
            EdUtil.EnsureFolder(EdUtil.Root + "/Settings/PostProcessing");
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (existing != null)
            {
                // Perfil ya creado: se reajusta para que el nivel no quede tan oscuro.
                if (existing.TryGet(out ColorAdjustments c)) c.postExposure.Override(0.7f);
                if (existing.TryGet(out Vignette v)) v.intensity.Override(0.26f);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                return existing;
            }

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);

            var tone = Add<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.ACES);

            var color = Add<ColorAdjustments>(profile);
            color.saturation.Override(-28f);
            color.colorFilter.Override(new Color(0.93f, 1f, 0.93f));
            color.contrast.Override(8f);
            color.postExposure.Override(0.7f);

            var bloom = Add<Bloom>(profile);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.3f);
            bloom.scatter.Override(0.6f);

            var vignette = Add<Vignette>(profile);
            vignette.color.Override(Color.black);
            vignette.intensity.Override(0.26f);
            vignette.smoothness.Override(0.5f);

            var grain = Add<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.18f);
            grain.response.Override(0.8f);

            var lens = Add<LensDistortion>(profile);
            lens.intensity.Override(0f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        public const string VhsProfilePath = EdUtil.Root + "/Settings/PostProcessing/Aula0_VHS.asset";

        /// <summary>
        /// Perfil del filtro VHS de la cámara de mano (se mezcla sobre el principal con el peso del Volume). Look de cinta casera:
        /// tinte amarillo-oliva cálido, negros levantados, imagen suave, franjas de color en los bordes y grano fino.
        /// Se actualiza en el mismo asset para no romper la referencia de la escena.
        /// </summary>
        public static VolumeProfile CreateVhsProfile()
        {
            EdUtil.EnsureFolder(EdUtil.Root + "/Settings/PostProcessing");
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VhsProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VhsProfilePath);
            }
            else
            {
                foreach (var old in profile.components.ToArray())
                {
                    if (old == null) continue;
                    AssetDatabase.RemoveObjectFromAsset(old);
                    Object.DestroyImmediate(old, true);
                }
                profile.components.Clear();
            }

            var ca = Add<ChromaticAberration>(profile);
            ca.intensity.Override(1f);

            var soft = Add<DepthOfField>(profile);          // suaviza toda la imagen: resolución baja de cinta
            soft.mode.Override(DepthOfFieldMode.Gaussian);
            soft.gaussianStart.Override(0f);
            soft.gaussianEnd.Override(0.5f);
            soft.gaussianMaxRadius.Override(1.25f);

            var grain = Add<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin2);
            grain.intensity.Override(0.38f);
            grain.response.Override(0.6f);

            var lens = Add<LensDistortion>(profile);
            lens.intensity.Override(-0.12f);

            var lgg = Add<LiftGammaGain>(profile);          // negros levantados y tono cálido, como una cinta gastada
            lgg.lift.Override(new Vector4(1f, 0.97f, 0.78f, 0.05f));
            lgg.gamma.Override(new Vector4(1f, 0.99f, 0.88f, 0.12f));
            lgg.gain.Override(new Vector4(1f, 0.97f, 0.80f, 0.1f));

            var color = Add<ColorAdjustments>(profile);
            color.saturation.Override(-12f);
            color.contrast.Override(8f);
            color.postExposure.Override(1.1f);
            color.colorFilter.Override(new Color(1f, 0.93f, 0.55f));

            var vignette = Add<Vignette>(profile);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.6f);
            vignette.color.Override(new Color(0.06f, 0.05f, 0.01f));

            var bloom = Add<Bloom>(profile);
            bloom.intensity.Override(0.6f);
            bloom.threshold.Override(0.8f);
            bloom.tint.Override(new Color(1f, 0.95f, 0.7f));

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var c = profile.Add<T>(true);
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }
    }
}
