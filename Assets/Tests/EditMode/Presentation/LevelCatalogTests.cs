using System;
using System.Linq;
using Match3.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Match3.Presentation.Tests
{
    public class LevelCatalogTests
    {
        private const string CatalogPath = "Assets/Levels/InitialLevelCatalog.asset";

        // Code 4 shipped these six levels. Saved progression is a catalog index, so their positions, seeds and
        // goal colours never change; new levels are only appended.
        private static readonly (int seed, TileType goal)[] CodeFourIdentities =
        {
            (42, TileType.Red), (17, TileType.Green), (73, TileType.Blue),
            (111, TileType.Yellow), (202, TileType.Purple), (314, TileType.Orange)
        };

        // The approved Phase 18.5 catalog: moves, goal colour, goal target and seed for Levels 1-20.
        private static readonly (int moves, TileType goal, int target, int seed)[] ApprovedLevels =
        {
            (20, TileType.Red, 25, 42), (28, TileType.Green, 18, 17), (28, TileType.Blue, 21, 73),
            (28, TileType.Yellow, 22, 111), (28, TileType.Purple, 27, 202), (26, TileType.Orange, 30, 314),
            (26, TileType.Blue, 24, 478), (28, TileType.Red, 29, 442), (28, TileType.Orange, 28, 482),
            (24, TileType.Green, 24, 410), (30, TileType.Yellow, 31, 423), (26, TileType.Purple, 26, 424),
            (30, TileType.Orange, 30, 421), (24, TileType.Yellow, 26, 435), (28, TileType.Red, 29, 476),
            (30, TileType.Blue, 33, 481), (28, TileType.Purple, 32, 448), (24, TileType.Green, 26, 432),
            (28, TileType.Red, 31, 400), (30, TileType.Purple, 35, 429)
        };

        [Test]
        public void EmptyCatalog_IsRejected()
        {
            var catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            try
            {
                Assert.Throws<InvalidOperationException>(() => catalog.Validate());
            }
            finally { Object.DestroyImmediate(catalog); }
        }

        [Test]
        public void ProductionCatalog_HasTheApprovedTwentyLevels_AndKeepsTheCodeFourIdentities()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null, CatalogPath);
            Assert.DoesNotThrow(() => catalog.Validate());
            Assert.That(catalog.Count, Is.EqualTo(20));
            Assert.That(ApprovedLevels.Length, Is.EqualTo(20));
            var levels = Enumerable.Range(0, catalog.Count).Select(i => catalog[i]).ToArray();

            for (int i = 0; i < CodeFourIdentities.Length; i++)
            {
                Assert.That(levels[i].Seed, Is.EqualTo(CodeFourIdentities[i].seed), $"Level {i + 1} seed");
                Assert.That(levels[i].GoalTileType, Is.EqualTo(CodeFourIdentities[i].goal), $"Level {i + 1} goal colour");
            }

            for (int i = 0; i < ApprovedLevels.Length; i++)
            {
                var level = levels[i];
                var approved = ApprovedLevels[i];
                string name = $"Level {i + 1}";
                Assert.That(level.StartingMoveCount, Is.EqualTo(approved.moves), name + " moves");
                Assert.That(level.GoalTileType, Is.EqualTo(approved.goal), name + " goal colour");
                Assert.That(level.GoalTarget, Is.EqualTo(approved.target), name + " goal target");
                Assert.That(level.Seed, Is.EqualTo(approved.seed), name + " seed");
                // Session construction must accept every entry. At most two digits: the HUD fit tests cover "22",
                // the widest two-digit value in Fredoka.
                Assert.DoesNotThrow(() => new LevelProgress(level.StartingMoveCount, level.GoalTileType,
                    level.GoalTarget, 100), name);
                Assert.That(level.StartingMoveCount, Is.InRange(1, 99), name + " moves");
                Assert.That(level.GoalTarget, Is.InRange(1, 99), name + " goal target");
            }

            Assert.That(levels.Select(level => level.Seed).Distinct().Count(), Is.EqualTo(20));
            var colours = levels.GroupBy(level => level.GoalTileType).ToDictionary(group => group.Key, group => group.Count());
            Assert.That(colours[TileType.Red], Is.EqualTo(4));
            Assert.That(colours[TileType.Green], Is.EqualTo(3));
            Assert.That(colours[TileType.Blue], Is.EqualTo(3));
            Assert.That(colours[TileType.Yellow], Is.EqualTo(3));
            Assert.That(colours[TileType.Purple], Is.EqualTo(4));
            Assert.That(colours[TileType.Orange], Is.EqualTo(3));
            Assert.That(colours.Count, Is.EqualTo(6), "Every goal is one of the six normal colours.");
        }

        [TestCase(-1)]
        [TestCase(20)]
        public void IndexOutsideProductionCatalog_IsRejected(int index)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.Throws<ArgumentOutOfRangeException>(() => { var definition = catalog[index]; });
        }

        [Test]
        public void InlineEntry_StillUsesLevelProgressForGameplayValidation()
        {
            var catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            try
            {
                // Unity creates an inline entry with default values when the author expands the list.
                var serialized = new SerializedObject(catalog);
                serialized.FindProperty("levels").arraySize = 1;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.DoesNotThrow(() => catalog.Validate(), "The catalog owns structure, not gameplay rules.");
                var definition = catalog[0];
                Assert.That(definition, Is.Not.Null);
                Assert.Throws<ArgumentOutOfRangeException>(() => new LevelProgress(definition.StartingMoveCount,
                    definition.GoalTileType, definition.GoalTarget, 100));
            }
            finally { Object.DestroyImmediate(catalog); }
        }
    }
}
