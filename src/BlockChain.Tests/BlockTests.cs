// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BlockTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="Block" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace BlockChain.Tests;

/// <summary>
/// A class to test the <see cref="Block"/> class.
/// </summary>
[TestClass]
public class BlockTests
{
    /// <summary>
    /// The length of a Base64 encoded SHA-512 hash: 64 bytes padded to 88 characters.
    /// </summary>
    private const int Base64Sha512Length = 88;

    /// <summary>
    /// Checks whether a fresh block can be mined at all. Up to version 1.0.6.0 this threw an
    /// <see cref="ArgumentOutOfRangeException"/>, because <see cref="Block.Hash"/> is initialized with
    /// <see cref="string.Empty"/> and the loop condition read its first characters before the first hash
    /// existed.
    /// </summary>
    [TestMethod]
    public void MineOnAFreshBlockProducesAHash()
    {
        var block = TestDataProvider.GetBlock();

        block.Mine(2);

        Assert.AreEqual(Base64Sha512Length, block.Hash.Length);
    }

    /// <summary>
    /// Checks whether the mined hash really starts with as many zeros as the difficulty demands.
    /// </summary>
    [TestMethod]
    public void MineProducesTheRequestedLeadingZeros()
    {
        var block = TestDataProvider.GetBlock();

        block.Mine(3);

        StringAssert.StartsWith(block.Hash, "000");
    }

    /// <summary>
    /// Checks whether a difficulty of zero still leaves a hash behind. Every character satisfies an empty
    /// prefix, so this is the case that decides between hashing before and after the comparison.
    /// </summary>
    [TestMethod]
    public void MineWithoutADifficultyProducesAHashAsWell()
    {
        var block = TestDataProvider.GetBlock();

        block.Mine(0);

        Assert.AreEqual(Base64Sha512Length, block.Hash.Length);
    }

    /// <summary>
    /// Checks whether mining counts the attempts in the nonce.
    /// </summary>
    [TestMethod]
    public void MineCountsTheAttemptsInTheNonce()
    {
        var block = TestDataProvider.GetBlock();

        block.Mine(2);

        Assert.AreNotEqual(0, block.Nonce);
        Assert.AreEqual(block.Hash, block.CalculateHash());
    }

    /// <summary>
    /// Checks whether the hash is the Base64 form of a SHA-512 hash, which is 64 bytes.
    /// </summary>
    [TestMethod]
    public void CalculateHashReturnsBase64OfSha512()
    {
        var block = TestDataProvider.GetBlock();

        var hash = block.CalculateHash();

        Assert.AreEqual(Base64Sha512Length, hash.Length);
        Assert.AreEqual(64, Convert.FromBase64String(hash).Length);
    }

    /// <summary>
    /// Checks whether two blocks with the same content get the same hash. That is the precondition for the
    /// chain validation, which recalculates every hash it compares.
    /// </summary>
    [TestMethod]
    public void CalculateHashIsTheSameForTheSameContent()
    {
        var firstBlock = TestDataProvider.GetBlock();
        var secondBlock = TestDataProvider.GetBlock();

        Assert.AreEqual(firstBlock.CalculateHash(), secondBlock.CalculateHash());
    }

    /// <summary>
    /// Checks whether the nonce reaches the hash. If it did not, mining could never find a hash with
    /// leading zeros.
    /// </summary>
    [TestMethod]
    public void CalculateHashChangesWithTheNonce()
    {
        var block = TestDataProvider.GetBlock();
        var hashBefore = block.CalculateHash();

        block.Nonce++;

        Assert.AreNotEqual(hashBefore, block.CalculateHash());
    }

    /// <summary>
    /// Checks whether a changed transaction changes the hash of the block that carries it.
    /// </summary>
    [TestMethod]
    public void CalculateHashChangesWithTheTransactions()
    {
        var block = TestDataProvider.GetBlock();
        var hashBefore = block.CalculateHash();

        block.Transactions[0].Amount = 8;

        Assert.AreNotEqual(hashBefore, block.CalculateHash());
    }
}
