using CozyGame.Gameplay.Cooking;
using UnityEngine;

namespace CozyGame.Gameplay.Machines
{
    public abstract class Machine : MonoBehaviour, IInteractable
    {
        protected bool isRunning;
        
        public abstract void Interact();
    }
}