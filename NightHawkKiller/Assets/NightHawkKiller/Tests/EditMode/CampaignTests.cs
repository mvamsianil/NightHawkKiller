using System.Collections.Generic;
using NightHawkKiller.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NightHawkKiller.Tests
{
    public class CampaignTests
    {
        private static LayoutLibrary Library => LayoutLibrary.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/NightHawkKiller/Data/Layouts.txt").text);

        [Test]
        public void ThreeHundredMissions_AreValid_Different_AndAlwaysTheSame()
        {
            LayoutLibrary library = Library;
            var shapes = new HashSet<ulong>();
            for (int level = 1; level <= 300; level++)
            {
                MissionPlan plan = Campaign.Create(level, library);
                Assert.IsNull(MissionValidator.Check(plan), "level " + level);
                Assert.IsTrue(shapes.Add(MazeAnalysis.ShapeHash(plan.Maze)), "layout repeated at level " + level);
                Assert.AreEqual(Campaign.Tour[(level - 1) % 6], plan.Theme, "every mission is in another place");
                CollectionAssert.Contains(Campaign.FamiliesOf(plan.Theme), plan.Entry.Family, "every place has its own kind of maze");
                StringAssert.Contains($"-T{(int)plan.Theme:00}-", plan.Id);
                if (level % 10 != 0) continue;
                MissionPlan again = Campaign.Create(level, library);
                Assert.AreEqual(plan.Id, again.Id);
                Assert.AreEqual(MazeAnalysis.ShapeHash(plan.Maze), MazeAnalysis.ShapeHash(again.Maze));
                CollectionAssert.AreEqual(plan.Spawns, again.Spawns);
            }
            Assert.IsNull(MissionValidator.Check(Campaign.Create(Campaign.Highest, library)), "there is no last mission");
        }

        [Test]
        public void EveryMission_IsAtLeastAsHardAsTheOneBefore()
        {
            LevelRules before = LevelRules.For(1);
            Assert.AreEqual((10, 1, LevelRules.MostBuckets, LevelRules.MostTowels, Difficulty.Easy), (before.Ninjas, before.MaxAttackers, before.Buckets, before.Towels, before.Difficulty));
            for (int level = 2; level <= 80; level++)
            {
                LevelRules now = LevelRules.For(level);
                string at = "level " + level;
                Assert.AreEqual(now.Ninjas, now.Roster[0] + now.Roster[1] + now.Roster[2] + now.Roster[3], at);
                foreach (int count in now.Roster) Assert.GreaterOrEqual(count, 0, at);
                Assert.IsTrue(now.Ninjas >= before.Ninjas && now.MaxAttackers >= before.MaxAttackers && now.Helpers >= before.Helpers
                    && now.Size >= before.Size && now.Difficulty >= before.Difficulty && now.BallSpeed >= before.BallSpeed
                    && now.Roster[(int)NinjaKind.Hunter] >= before.Roster[(int)NinjaKind.Hunter] && now.Roster[(int)NinjaKind.Elite] >= before.Roster[(int)NinjaKind.Elite], at + " got easier");
                Assert.IsTrue(now.DetectSeconds <= before.DetectSeconds && now.Rest <= before.Rest && now.Buckets <= before.Buckets
                    && now.Towels <= before.Towels && now.SpareBalls <= before.SpareBalls, at + " helps more");
                before = now;
            }
            Assert.AreEqual((20, 5, 2, 0, Difficulty.Extreme), (before.Ninjas, before.MaxAttackers, before.Buckets, before.Towels, before.Difficulty));
            Assert.GreaterOrEqual(before.SpareBalls, 8, "nobody may get stuck without a ball");
            Assert.GreaterOrEqual(before.DetectSeconds, 0.45f, "a ninja still needs a moment to be sure");
            Assert.AreEqual((15, 20), (LevelRules.For(15).Ninjas, LevelRules.For(30).Ninjas));
            for (int tier = 0; tier < 5; tier++) // From easy to extreme.
                Assert.AreEqual((Difficulty)(tier + 1), LevelRules.For(new[] { 5, 12, 20, 30, 31 }[tier]).Difficulty);
            Assert.IsTrue(LevelRules.For(20).AimHelp);
            Assert.IsFalse(LevelRules.For(21).AimHelp);
        }

        [Test]
        public void Progress_SkippingUnlocksWithoutCompleting_AndThereIsAlwaysANextOne()
        {
            var progress = new GameProgress();
            Assert.IsTrue(progress.Skip(1));
            Assert.IsTrue(progress.IsUnlocked(2));
            Assert.IsFalse(progress.IsCompleted(1));
            progress.Complete(1);
            Assert.IsEmpty(progress.skipped);
            progress.Complete(40);
            Assert.AreEqual(41, progress.unlocked, "forty used to be the last");
            progress.currentLevel = 41;
            progress.Repair();
            Assert.AreEqual((41, 41), (progress.unlocked, progress.currentLevel));
        }

        [Test]
        public void Skipping_IsAllowedForOneMissionAtATime()
        {
            var progress = new GameProgress();
            Assert.AreEqual(0, progress.Owed(1));
            Assert.IsTrue(progress.Skip(1));
            Assert.AreEqual((1, 2), (progress.Owed(2), progress.unlocked));
            Assert.IsFalse(progress.Skip(2), "mission 1 comes first");
            Assert.IsFalse(progress.IsUnlocked(3));
            Assert.IsTrue(progress.Skip(1), "the same one again is not another one");
            progress.Complete(2);
            Assert.IsTrue(progress.Skip(2), "a finished mission is no skip: this is the way on");
            Assert.IsFalse(progress.Skip(3));
            progress.Complete(1);
            Assert.IsTrue(progress.Skip(3), "nothing is owed any more");
            Assert.AreEqual(3, progress.Owed(4));

            // Somebody who skipped several in an older version has to finish all of them.
            progress = new GameProgress { unlocked = 6, skipped = new List<int> { 2, 4 } };
            progress.Repair();
            Assert.IsFalse(progress.Skip(6));
            progress.Complete(2);
            Assert.AreEqual(4, progress.Owed(6));
            progress.Complete(4);
            Assert.IsTrue(progress.Skip(6));
        }

        [Test]
        public void Repair_MakesAnyFileSafe()
        {
            var progress = new GameProgress
            {
                currentLevel = 99, unlocked = -4, volume = 300, completed = null, hasMission = true,
                skipped = new List<int> { 0, 3, 3, 4000000 },
                mission = new MissionSnapshot { level = 7, medkits = -3, defeated = new List<int> { -1, 4, 4, 88 } }
            };
            progress.Repair();
            Assert.AreEqual(1, progress.currentLevel);
            Assert.AreEqual(1, progress.unlocked);
            Assert.AreEqual(10, progress.volume);
            Assert.AreEqual(new[] { 3 }, progress.skipped);
            Assert.AreEqual(new[] { 4 }, progress.mission.defeated);
            Assert.IsFalse(progress.hasMission);
            Assert.AreEqual(0, progress.mission.medkits);
        }

        [Test]
        public void SaveFromTheFirstKidsVersion_KeepsProgress_ButNotTheMissionInTheMiddle()
        {
            var progress = JsonUtility.FromJson<GameProgress>("{\"version\":2,\"currentLevel\":7,\"unlocked\":7,\"completed\":[1,2,3,4,5,6],\"volume\":7,"
                + "\"hasMission\":true,\"mission\":{\"level\":7,\"health\":60,\"weapons\":[{\"kind\":4,\"balls\":20}],\"equipped\":4}}");
            progress.Repair();
            Assert.AreEqual((7, 7, 6, 7), (progress.currentLevel, progress.unlocked, progress.completed.Count, progress.volume));
            Assert.IsFalse(progress.hasMission, "mission 7 is another maze now");
            Assert.AreEqual((1, 0), (progress.mission.weapons.Count, progress.mission.weapons[0].kind), "that toy no longer exists");
            progress.hasMission = true;
            progress.Repair();
            Assert.IsTrue(progress.hasMission, "one from this version is kept");
            Assert.IsTrue(progress.aimAssist && progress.vibration);
            Assert.AreEqual((5, (int)GraphicsLevel.Medium), (progress.sensitivity, progress.graphics));
        }

        [Test]
        public void Settings_SurviveSaving_AndImpossibleOnesAreRepaired()
        {
            var progress = JsonUtility.FromJson<GameProgress>("{\"version\":2,\"currentLevel\":1,\"sensitivity\":8,\"aimSensitivity\":4,\"graphics\":7}");
            progress.Repair();
            progress = JsonUtility.FromJson<GameProgress>(JsonUtility.ToJson(progress));
            progress.Repair();
            Assert.AreEqual(8, progress.sensitivity);
            Assert.AreEqual((int)GraphicsLevel.High, progress.graphics);
        }

        [Test]
        public void Repair_DropsImpossibleWeaponsAndMedkits()
        {
            var progress = new GameProgress { mission = new MissionSnapshot { medkits = 40, equipped = 12, collected = null } };
            progress.mission.weapons.Add(new CarriedWeapon { kind = 9 });
            progress.mission.weapons.Add(new CarriedWeapon { kind = 1, balls = 12 });
            progress.Repair();
            Assert.AreEqual(1, progress.mission.weapons.Count);
            Assert.AreEqual(12, progress.mission.weapons[0].balls);
            Assert.AreEqual(LevelRules.MostTowels, progress.mission.medkits);
            Assert.IsNotNull(progress.mission.collected);
        }

        [Test]
        public void Flow_ResumedWithEveryNinjaDown_HasTheExitOpen()
        {
            var flow = new MissionFlow(3, new[] { 0, 1, 2, 2, 9 });
            Assert.AreEqual(MissionState.ExitActive, flow.State);
            Assert.AreEqual(3, flow.Defeated);
        }
    }
}
