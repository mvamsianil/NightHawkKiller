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
                Assert.AreEqual(Theme.Garden, plan.Theme, "the only place with a cartoon look so far");
                StringAssert.Contains($"-T{(int)plan.Theme:00}-", plan.Id);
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
                mission = new MissionSnapshot { level = 7, splashes = -3, defeated = new List<int> { -1, 4, 4, 88 } }
            };
            progress.Repair();
            Assert.AreEqual(1, progress.currentLevel);
            Assert.AreEqual(1, progress.unlocked);
            Assert.AreEqual(10, progress.volume);
            Assert.AreEqual(new[] { 3 }, progress.skipped);
            Assert.AreEqual(new[] { 4 }, progress.mission.defeated);
            Assert.IsFalse(progress.hasMission);
            Assert.AreEqual(0, progress.mission.splashes);
        }

        [Test]
        public void SaveFromVersion2OfTheGame_StillLoads()
        {
            var progress = JsonUtility.FromJson<GameProgress>("{\"version\":1,\"currentLevel\":3,\"unlocked\":3,\"volume\":7,"
                + "\"hasMission\":true,\"mission\":{\"level\":3,\"lives\":2,\"health\":60,\"magazine\":5,\"reserve\":17}}");
            progress.Repair();
            Assert.IsTrue(progress.hasMission);
            Assert.AreEqual(5, progress.mission.magazine);
            Assert.AreEqual(17, progress.mission.reserve);
            Assert.IsEmpty(progress.mission.weapons);
            Assert.AreEqual(5, progress.sensitivity);
            Assert.IsTrue(progress.aimAssist);
            Assert.IsTrue(progress.vibration);
            Assert.AreEqual((int)GraphicsLevel.Medium, progress.graphics);
        }

        [Test]
        public void SaveFromBefore32_AimsAtTheSpeedThePlayerIsUsedTo()
        {
            var progress = JsonUtility.FromJson<GameProgress>("{\"version\":2,\"currentLevel\":1,\"sensitivity\":8}");
            progress.Repair();
            Assert.AreEqual(8, progress.aimSensitivity);
            progress.sensitivity = 3;
            progress.graphics = 7;
            progress = JsonUtility.FromJson<GameProgress>(JsonUtility.ToJson(progress));
            progress.Repair();
            Assert.AreEqual(8, progress.aimSensitivity, "from then on it is a setting of its own");
            Assert.AreEqual((int)GraphicsLevel.High, progress.graphics);
        }

        [Test]
        public void Repair_DropsImpossibleWeaponsAndMedkits()
        {
            var progress = new GameProgress { mission = new MissionSnapshot { medkits = 40, equipped = 12, collected = null } };
            progress.mission.weapons.Add(new CarriedWeapon { kind = 9 });
            progress.mission.weapons.Add(new CarriedWeapon { kind = 1, magazine = 4, reserve = 8 });
            progress.Repair();
            Assert.AreEqual(1, progress.mission.weapons.Count);
            Assert.AreEqual(MissionPlan.MedkitCount, progress.mission.medkits);
            Assert.IsNotNull(progress.mission.collected);
        }

        [Test]
        public void Flow_ResumedWithEveryNinjaDown_HasTheExitOpen()
        {
            var flow = new MissionFlow(3, 2, new[] { 0, 1, 2, 2, 9 });
            Assert.AreEqual(MissionState.ExitActive, flow.State);
            Assert.AreEqual(2, flow.Splashes);
            Assert.AreEqual(3, flow.Defeated);
        }
    }
}
