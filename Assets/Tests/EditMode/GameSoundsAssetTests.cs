using System.Linq;
using System.Reflection;
using Ami.BroAudio;
using CozyGame.Gameplay.Audio;
using CozyGame.Gameplay.Cooking;
using NUnit.Framework;
using UnityEngine;

namespace CozyGame.Tests.EditMode
{
    /// <summary>Resources/GameSounds.asset : chaque son du jeu pointe une entité des librairies BroAudio.</summary>
    public class GameSoundsAssetTests
    {
        [Test]
        public void Asset_EverySoundAssigned()
        {
            var sounds = Resources.Load<GameSounds>("GameSounds");
            Assert.IsNotNull(sounds, "Resources/GameSounds.asset introuvable.");

            string[] missing = typeof(GameSounds).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.PropertyType == typeof(SoundID))
                .Where(property => !((SoundID)property.GetValue(sounds)).IsValid())
                .Select(property => property.Name)
                .ToArray();
            CollectionAssert.IsEmpty(missing, "Sons non assignés.");
        }

        [Test]
        public void Asset_CreamHasItsOwnSpraySound()
        {
            var sounds = Resources.Load<GameSounds>("GameSounds");
            var cream = Resources.Load<ToppingData>("Cooking/Toppings/Cream");
            var marshmallow = Resources.Load<ToppingData>("Cooking/Toppings/Marshmallow");

            Assert.IsTrue(sounds.AddSound(cream).IsValid());
            Assert.IsFalse(sounds.AddSound(cream).Equals(sounds.ToppingAdd), "La chantilly a son propre son.");
            Assert.IsTrue(sounds.AddSound(marshmallow).Equals(sounds.ToppingAdd), "Les autres toppings : le son générique.");
        }
    }
}
