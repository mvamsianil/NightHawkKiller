using System.Collections.Generic;
using NightHawkKiller.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NightHawkKiller.Tests
{
    public class CampaignTests
    {
        [Test]
        public void AllLevels_AreValid_Different_AndAlwaysTheSame()
        {
            LayoutLibrary library = LayoutLibrary.Parse(
                AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/NightHawkKiller/Data/Layouts.txt").text);
            var layouts = new HashSet<int>();
            Difficulty hardest = Difficulty.Easy;
            for (int level = 1; level <= Campaign.Levels; level++)
            {
                MissionPlan plan = Campaign.Create(level, library);
                Assert.IsNull(MissionValidator.Check(plan), "level " + level);
                Assert.IsTrue(layouts.Add(plan.Entry.Number), "layout repeated at level " + level);
                Assert.GreaterOrEqual(plan.Difficulty, hardest);
                hardest = plan.Difficulty;
                Assert.AreEqual(plan.Id, Campaign.Create(level, library).Id);
            }
            Assert.AreEqual(Difficulty.Expert, hardest);
        }

        [Test]
        public void Progress_SkippingUnlocksWithoutCompleting_AndStopsAtTheLastLevel()
        {
            var progress = new GameProgress();
            progress.Skip(1);
            Assert.IsTrue(progress.IsUnlocked(2));
            Assert.IsFalse(progress.IsCompleted(1));
            progress.Complete(1);
            Assert.IsEmpty(progress.skipped);
            progress.Complete(Campaign.Levels);
            Assert.AreEqual(Campaign.Levels, progress.unlocked);
        }

        [Test]
        public void Repair_MakesAnyFileSafe()
        {
            var progress = new GameProgress
            {
                currentLevel = 99, unlocked = -4, volume = 300, completed = null, hasMission = true,
                skipped = new List<int> { 0, 3, 3, 400 },
                mission = new MissionSnapshot { level = 7, lives = 50, defeated = new List<int> { -1, 4, 4, 88 } }
            };
            progress.Repair();
            Assert.AreEqual(1, progress.currentLevel);
            Assert.AreEqual(1, progress.unlocked);
            Assert.AreEqual(10, progress.volume);
            Assert.AreEqual(new[] { 3 }, progress.skipped);
            Assert.AreEqual(new[] { 4 }, progress.mission.defeated);
            Assert.IsFalse(progress.hasMission);
        }

        [Test]
        public void Flow_ResumedWithEveryNinjaDown_HasTheExitOpen()
        {
            var flow = new MissionFlow(3, 2, new[] { 0, 1, 2, 2, 9 });
            Assert.AreEqual(MissionState.ExitActive, flow.State);
            Assert.AreEqual(2, flow.Lives);
            Assert.AreEqual(3, flow.Defeated);
        }
    }
}
