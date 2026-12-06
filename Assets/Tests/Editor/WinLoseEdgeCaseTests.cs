using System.Collections.Generic;
using NUnit.Framework;

// Edge cases for the win/lose logic that RoundRulesTests and RoundTests don't cover:
// which rule wins when several apply at once, HARD's numbers, the exact moment the clock hits 0,
// and what the Ended event can see.
// Run from Window > General > Test Runner > EditMode.
public class WinLoseEdgeCaseTests
{
    // ---------- Rule order: reputation, then money, then the clock ----------

    //        timeLeft, reputation, earned, expected
    [TestCase(90f,  50f,   0,  RoundState.Playing)]
    [TestCase(90f,  10f,  60,  RoundState.Lost)]    // Low reputation beats a met target
    [TestCase(0f,   10f,   0,  RoundState.Lost)]    // Both lose rules - still a loss
    [TestCase(0f,   50f,  60,  RoundState.Won)]     // Target met as time runs out - win
    [TestCase(0f,   10f,  60,  RoundState.Lost)]    // All three at once - reputation decides
    [TestCase(0.01f, 20f, 50,  RoundState.Playing)] // Every value sitting right on its limit
    public void Easy_RuleOrder(float timeLeft, float reputation, int earned, RoundState expected) =>
        Assert.AreEqual(expected, Difficulty.Easy.CreateRules().Evaluate(timeLeft, reputation, earned, out _));

    [Test]
    public void AllThreeAtOnce_GivesReputationReason()
    {
        Difficulty.Easy.CreateRules().Evaluate(0f, 10f, 60, out string reason);
        StringAssert.Contains("reputation", reason);
    }

    [Test]
    public void BothLoseRules_GivesReputationReason()
    {
        Difficulty.Easy.CreateRules().Evaluate(0f, 10f, 0, out string reason);
        StringAssert.Contains("reputation", reason);
    }

    // ---------- Reputation limit ----------

    [TestCase(19.99f, RoundState.Lost)]
    [TestCase(20f,    RoundState.Playing)]
    [TestCase(20.01f, RoundState.Playing)]
    [TestCase(-5f,    RoundState.Lost)]   // Reputation pushed below 0 still loses
    [TestCase(150f,   RoundState.Playing)]
    public void ReputationLimit(float reputation, RoundState expected) =>
        Assert.AreEqual(expected, Difficulty.Easy.CreateRules().Evaluate(90f, reputation, 0, out _));

    // ---------- Money limit ----------

    [TestCase(49, RoundState.Playing)]
    [TestCase(50, RoundState.Playing)]
    [TestCase(51, RoundState.Won)]
    [TestCase(-10, RoundState.Playing)] // Negative totals (refunds) just keep playing
    [TestCase(int.MaxValue, RoundState.Won)]
    public void Easy_MoneyLimit(int earned, RoundState expected) =>
        Assert.AreEqual(expected, Difficulty.Easy.CreateRules().Evaluate(90f, 50f, earned, out _));

    [TestCase(74, RoundState.Playing)]
    [TestCase(75, RoundState.Playing)]
    [TestCase(76, RoundState.Won)]
    public void Hard_MoneyLimit(int earned, RoundState expected) =>
        Assert.AreEqual(expected, Difficulty.Hard.CreateRules().Evaluate(60f, 50f, earned, out _));

    [Test]
    public void SameEarnings_WinEasyButNotHard()
    {
        Assert.AreEqual(RoundState.Won, Difficulty.Easy.CreateRules().Evaluate(60f, 50f, 60, out _));
        Assert.AreEqual(RoundState.Playing, Difficulty.Hard.CreateRules().Evaluate(60f, 50f, 60, out _));
    }

    // ---------- Reasons use the level's own numbers ----------

    [Test]
    public void Hard_WinReasonMentions75()
    {
        Difficulty.Hard.CreateRules().Evaluate(60f, 50f, 76, out string reason);
        StringAssert.Contains("$75", reason);
    }

    [Test]
    public void CustomLimit_ShowsInReputationReason()
    {
        new RoundRules(60f, 10, 40f).Evaluate(30f, 35f, 0, out string reason);
        StringAssert.Contains("40%", reason);
    }

    // ---------- The clock hitting exactly 0 ----------

    [Test]
    public void HalfSecondTicks_EndExactlyOnTheLastOne()
    {
        // 0.5 is exact in floating point, so 360 ticks land on exactly 0
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: 50f);
        for (int i = 0; i < 359; i++) round.Tick(0.5f);
        Assert.AreEqual(RoundState.Playing, round.State);
        Assert.AreEqual(0.5f, round.TimeLeft);

