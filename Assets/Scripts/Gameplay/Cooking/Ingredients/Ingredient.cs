using UnityEngine;

namespace CozyGame.Gameplay.Cooking
{
    public abstract class Ingredient : MonoBehaviour, IInteractable
    {
        protected bool isHolded;
        
        public abstract void Interact();
    }
}