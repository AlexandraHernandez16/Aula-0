using UnityEngine;
using UnityEngine.SceneManagement;
using Aula0.Interaction;
using Aula0.UI;

namespace Aula0.AI
{
    /// <summary>
    /// Engancha los complementos de la Fase 6 a los profesores hostiles sin editar <see cref="TeacherAI"/>, prefabs ni
    /// constructores: al cargar cada escena (y cada segundo, por si un hostil se activa más tarde) recorre
    /// <see cref="TeacherAI.All"/> y añade <see cref="HostileCameraReveal"/> y, si no tiene ya <see cref="GuardScreamer"/>,
    /// <see cref="CaptureScreamer"/>. Un hostil es todo objeto con <see cref="TeacherAI"/>; los inofensivos
    /// (<see cref="HarmlessTeacherAI"/>) nunca reciben nada.
    /// </summary>
    public class TeacherAddonBootstrap : MonoBehaviour
    {
        static TeacherAddonBootstrap instance;
        float timer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (instance == null)
            {
                var go = new GameObject("_TeacherAddonBootstrap") { hideFlags = HideFlags.HideInHierarchy };
                DontDestroyOnLoad(go);
                instance = go.AddComponent<TeacherAddonBootstrap>();
            }
            AttachAll();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AttachAll();

        void Update()
        {
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 1f;
            AttachAll();
        }

        /// <summary>Añade los complementos que falten a cada hostil activo. Es idempotente.</summary>
        public static void AttachAll()
        {
            for (int i = 0; i < TeacherAI.All.Count; i++)
            {
                var t = TeacherAI.All[i];
                if (t != null) Attach(t.gameObject);
            }
        }

        static void Attach(GameObject go)
        {
            if (go.GetComponent<HarmlessTeacherAI>() != null) return;
            if (go.GetComponent<HostileCameraReveal>() == null) go.AddComponent<HostileCameraReveal>();
            if (go.GetComponent<GuardScreamer>() == null && go.GetComponent<CaptureScreamer>() == null) go.AddComponent<CaptureScreamer>();
        }
    }
}