        round.Tick(0.5f);
        Assert.AreEqual(RoundState.Lost, round.State);
        Assert.AreEqual(0f, round.TimeLeft);
    }

    [Test]
    public void SixtyFpsFrames_RunOutAtAboutThreeMinutes()
    {
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: 50f);
        int frames = 0;
        while (!round.IsOver && frames < 20000)
        {
            round.Tick(1f / 60f);
            frames++;
        }
        Assert.AreEqual(RoundState.Lost, round.State);
        Assert.AreEqual(180 * 60, frames, 60); // Float rounding over 10,800 frames can drift a little - within a second is fine
    }

    [Test]
    public void Hard_WinningWithOneSecondLeft()
    {
        var round = new Round(Difficulty.Hard.CreateRules(), reputation: 50f);
        round.Tick(119f);
        round.UpdateStats(50f, 76);
        Assert.AreEqual(RoundState.Won, round.State);
        Assert.AreEqual(1f, round.TimeLeft, 0.001f);
    }

    [Test]
    public void Hard_StuckAt75UntilTimeRunsOut_Loses()
    {
        var round = new Round(Difficulty.Hard.CreateRules(), reputation: 50f);
        round.UpdateStats(50f, 75);
        round.Tick(120f);
        Assert.AreEqual(RoundState.Lost, round.State);
        StringAssert.Contains("Time", round.EndReason);
    }

    // ---------- Starting stats ----------

    [Test]
    public void Constructor_DoesNotEndTheRoundByItself()
    {
        // GameManager sends the real stats straight after creating the round, which does the first check
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: 5f);
        Assert.AreEqual(RoundState.Playing, round.State);
    }

    [Test]
    public void ZeroTick_RunsTheCheck()
    {
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: 5f);
        round.Tick(0f);
        Assert.AreEqual(RoundState.Lost, round.State);
        Assert.AreEqual(180f, round.TimeLeft);
    }

    [Test]
    public void StartingAboveTarget_WinsOnFirstCheck_EvenIfTimeIsUp()
    {
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: 50f, totalEarned: 51);
        round.Tick(500f);
        Assert.AreEqual(RoundState.Won, round.State);
    }

    [Test]
    public void DefaultReputation_IsFull()
    {
        var round = new Round(Difficulty.Easy.CreateRules());
        Assert.AreEqual(100f, round.Reputation);
        Assert.AreEqual(0, round.TotalEarned);
    }

    // ---------- Reputation going up and down ----------

    [Test]
    public void DippingToExactly20ThenRecovering_CanStillWin()
    {
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: 50f);
        round.UpdateStats(20f, 30);
        Assert.AreEqual(RoundState.Playing, round.State);
        round.UpdateStats(45f, 51);
        Assert.AreEqual(RoundState.Won, round.State);
    }

    [Test]
    public void SaleAndAngryCustomerInSameUpdate_Loses()
    {
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: 50f);
        round.UpdateStats(15f, 60);
        Assert.AreEqual(RoundState.Lost, round.State);
        StringAssert.Contains("reputation", round.EndReason);
    }

    [Test]
    public void EarningsDroppingAfterAWin_KeepTheWin()
    {
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: 50f);
        round.UpdateStats(50f, 51);
        round.UpdateStats(50f, 40);
        Assert.AreEqual(RoundState.Won, round.State);
        Assert.AreEqual(51, round.TotalEarned);
    }

    // ---------- The Ended event ----------

    [Test]
    public void EndedHandler_SeesFinalStateAndReason()
    {
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: 50f);
        RoundState seenState = RoundState.Playing;
        string seenReason = null;
        bool seenIsOver = false;
        round.Ended += r => { seenState = r.State; seenReason = r.EndReason; seenIsOver = r.IsOver; };

        round.UpdateStats(50f, 51);

        Assert.AreEqual(RoundState.Won, seenState);
        Assert.IsNotNull(seenReason);
        Assert.IsTrue(seenIsOver);
    }

    [Test]
    public void EndedHandler_SeesTimeLeftAtTheMomentOfWinning()
    {
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: 50f);
        float seenTime = -1f;
        round.Ended += r => seenTime = r.TimeLeft;
        round.Tick(100f);
        round.UpdateStats(50f, 51);
        Assert.AreEqual(80f, seenTime, 0.001f);
    }

    [Test]
    public void SubscribingAfterTheEnd_NeverFires()
    {
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: 50f);
        round.UpdateStats(50f, 51);

        int calls = 0;
        round.Ended += _ => calls++;
        round.UpdateStats(50f, 100);
        round.Tick(500f);

        Assert.AreEqual(0, calls);
    }

    [Test]
    public void EveryListenerIsTold()
    {
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: 50f);
        var heard = new List<string>();
        round.Ended += _ => heard.Add("game over screen");
        round.Ended += _ => heard.Add("game manager");
        round.Tick(180f);
        CollectionAssert.AreEquivalent(new[] { "game over screen", "game manager" }, heard);
    }

    [Test]
    public void HandlerCallingUpdateStats_DoesNotEndTwice()
    {
        var round = new Round(Difficulty.Easy.CreateRules(), reputation: 50f);
        int calls = 0;
        round.Ended += r => { calls++; r.UpdateStats(5f, 0); r.Tick(500f); };
        round.UpdateStats(50f, 51);
        Assert.AreEqual(1, calls);
        Assert.AreEqual(RoundState.Won, round.State);
    }
}
