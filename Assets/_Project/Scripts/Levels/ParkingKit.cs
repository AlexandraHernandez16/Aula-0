using UnityEngine;

namespace Aula0.Levels
{
    /// <summary>
    /// Piezas con las que <see cref="ParkingWorld"/> genera el estacionamiento infinito del Nivel 7: autos (con sus
    /// variantes anómalas), islas con luminaria y palmera, palmeras, luminarias, piezas especiales (plaza de la fuente,
    /// fuentes rotas, inicio, salida…) y materiales de las marcas del asfalto, halos y bruma. Lo llena Level07Builder.
    /// </summary>
    [CreateAssetMenu(menuName = "Aula 0/Kit del estacionamiento (Nivel 7)", fileName = "L07_ParkingKit")]
    public class ParkingKit : ScriptableObject
    {
        [System.Serializable]
        public class CarKind
        {
            public string name;
            public GameObject prefab;
            [Tooltip("Probabilidad relativa de aparecer.")]
            public float weight = 1f;
            public Mesh mesh, noWheels, cut;
            [Tooltip("z local donde corta la variante «cortada».")]
            public float cutZ;
            public float halfWidth, frontZ, rearZ, tailY, clearance, roofY;
            public Vector3 lowerCenter, lowerSize, cabinCenter, cabinSize;
            [Tooltip("Color característico del modelo: si hay, se usa el 80 % de las veces (si no, un color normal).")]
            public Material[] signaturePaints;
        }

        [Header("Bloques")]
        public float chunkSize = 34f;

        [Header("Autos")]
        public CarKind[] cars;
        [Tooltip("Camioneta con HideSpot (se puede uno esconder debajo).")]
        public GameObject suvHide;
        [Tooltip("Sedán con la puerta abierta y la luz de cortesía encendida.")]
        public GameObject sedanDoorOpen;
        public Material[] paints;
        public Material unloaded, tailOn, tailOff, glass, glassLit;

        [Header("Decorado")]
        public GameObject island;
        public GameObject alleySegment;
        public GameObject[] palms;
        [Tooltip("Árboles de hoja ancha (se mezclan con las palmeras en islas y zonas escasas).")]
        public GameObject[] trees;
        [Tooltip("Motos: algunas hileras son estacionamiento de motos, como en la universidad.")]
        public GameObject[] motos;
        public GameObject pathLamp;
        public GameObject debris;
        [Tooltip("Objetos de la universidad que aparecen fuera de lugar (casilleros, pizarrón, sillas…).")]
        public GameObject[] props;

        [Header("Piezas especiales")]
        public GameObject startPiece;
        public GameObject exitPiece;
        public GameObject[] setPieces;

        [Header("Suelo y marcas")]
        public Mesh groundFlat;
        public Material asphalt, paintWhite, paintYellow, crack, oil, blob, groundGlow;

        [Header("Luz, halos y bruma")]
        public Material halo, mist, lensOff;
        public AudioClip lampBuzz;
    }
}
