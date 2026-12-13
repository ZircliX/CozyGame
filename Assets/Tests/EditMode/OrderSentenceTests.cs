using System.Collections.Generic;
using CozyGame.Gameplay.Clients;
using NUnit.Framework;

namespace CozyGame.Tests.EditMode
{
    public class OrderSentenceTests
    {
        private static (string, IReadOnlyList<string>) Drink(string name, params string[] toppings) => (name, toppings);

        [Test]
        public void Build_OneDrinkNoTopping()
        {
            Assert.AreEqual("Hello! I'd love a mulled wine, please.", OrderSentence.Build(new[] { Drink("Mulled Wine") }));
        }

        [Test]
        public void Build_ToppingsJoinedWithAnd()
        {
            Assert.AreEqual("Hello! I'd love a hot white chocolate with whipped cream and marshmallow, please.",
                OrderSentence.Build(new[] { Drink("Hot White Chocolate", "Whipped Cream", "Marshmallow") }));
            Assert.AreEqual("Hello! I'd love a mulled wine with cinnamon, orange slices and star candy, please.",
                OrderSentence.Build(new[] { Drink("Mulled Wine", "Cinnamon", "Orange Slices", "Star Candy") }));
        }

        [Test]
        public void Build_TwoDrinks()
        {
            Assert.AreEqual("Hello! I'd love a mulled wine with cinnamon and a mulled cider, please.",
                OrderSentence.Build(new[] { Drink("Mulled Wine", "Cinnamon"), Drink("Mulled Cider") }));
        }

        [Test]
        public void Build_UsesAnBeforeVowel()
        {
            Assert.AreEqual("Hello! I'd love an eggnog, please.", OrderSentence.Build(new[] { Drink("Eggnog") }));
        }
    }
}
