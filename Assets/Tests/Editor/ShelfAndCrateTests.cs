using NUnit.Framework;
using UnityEngine;

// The real Shelf.TryTake / TryReturn methods, and the supply crate's restock price.
// Run from Window > General > Test Runner > EditMode.
public class ShelfTests
{
    private Shelf shelf;
    private PlayerHands hands;
    private ItemSO apple, melon, banana;
    private ShelfSlot appleSlot, melonSlot;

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
        apple = MakeItem("Apple", false);
        melon = MakeItem("Watermelon", true);
        banana = MakeItem("Banana", false);

        shelf = new GameObject("Test Shelf").AddComponent<Shelf>();
        appleSlot = new ShelfSlot { item = apple, stock = 2, maxStock = 3 };
        melonSlot = new ShelfSlot { item = melon, stock = 1, maxStock = 2 };
        shelf.slots.Add(appleSlot);
        shelf.slots.Add(melonSlot);

        hands = new GameObject("Test Hands").AddComponent<PlayerHands>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(shelf.gameObject);
        Object.DestroyImmediate(hands.gameObject);
        Object.DestroyImmediate(apple);
        Object.DestroyImmediate(melon);
        Object.DestroyImmediate(banana);
    }

    // ---------- Taking ----------

    [Test]
    public void Take_MovesOneItemIntoHands()
    {
        Assert.IsTrue(shelf.TryTake(appleSlot, hands));
        Assert.AreEqual(1, appleSlot.stock);
        Assert.AreSame(apple, hands.hands[0]);
    }

    [Test]
    public void Take_TwiceEmptiesTheSlot()
    {
        shelf.TryTake(appleSlot, hands);
        shelf.TryTake(appleSlot, hands);
        Assert.AreEqual(0, appleSlot.stock);
    }

    [Test]
    public void Take_OutOfStock_Fails()
    {
        appleSlot.stock = 0;
        Assert.IsFalse(shelf.TryTake(appleSlot, hands));
        Assert.IsNull(hands.hands[0]);
        Assert.AreEqual(0, appleSlot.stock);
    }

    [Test]
    public void Take_HandsFull_KeepsStock()
    {
        appleSlot.stock = 3;
        shelf.TryTake(appleSlot, hands);
        shelf.TryTake(appleSlot, hands);
        Assert.IsFalse(shelf.TryTake(appleSlot, hands));
        Assert.AreEqual(1, appleSlot.stock);
    }

    [Test]
    public void Take_LargeWithOneHandFull_KeepsStock()
    {
        shelf.TryTake(appleSlot, hands);
        Assert.IsFalse(shelf.TryTake(melonSlot, hands));
        Assert.AreEqual(1, melonSlot.stock);
    }

    [Test]
    public void Take_Large_UsesBothHands()
    {
        Assert.IsTrue(shelf.TryTake(melonSlot, hands));
        Assert.AreSame(melon, hands.hands[0]);
        Assert.AreSame(melon, hands.hands[1]);
        Assert.AreEqual(0, melonSlot.stock);
    }

    // ---------- Putting back ----------

    [Test]
    public void Return_PutsHeldItemBack()
    {
        shelf.TryTake(appleSlot, hands);
        Assert.IsTrue(shelf.TryReturn(appleSlot, hands));
        Assert.AreEqual(2, appleSlot.stock);
        Assert.IsNull(hands.hands[0]);
    }

    [Test]
    public void Return_ShelfFull_Fails()
    {
        hands.TryAddItem(apple);
        appleSlot.stock = appleSlot.maxStock;
        Assert.IsFalse(shelf.TryReturn(appleSlot, hands));
        Assert.AreSame(apple, hands.hands[0]);
        Assert.AreEqual(3, appleSlot.stock);
    }

    [Test]
    public void Return_NotHoldingThatItem_Fails()
    {
        hands.TryAddItem(banana);
        Assert.IsFalse(shelf.TryReturn(appleSlot, hands));
        Assert.AreEqual(2, appleSlot.stock);
        Assert.AreSame(banana, hands.hands[0]);
    }

    [Test]
    public void Return_EmptyHands_Fails() => Assert.IsFalse(shelf.TryReturn(appleSlot, hands));

    [Test]
    public void Return_OnlyPutsBackOneOfTwo()
    {
        hands.TryAddItem(apple);
        hands.TryAddItem(apple);
        appleSlot.stock = 1;
        shelf.TryReturn(appleSlot, hands);
        Assert.AreEqual(2, appleSlot.stock);
        Assert.IsNull(hands.hands[0]);
        Assert.AreSame(apple, hands.hands[1]);
    }

    [Test]
    public void Return_FindsItemInSecondHand()
    {
        hands.TryAddItem(banana);
        hands.TryAddItem(apple);
        Assert.IsTrue(shelf.TryReturn(appleSlot, hands));
        Assert.AreSame(banana, hands.hands[0]);
        Assert.IsNull(hands.hands[1]);
    }

    [Test]
    public void Return_Large_FreesBothHands()
    {
        shelf.TryTake(melonSlot, hands);
        Assert.IsTrue(shelf.TryReturn(melonSlot, hands));
        Assert.IsNull(hands.hands[0]);
        Assert.IsNull(hands.hands[1]);
        Assert.AreEqual(1, melonSlot.stock);
    }

    [Test]
    public void TakeThenReturn_LeavesEverythingAsItWas()
    {
        shelf.TryTake(appleSlot, hands);
        shelf.TryReturn(appleSlot, hands);
        Assert.AreEqual(2, appleSlot.stock);
        Assert.AreEqual(-1, hands.GetNewestHand());
    }

    [Test]
    public void Prompt_IsShelfName()
    {
        shelf.shelfName = "Fruit Stand";
        Assert.AreEqual("Fruit Stand", shelf.GetInteractionPrompt());
    }
}

public class SupplyCrateCostTests
{
    private ItemSO item;

    [SetUp]
    public void SetUp() => item = ScriptableObject.CreateInstance<ItemSO>();

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(item);

    // Half the shelf price, rounded up
    [TestCase(10, 5)]
    [TestCase(5, 3)]
    [TestCase(1, 1)]
    [TestCase(2, 1)]
    [TestCase(0, 0)]
    [TestCase(99, 50)]
    public void Cost_IsHalfBasePriceRoundedUp(int basePrice, int expectedCost)
    {
        item.basePrice = basePrice;
        item.currentPrice = 0;
        Assert.AreEqual(expectedCost, SupplyCrate.GetCost(item));
    }

    [Test]
    public void Cost_UsesCurrentPriceWhenSet()
    {
        item.basePrice = 4;
        item.currentPrice = 11;
        Assert.AreEqual(6, SupplyCrate.GetCost(item));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(7)]
    [TestCase(20)]
    public void SellingAtShelfPrice_NeverLosesMoney(int price)
    {
        item.basePrice = price;
        Assert.GreaterOrEqual(ShopManager.GetPrice(item), SupplyCrate.GetCost(item));
    }

    [Test]
    public void Prompt_IsSupplyCrate()
    {
        var go = new GameObject("Test Crate");
        Assert.AreEqual("Supply Crate", go.AddComponent<SupplyCrate>().GetInteractionPrompt());
        Object.DestroyImmediate(go);
    }
}
