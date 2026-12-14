using System.Collections;
using CozyGame.Core;
using CozyGame.Gameplay.Days;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CozyGame.Tests.PlayMode
{
    /// <summary>Le store du stand descend à la fin de la journée et remonte au début de la suivante.</summary>
    public class StoreShutterTests
    {
        [SetUp]
        public void SetUp() => TestWorld.Begin();

        [TearDown]
        public void TearDown() => TestWorld.End();

        [UnityTest]
        public IEnumerator Shutter_LowersOnRecap_RaisesNextDay()
        {
            DayCycle day = TestWorld.Create<DayCycle>("Test Loop", d => TestWorld.SetMetric(nameof(GameMetrics.DayDuration), 0.2f));
            Transform blind = new GameObject("Blind").transform;
            blind.localPosition = new Vector3(0f, 3f, 0f);
            StoreShutter shutter = TestWorld.Create<StoreShutter>("Test Shutter", s =>
            {
                blind.SetParent(s.transform, false);
                TestWorld.SetField(s, "day", day);
                TestWorld.SetField(s, "shutter", blind);
                TestWorld.SetField(s, "loweredOffset", new Vector3(0f, -2f, 0f));
                TestWorld.SetField(s, "duration", 0.2f);
            });
            yield return null;
            Assert.AreEqual(3f, blind.localPosition.y, 0.001f, "Store levé pendant la journée.");
            Assert.IsFalse(shutter.IsLowered);

            day.OpenStand();
            yield return TestWorld.WaitFor(() => day.State == DayCycle.DayState.Recap);
            Assert.IsTrue(shutter.IsLowered);
            yield return TestWorld.WaitFor(() => Mathf.Abs(blind.localPosition.y - 1f) < 0.001f, 1f, "Le store descend devant la fenêtre.");

            day.ConfirmRecap();
            Assert.IsFalse(shutter.IsLowered);
            yield return TestWorld.WaitFor(() => Mathf.Abs(blind.localPosition.y - 3f) < 0.001f, 1f, "Jour suivant : il remonte.");
        }
    }
}
