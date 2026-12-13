using System.Collections.Generic;
using System.Linq;
using CozyGame.Gameplay.Progression;
using NUnit.Framework;

namespace CozyGame.Tests.EditMode
{
    public class ReputationProgressTests
    {
        private UnlockableData pot;
        private UnlockableData mulledWine;
        private UnlockableData cream;
        private UnlockableData cinnamon;
        private UnlockableData hotCider;
        private ReputationLevel[] levels;

        [SetUp]
        public void SetUp()
        {
            pot = TestData.Machine("Pot");
            mulledWine = TestData.Recipe("Mulled Wine");
            cream = TestData.Topping("Cream");
            cinnamon = TestData.Topping("Cinnamon Stick");
            hotCider = TestData.Recipe("Hot Cider");

            levels = new[]
            {
                new ReputationLevel(0, pot, mulledWine),
                new ReputationLevel(30, cream, cinnamon),
                new ReputationLevel(80, hotCider),
            };
        }

        [Test]
        public void LevelProgress_HalfwayBetweenThresholds_IsHalf()
        {
            ReputationProgress progress = CreateStarted();
            Assert.AreEqual(0f, progress.LevelProgress(levels), 0.001f);

            progress.AddReputation(15);
            Assert.AreEqual(0.5f, progress.LevelProgress(levels), 0.001f, "15 points sur les 30 du niveau 0 vers le niveau 1.");

            progress.AddReputation(40);
            progress.ApplyLevelUps(levels);
            Assert.AreEqual(0.5f, progress.LevelProgress(levels), 0.001f, "55 : à mi-chemin entre 30 et 80.");

            progress.AddReputation(100);
            progress.ApplyLevelUps(levels);
            Assert.AreEqual(1f, progress.LevelProgress(levels), 0.001f, "Dernier niveau : barre pleine.");
        }

        private ReputationProgress CreateStarted()
        {
            var progress = new ReputationProgress();
            progress.ApplyLevelUps(levels);
            return progress;
        }

        [Test]
        public void ApplyLevelUps_Initially_UnlocksLevelZeroOnly()
        {
            var progress = new ReputationProgress();

            List<UnlockableData> unlocked = progress.ApplyLevelUps(levels);

            CollectionAssert.AreEqual(new[] { pot, mulledWine }, unlocked);
            Assert.AreEqual(0, progress.Level);
            Assert.IsFalse(progress.IsUnlocked(cream));
        }

        [Test]
        public void AddReputation_DoesNotUnlockUntilApplyLevelUps()
        {
            ReputationProgress progress = CreateStarted();

            progress.AddReputation(35);

            Assert.IsFalse(progress.IsUnlocked(cream));
            CollectionAssert.AreEqual(new[] { cream, cinnamon }, progress.ApplyLevelUps(levels));
            Assert.AreEqual(1, progress.Level);
            Assert.IsTrue(progress.IsUnlocked(cream));
        }

        [Test]
        public void ApplyLevelUps_SkipsSeveralLevelsAtOnce()
        {
            ReputationProgress progress = CreateStarted();

            progress.AddReputation(100);

            CollectionAssert.AreEqual(new[] { cream, cinnamon, hotCider }, progress.ApplyLevelUps(levels));
            Assert.AreEqual(2, progress.Level);
        }

        [Test]
        public void AddReputation_NeverBelowZero()
        {
            ReputationProgress progress = CreateStarted();

            progress.AddReputation(-10);

            Assert.AreEqual(0, progress.Reputation);
        }

        [Test]
        public void LosingReputation_KeepsUnlocks()
        {
            ReputationProgress progress = CreateStarted();
            progress.AddReputation(35);
            progress.ApplyLevelUps(levels);

            progress.AddReputation(-20);

            Assert.AreEqual(15, progress.Reputation);
            Assert.AreEqual(1, progress.Level);
            Assert.IsTrue(progress.IsUnlocked(cream));
            CollectionAssert.IsEmpty(progress.ApplyLevelUps(levels));
        }

        [Test]
        public void ApplyLevelUps_ItemInTwoLevels_UnlockedOnce()
        {
            levels[0] = new ReputationLevel(0, pot, mulledWine, cream);
            ReputationProgress progress = CreateStarted();

            progress.AddReputation(30);
            progress.ApplyLevelUps(levels);

            Assert.AreEqual(1, progress.Unlocked.Count(item => item == cream));
        }
    }
}
