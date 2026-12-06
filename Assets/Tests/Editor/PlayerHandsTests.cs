using NUnit.Framework;
using UnityEngine;

// Two hand slots: small items take one hand, large items take both.
// Run from Window > General > Test Runner > EditMode.
public class PlayerHandsTests
{
    private PlayerHands hands;
    private ItemSO apple, banana, melon;
    private int changedCount;

    private static ItemSO MakeItem(string name, bool isLarge)
    {
        var item = ScriptableObject.CreateInstance<ItemSO>();
        item.itemName = name;
        item.isLarge = isLarge;
        return item;
    }

    [SetUp]
    public void SetUp()
    {
        hands = new GameObject("Test Hands").AddComponent<PlayerHands>();
        apple = MakeItem("Apple", false);
        banana = MakeItem("Banana", false);
        melon = MakeItem("Watermelon", true);
        changedCount = 0;
        hands.OnHandsChanged += () => changedCount++;
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(hands.gameObject);
        Object.DestroyImmediate(apple);
        Object.DestroyImmediate(banana);
        Object.DestroyImmediate(melon);
    }

    // ---------- CanHold ----------

    [Test]
    public void EmptyHands_CanHoldAnything()
    {
        Assert.IsTrue(hands.CanHold(apple));
        Assert.IsTrue(hands.CanHold(melon));
    }

    [Test]
    public void OneHandFull_CanHoldSmallButNotLarge()
    {
        hands.TryAddItem(apple);
        Assert.IsTrue(hands.CanHold(banana));
        Assert.IsFalse(hands.CanHold(melon));
    }

    [Test]
    public void OnlySecondHandFull_StillBlocksLarge()
    {
        hands.hands[1] = apple;
        Assert.IsFalse(hands.CanHold(melon));
        Assert.IsTrue(hands.CanHold(banana));
    }

    [Test]
    public void HoldingLarge_CanHoldNothingElse()
    {
        hands.TryAddItem(melon);
        Assert.IsFalse(hands.CanHold(apple));
        Assert.IsFalse(hands.CanHold(melon));
    }

    [Test]
    public void CanHold_DoesNotChangeHands()
    {
        hands.CanHold(melon);
        Assert.IsNull(hands.hands[0]);
        Assert.IsNull(hands.hands[1]);
        Assert.AreEqual(0, changedCount);
    }

    // ---------- Adding ----------

    [Test]
    public void SmallItems_FillLeftHandFirst()
    {
        hands.TryAddItem(apple);
        hands.TryAddItem(banana);
        Assert.AreSame(apple, hands.hands[0]);
        Assert.AreSame(banana, hands.hands[1]);
    }

    [Test]
    public void FreedLeftHand_IsFilledBeforeAnythingElse()
    {
        hands.TryAddItem(apple);
        hands.TryAddItem(banana);
        hands.RemoveItem(0);
        hands.TryAddItem(apple);
        Assert.AreSame(apple, hands.hands[0]);
        Assert.AreSame(banana, hands.hands[1]);
        Assert.AreEqual(0, hands.GetNewestHand());
    }

    [Test]
    public void TwoOfTheSameItem_CanBeHeld()
    {
        Assert.IsTrue(hands.TryAddItem(apple));
        Assert.IsTrue(hands.TryAddItem(apple));
        Assert.AreSame(apple, hands.hands[0]);
        Assert.AreSame(apple, hands.hands[1]);
    }

    [Test]
    public void FailedAdd_LeavesHandsUnchanged()
    {
        hands.TryAddItem(apple);
        Assert.IsFalse(hands.TryAddItem(melon));
        Assert.AreSame(apple, hands.hands[0]);
        Assert.IsNull(hands.hands[1]);
    }

    // ---------- Removing ----------

    [Test]
    public void RemovingSmall_EmptiesOnlyThatHand()
    {
        hands.TryAddItem(apple);
        hands.TryAddItem(banana);
        Assert.AreSame(banana, hands.RemoveItem(1));
        Assert.AreSame(apple, hands.hands[0]);
        Assert.IsNull(hands.hands[1]);
    }

    [Test]
    public void RemovingLargeFromEitherHand_EmptiesBoth()
    {
        hands.TryAddItem(melon);
        Assert.AreSame(melon, hands.RemoveItem(1));
        Assert.IsNull(hands.hands[0]);
        Assert.IsNull(hands.hands[1]);
    }

    [Test]
    public void RemovingFromEmptyHand_ReturnsNull()
    {
        Assert.IsNull(hands.RemoveItem(0));
        Assert.IsNull(hands.RemoveItem(1));
    }

    // ---------- Newest hand ----------

    [Test]
    public void NewestHand_EmptyIsMinusOne() => Assert.AreEqual(-1, hands.GetNewestHand());

    [Test]
    public void NewestHand_FollowsLastPickup()
    {
        hands.TryAddItem(apple);
        Assert.AreEqual(0, hands.GetNewestHand());
        hands.TryAddItem(banana);
        Assert.AreEqual(1, hands.GetNewestHand());
    }

    [Test]
    public void NewestHand_FallsBackToOtherHandWhenNewestIsRemoved()
    {
        hands.TryAddItem(apple);
        hands.TryAddItem(banana);
        hands.RemoveItem(1);
        Assert.AreEqual(0, hands.GetNewestHand());
    }

    [Test]
    public void NewestHand_LargeItemIsHandZero()
    {
        hands.TryAddItem(melon);
        Assert.AreEqual(0, hands.GetNewestHand());
    }

    // ---------- Change event (drives the hand UI) ----------

    [Test]
    public void Event_FiresOnAddAndRemove()
    {
        hands.TryAddItem(apple);
        hands.RemoveItem(0);
        Assert.AreEqual(2, changedCount);
    }

    [Test]
    public void Event_DoesNotFireOnFailedAdd()
    {
        hands.TryAddItem(melon);
        hands.TryAddItem(apple);
        Assert.AreEqual(1, changedCount);
    }

    [Test]
    public void Event_DoesNotFireWhenRemovingFromEmptyHand()
    {
        hands.RemoveItem(0);
        Assert.AreEqual(0, changedCount);
    }
}
