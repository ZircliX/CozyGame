using CozyGame.Core;
using NUnit.Framework;
using UnityEngine;

namespace CozyGame.Tests.EditMode
{
    public class GameMetricsAssetTests
    {
        [Test]
        public void Asset_IsCoherent()
        {
            var metrics = Resources.Load<GameMetrics>("GameMetrics");
            Assert.IsNotNull(metrics, "Resources/GameMetrics.asset introuvable.");

            Assert.IsNotEmpty(metrics.MenuScene);
            Assert.IsNotEmpty(metrics.GameScene);
            Assert.Greater(metrics.DayDuration, 0f);
            Assert.Less(metrics.StartHour, metrics.EndHour, "La journée avance dans le bon sens.");
            Assert.GreaterOrEqual(metrics.TutorialDay, 1);
            Assert.LessOrEqual(metrics.MinToppingsPerDrink, metrics.MaxToppingsPerDrink);
            Assert.Greater(metrics.CustomerMoveSpeed, 0f);
            Assert.Greater(metrics.PlayerMoveSpeed, 0f);
            Assert.Greater(metrics.InteractionRange, 0f);
            Assert.Greater(metrics.HoldDuration, 0f);
            Assert.GreaterOrEqual(metrics.CupMaxIngredients, 1);
        }
    }
}
