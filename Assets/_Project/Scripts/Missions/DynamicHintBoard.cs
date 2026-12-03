using UnityEngine;

namespace Aula0.Missions
{
    /// <summary>
    /// Pizarrón en el mundo que muestra la descripción y la pista del objetivo actual. Se usa en el CDS
    /// (Nivel 8) para que el jugador no dependa solo del HUD: al pasar por la sala de juntas lee la
    /// pista física y entiende a dónde ir.
    /// </summary>
    public class DynamicHintBoard : MonoBehaviour
    {
        [SerializeField] TextMesh target;
        [Tooltip("Qué mostrar cuando ya está cumplida toda la misión (puerta real abierta).")]
        [SerializeField, TextArea(2, 4)] string completedText = "PUERTA REAL ABIERTA\n→ al sur";
        [Tooltip("Qué mostrar si no hay misión activa (fallback).")]
        [SerializeField, TextArea(2, 4)] string idleText = "";

        string lastKey = "";

        void Reset() { if (target == null) target = GetComponentInChildren<TextMesh>(); }

        void LateUpdate()
        {
            if (target == null) return;
            var mm = MissionManager.Instance;

            string next, key;
            if (mm == null || mm.Mission == null)
            {
                next = idleText;
                key = "idle";
            }
            else if (mm.IsMissionComplete)
            {
                next = completedText;
                key = "done";
            }
            else
            {
                var o = mm.CurrentObjective;
                if (o == null) { next = idleText; key = "idle"; }
                else
                {
                    string suffix = mm.ProgressSuffix(o.id);
                    string desc = o.description + suffix;
                    next = string.IsNullOrEmpty(o.hint) ? desc : desc + "\n\n" + o.hint;
                    key = o.id + suffix;
                }
            }

            if (key == lastKey) return;
            lastKey = key;
            target.text = next;
        }
    }
}
