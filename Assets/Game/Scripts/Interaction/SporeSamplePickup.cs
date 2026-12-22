using EchoesOfTheFog.Core;
using EchoesOfTheFog.Mission;
using EchoesOfTheFog.Player;
using UnityEngine;

namespace EchoesOfTheFog.Interaction
{
    public sealed class SporeSamplePickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private ForestSporeHunt hunt;

        public string InteractionPrompt => "[F] Thu mẫu bào tử";

        public bool CanInteract(GameObject actor)
        {
            return actor != null && hunt != null && isActiveAndEnabled && !hunt.HasSample &&
                actor.GetComponent<PlayerInputReader>()?.CanControl == true &&
                actor.GetComponent<Health>()?.IsDead == false && Time.timeScale > 0;
        }

        public void Interact(GameObject actor)
        {
            if (!CanInteract(actor) || !hunt.TryCollect(actor)) return;
            gameObject.SetActive(false);
        }
    }
}
