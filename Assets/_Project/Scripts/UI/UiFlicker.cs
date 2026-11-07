using UnityEngine;
using UnityEngine.UI;

namespace Aula0.UI
{
    /// <summary>Parpadeo irregular tipo fluorescente defectuoso para el título: estable con apagones breves.</summary>
    [RequireComponent(typeof(Graphic))]
    public class UiFlicker : MonoBehaviour
    {
        Graphic graphic;
        Color baseColor;
        float timer, level = 1f;
        int toggles;

        void Awake()
        {
            graphic = GetComponent<Graphic>();
            baseColor = graphic.color;
            timer = Random.Range(2f, 5f);
        }

        void Update()
        {
            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f)
            {
                if (toggles > 0)
                {
                    toggles--;
                    level = Random.value < 0.5f ? Random.Range(0.05f, 0.25f) : Random.Range(0.6f, 1f);
                    timer = Random.Range(0.03f, 0.14f);
                }
                else
                {
                    level = 1f;
                    toggles = Random.value < 0.6f ? Random.Range(3, 8) : 0;
                    timer = toggles > 0 ? 0.02f : Random.Range(2.5f, 7f);
                }
            }
            var c = baseColor;
            c.a = baseColor.a * Mathf.Lerp(level, 1f, 0.15f);
            graphic.color = c;
        }
    }
}
