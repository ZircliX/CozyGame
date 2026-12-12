using System;
using UnityEngine;

namespace CozyGame.Gameplay.Clients
{
    /// <summary>Réglages du tirage des commandes (voir <see cref="CustomerOrder.Generate"/>).</summary>
    [Serializable]
    public class OrderSettings
    {
        [Tooltip("Probabilité qu'un client commande 2 boissons au lieu d'une.")]
        [SerializeField, Range(0f, 1f)] private float twoDrinksChance = 0.3f;

        [Tooltip("Nombre minimum de toppings par boisson (limité au nombre de toppings débloqués).")]
        [SerializeField, Min(0)] private int minToppings;

        [Tooltip("Nombre maximum de toppings par boisson (limité au nombre de toppings débloqués).")]
        [SerializeField, Min(0)] private int maxToppings = 2;

        public float TwoDrinksChance => twoDrinksChance;
        public int MinToppings => minToppings;
        public int MaxToppings => maxToppings;

        public OrderSettings() { }

        public OrderSettings(float twoDrinksChance, int minToppings, int maxToppings)
        {
            this.twoDrinksChance = twoDrinksChance;
            this.minToppings = minToppings;
            this.maxToppings = maxToppings;
        }
    }
}
