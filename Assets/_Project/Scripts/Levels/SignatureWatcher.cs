using UnityEngine;
using Aula0.AI;
using Aula0.Player;

namespace Aula0.Levels
{
    /// <summary>
    /// Guardia de las firmas del Nivel 7 (decisión 2026-12-03): un guardia hostil extra que vigila la firma activa de
    /// <see cref="ProgressiveSignatureSpawner"/>. Su ruta (<see cref="DynamicPatrolRoute"/>) rodea la firma en lugar del
    /// jugador y su correa (<see cref="GuardLeash"/>) lo ancla a ella: cuando aparece una firma nueva, el guardia reaparece
    /// junto a ella, fuera de la vista del jugador (nunca durante una persecución, búsqueda o captura). Al recoger las
    /// 4 firmas se retira (se apaga en cuanto el jugador no lo ve). <see cref="TeacherAI"/> no cambia.
    /// </summary>
    [RequireComponent(typeof(TeacherAI), typeof(GuardLeash))]
    public class SignatureWatcher : MonoBehaviour
    {
        [SerializeField] ProgressiveSignatureSpawner spawner;
        [Tooltip("Ruta propia del guardia; su anillo rodea la firma activa.")]
        [SerializeField] DynamicPatrolRoute route;
        [SerializeField] float checkSeconds = 0.5f;
        [Tooltip("Al terminar las firmas se retira solo si está a más de esto (m) del jugador y fuera de su vista.")]
        [SerializeField] float retireDistance = 30f;

        TeacherAI ai;
        GuardLeash leash;
        GameObject watched;
        float timer;

        /// <summary>Firma que vigila ahora (null si aún no hay ninguna).</summary>
        public GameObject Watched => watched;
        /// <summary>Ya se recogieron todas las firmas y el guardia se retiró.</summary>
        public bool Retired { get; private set; }
        public DynamicPatrolRoute Route => route;

        void Awake()
        {
            ai = GetComponent<TeacherAI>();
            leash = GetComponent<GuardLeash>();
            if (spawner == null) spawner = FindAnyObjectByType<ProgressiveSignatureSpawner>();
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = checkSeconds;
            if (spawner == null) return;

            var current = spawner.Current != null && spawner.Current.activeInHierarchy ? spawner.Current : null;
            if (current != null && current != watched) Watch(current);
            // Entre una firma y la siguiente sigue rondando donde estaba la anterior.

            if (current == null && spawner.Total > 0 && spawner.SpawnedCount >= spawner.Total && CanRetire())
            {
                Retired = true;
                leash.SetAnchor(null);
                gameObject.SetActive(false);
            }
        }

        void Watch(GameObject signature)
        {
            watched = signature;
            Vector3 p = signature.transform.position;
            if (route != null) route.SetFocus(p);
            leash.SetAnchor(p); // la correa lo lleva junto a la firma en cuanto esté en calma
        }

        /// <summary>Vigila ya la firma actual y reaparece junto a ella (pruebas).</summary>
        public bool SnapToCurrent()
        {
            if (spawner == null || spawner.Current == null) return false;
            Watch(spawner.Current);
            return leash.RelocateNearAnchor();
        }

        bool CanRetire()
        {
            if (ai.State != TeacherState.Patrol && ai.State != TeacherState.ReturnToPatrol) return false;
            var player = PlayerRoot.Instance;
            if (player == null) return true;
            Vector3 d = transform.position - player.transform.position;
            if (new Vector2(d.x, d.z).magnitude < retireDistance) return false;
            var cam = Camera.main;
            if (cam == null) return true;
            Vector3 v = cam.WorldToViewportPoint(transform.position + Vector3.up);
            return !(v.z > 0f && v.x > -0.1f && v.x < 1.1f && v.y > -0.1f && v.y < 1.1f);
        }
    }
}
