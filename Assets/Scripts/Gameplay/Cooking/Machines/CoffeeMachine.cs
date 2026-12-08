namespace CozyGame.Gameplay.Cooking
{
    /// <summary>
    /// Le fonctionnement de base (verser, chauffer, remplir une tasse) vient de <see cref="Machine"/> et de son MachineData.
    /// Surchargez <see cref="Machine.CanInteract"/> ici pour ce qui est propre au café.
    /// </summary>
    public class CoffeeMachine : Machine
    {
    }
}
