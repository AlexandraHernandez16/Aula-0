using Aula0.Interaction;

namespace Aula0.Levels
{
    /// <summary>
    /// Marca uno de los autos únicos del objetivo «find_cars» del Nivel 7 (<see cref="CarHunt"/>). <see cref="ParkingWorld"/> la
    /// agrega al auto reciclado que ocupa el cajón reservado y la apaga en cualquier otro auto o cuando ya se encontró.
    /// No brilla con la cámara: hay que reconocer el modelo y el color.
    /// </summary>
    public class CarHuntTarget : Interactable
    {
        public int TargetIndex { get; private set; }

        public void Setup(int index)
        {
            TargetIndex = index;
            prompt = "Revisar el auto";
        }

        protected override bool OnInteract(PlayerInteractor who)
        {
            var hunt = CarHunt.Instance;
            if (hunt == null) return false;
            hunt.OnFound(TargetIndex);
            enabled = false;
            return true;
        }
    }
}
