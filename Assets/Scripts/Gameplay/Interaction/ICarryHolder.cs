namespace CozyGame.Gameplay.Interaction
{
    /// <summary>
    /// Quelque chose qui tient un <see cref="Carryable"/> (des mains, un slot...).
    /// Le Carryable le prévient quand il le quitte, ce qui garde les deux côtés synchronisés
    /// quel que soit le chemin (pris, posé ailleurs, lâché, détruit).
    /// </summary>
    internal interface ICarryHolder
    {
        void OnItemRemoved(Carryable item);
    }
}
