using System.Collections.Generic;
using NUnit.Framework;

// Checks every level in Difficulty.All, menu text for levels other than EASY/HARD,
// and the spawner settings GameManager applies when a round starts.
// Run from Window > General > Test Runner > EditMode.
public class LevelSettingsTests
{
    private static IEnumerable<Difficulty> AllLevels() => Difficulty.All;

    // ---------- Every level makes sense ----------

    [TestCaseSource(nameof(AllLevels))]
    public void Level_HasPositiveTimerAndTarget(Difficulty level)
    {
        Assert.Greater(level.RoundSeconds, 0f);
        Assert.Greater(level.WinMoney, 0);
    }

    [TestCaseSource(nameof(AllLevels))]
    public void Level_ReputationLimitIsAPercentage(Difficulty level)
    {
        Assert.Greater(level.LoseReputation, 0f);
        Assert.Less(level.LoseReputation, 100f); // Starting at full reputation must not lose straight away
    }

    [TestCaseSource(nameof(AllLevels))]
    public void Level_CanFitItsCustomersInTheRegisterLine(Difficulty level) =>
        Assert.LessOrEqual(level.MaxCustomers, 3);

    [TestCaseSource(nameof(AllLevels))]
    public void Level_FreshRoundIsPlaying(Difficulty level)
    {
        var round = new Round(level.CreateRules());
        round.Tick(0f);
        Assert.AreEqual(RoundState.Playing, round.State);
    }

    [TestCaseSource(nameof(AllLevels))]
    public void Level_DoingNothingLosesOnTime(Difficulty level)
    {
        var round = new Round(level.CreateRules());
        round.Tick(level.RoundSeconds);
        Assert.AreEqual(RoundState.Lost, round.State);
    }

    [Test]
    public void LevelNames_AreUnique()
    {
        var names = new HashSet<string>();
        foreach (Difficulty level in Difficulty.All) Assert.IsTrue(names.Add(level.Name), $"Duplicate level {level.Name}");
    }

    [Test]
    public void Levels_GetHarderDownTheList()
    {
        for (int i = 1; i < Difficulty.All.Count; i++)
        {
            Assert.GreaterOrEqual(Difficulty.All[i].WinMoney, Difficulty.All[i - 1].WinMoney);
            Assert.LessOrEqual(Difficulty.All[i].RoundSeconds, Difficulty.All[i - 1].RoundSeconds);
        }
    }

    [Test]
    public void CreateRules_MakesAFreshCopyEachTime() =>
        Assert.AreNotSame(Difficulty.Easy.CreateRules(), Difficulty.Easy.CreateRules());

    [Test]
    public void NewLevel_WithDefaultSpawnDelay_IsAllowed()
    {
        var level = new Difficulty("TEST", 60f, 10, 30f, 2f, 2);
        Assert.AreEqual(0f, level.SpawnDelaySeconds);
    }

    // ---------- Menu text for a new level ----------

    [Test]
    public void Summary_ShowsCustomLevelSettings()
    {
        var level = new Difficulty("TEST", 90f, 20, 30f, 1f, 2, 4f);
        string summary = MainMenuUI.LevelSummary(level, Difficulty.Easy);
        StringAssert.Contains("1:30", summary);
        StringAssert.Contains("$20", summary);
        StringAssert.Contains("30%", summary);
        StringAssert.Contains("every 4s", summary);
        StringAssert.Contains("Up to 2 customers at once", summary);
    }

    [Test]
    public void Summary_ShowsHalfSecondDelays()
    {
        var level = new Difficulty("TEST", 60f, 10, 20f, 1f, 1, 2.5f);
        StringAssert.Contains("every 2.5s", MainMenuUI.LevelSummary(level, Difficulty.Easy));
    }

    [Test]
    public void Rules_MentionRestocking() => StringAssert.Contains("supply crate", MainMenuUI.RulesText());

    [Test]
    public void Rules_MentionReputation() => StringAssert.Contains("reputation", MainMenuUI.RulesText());
}

// Spawner settings beyond the max-customer cases in SpawnRateTests
public class SpawnerSettingsTests
{
    private UnityEngine.GameObject go;
    private CustomerSpawner spawner;

    [SetUp]
    public void SetUp()
    {
        go = new UnityEngine.GameObject("Test Spawner");
        spawner = go.AddComponent<CustomerSpawner>();
    }

    [TearDown]
    public void TearDown() => UnityEngine.Object.DestroyImmediate(go);

    [Test]
    public void MaxCustomers_NeverPassesTheRegisterLine()
    {
        spawner.SetMaxCustomers(10);
        Assert.AreEqual(3, spawner.MaxCustomers);
    }

    [Test]
    public void SpawnerLevel_ChangesTheDefaultLimit()
    {
        spawner.SetLevel(1);
        Assert.AreEqual(2, spawner.MaxCustomers);
        spawner.SetLevel(2);
        Assert.AreEqual(3, spawner.MaxCustomers);
    }

    [Test]
    public void DifficultyLimit_BeatsSpawnerLevel()
    {
        spawner.SetLevel(2);
        spawner.SetMaxCustomers(Difficulty.Easy.MaxCustomers);
        Assert.AreEqual(1, spawner.MaxCustomers);
    }

    [TestCase(-5, 0)]
    [TestCase(99, 2)]
    public void SetLevel_ClampsToKnownLevels(int requested, int expectedIndex)
    {
        spawner.SetLevel(expectedIndex);
        SpawnLevel expected = spawner.Level;
        spawner.SetLevel(requested);
        Assert.AreSame(expected, spawner.Level);
    }

    [Test]
    public void HardestSpawnerLevel_IsLessPatient()
    {
        spawner.SetLevel(0);
        float easyPatience = spawner.Level.patienceSeconds;
        spawner.SetLevel(2);
        Assert.Less(spawner.Level.patienceSeconds, easyPatience);
    }

    [TestCase(2f, 1f, 2f)]
    [TestCase(10f, 4f, 2.5f)]
    [TestCase(0f, 3f, 0f)]
    public void ScaleDelay_DividesByRate(float delay, float rate, float expected) =>
        Assert.AreEqual(expected, CustomerSpawner.ScaleDelay(delay, rate), 0.0001f);
}
