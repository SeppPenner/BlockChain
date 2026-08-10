// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BlockChainTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the chain class. It is used as Chain here, the alias from the global usings, because the
//   class, the namespace, the assembly and the project all carry the name BlockChain.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace BlockChain.Tests;

/// <summary>
/// A class to test the <see cref="Chain"/> class.
/// </summary>
[TestClass]
public class BlockChainTests
{
    /// <summary>
    /// The reward one mined block pays, the private constant of the chain class.
    /// </summary>
    private const int Reward = 1;

    /// <summary>
    /// Checks whether the initialization leaves exactly one mined genesis block behind.
    /// </summary>
    [TestMethod]
    public void InitializeChainCreatesOneMinedGenesisBlock()
    {
        var chain = new Chain();

        chain.InitializeChain();

        Assert.AreEqual(1, chain.Blocks.Count);
        Assert.AreEqual(0, chain.Blocks[0].Index);
        Assert.IsNull(chain.Blocks[0].PreviousHash);
        StringAssert.StartsWith(chain.Blocks[0].Hash, "00");
    }

    /// <summary>
    /// Checks what a second initialization does with a transaction that is still queued: it throws away all
    /// blocks and writes the queue into the new genesis block, without mining a reward for anyone. So the
    /// transaction is not lost, but it ends up in a block nobody was paid for.
    /// </summary>
    [TestMethod]
    public void InitializeChainWritesQueuedTransactionsIntoTheNewGenesisBlock()
    {
        var chain = new Chain();
        chain.InitializeChain();
        chain.CreateTransaction(TestDataProvider.GetTransaction());

        chain.InitializeChain();

        Assert.AreEqual(1, chain.Blocks.Count);
        Assert.AreEqual(0, chain.PendingTransactions.Count);
        Assert.AreEqual(1, chain.Blocks[0].Transactions.Count);
        Assert.AreEqual(TestDataProvider.ReceiverName, chain.Blocks[0].Transactions[0].ToAddress);
    }

    /// <summary>
    /// Checks whether a created transaction waits in the queue instead of going into a block right away.
    /// </summary>
    [TestMethod]
    public void CreateTransactionPutsTheTransactionIntoTheQueue()
    {
        var chain = new Chain();
        chain.InitializeChain();

        chain.CreateTransaction(TestDataProvider.GetTransaction());

        Assert.AreEqual(1, chain.PendingTransactions.Count);
        Assert.AreEqual(TestDataProvider.ReceiverName, chain.PendingTransactions[0].ToAddress);
        Assert.AreEqual(1, chain.Blocks.Count);
    }

    /// <summary>
    /// Checks whether processing the queue moves it into a new block and empties it.
    /// </summary>
    [TestMethod]
    public void ProcessPendingTransactionsMovesTheQueueIntoANewBlock()
    {
        var chain = new Chain();
        chain.InitializeChain();
        chain.CreateTransaction(TestDataProvider.GetTransaction());

        chain.ProcessPendingTransactions(TestDataProvider.MinerName);

        Assert.AreEqual(2, chain.Blocks.Count);
        Assert.AreEqual(1, chain.Blocks[1].Transactions.Count);
        Assert.AreEqual(TestDataProvider.MinerName, chain.Blocks[1].Transactions[0].FromAddress);
        Assert.AreEqual(7, chain.Blocks[1].Transactions[0].Amount);
    }

    /// <summary>
    /// Checks whether the miner is paid into the queue and not into the block that was just mined. The reward
    /// for a block therefore always waits for the next one.
    /// </summary>
    [TestMethod]
    public void ProcessPendingTransactionsPaysTheMinerWithTheNextBlock()
    {
        var chain = new Chain();
        chain.InitializeChain();
        chain.CreateTransaction(TestDataProvider.GetTransaction());

        chain.ProcessPendingTransactions(TestDataProvider.MinerName);

        Assert.AreEqual(1, chain.PendingTransactions.Count);
        Assert.IsNull(chain.PendingTransactions[0].FromAddress);
        Assert.AreEqual(TestDataProvider.MinerName, chain.PendingTransactions[0].ToAddress);
        Assert.AreEqual(Reward, chain.PendingTransactions[0].Amount);
    }

    /// <summary>
    /// Checks whether an added block is numbered and linked to its predecessor and whether the latest block is
    /// the one that was added last.
    /// </summary>
    [TestMethod]
    public void AddBlockLinksTheBlockToItsPredecessor()
    {
        var chain = new Chain();
        chain.InitializeChain();
        var genesisHash = chain.Blocks[0].Hash;

        chain.AddBlock(TestDataProvider.GetBlock());

        Assert.AreEqual(2, chain.Blocks.Count);
        Assert.AreEqual(1, chain.Blocks[1].Index);
        Assert.AreEqual(genesisHash, chain.Blocks[1].PreviousHash);
        Assert.AreEqual(chain.Blocks[1].Hash, chain.GetLatestBlock().Hash);
    }

    /// <summary>
    /// Checks whether a chain that nobody touched is reported as valid.
    /// </summary>
    [TestMethod]
    public void IsValidReturnsTrueForAnUntouchedChain()
    {
        var chain = new Chain();
        chain.InitializeChain();
        chain.CreateTransaction(TestDataProvider.GetTransaction());
        chain.ProcessPendingTransactions(TestDataProvider.MinerName);
        chain.ProcessPendingTransactions(TestDataProvider.MinerName);

        Assert.AreEqual(3, chain.Blocks.Count);
        Assert.IsTrue(chain.IsValid());
    }

    /// <summary>
    /// Checks whether a changed amount is caught. The hash of the block does not fit its content anymore.
    /// </summary>
    [TestMethod]
    public void IsValidReturnsFalseWhenATransactionWasChanged()
    {
        var chain = new Chain();
        chain.InitializeChain();
        chain.CreateTransaction(TestDataProvider.GetTransaction());
        chain.ProcessPendingTransactions(TestDataProvider.MinerName);

        chain.Blocks[1].Transactions[0].Amount = 1000;

        Assert.IsFalse(chain.IsValid());
    }

    /// <summary>
    /// Checks whether a broken back link is caught. The block itself is untouched here, only the hash of its
    /// predecessor was replaced, so this is the second of the two checks.
    /// </summary>
    [TestMethod]
    public void IsValidReturnsFalseWhenTheBackLinkWasBroken()
    {
        var chain = new Chain();
        chain.InitializeChain();
        chain.CreateTransaction(TestDataProvider.GetTransaction());
        chain.ProcessPendingTransactions(TestDataProvider.MinerName);

        chain.Blocks[0].Hash = "00SomethingElse";

        Assert.IsFalse(chain.IsValid());
    }

    /// <summary>
    /// Checks whether a chain that holds nothing but the genesis block is valid even with a hash that does not
    /// fit its content. The loop of the validation starts at index one, so the first block is only covered by
    /// the back link of its successor.
    /// </summary>
    [TestMethod]
    public void IsValidDoesNotCheckTheHashOfTheGenesisBlock()
    {
        var chain = new Chain();
        chain.InitializeChain();

        chain.Blocks[0].Hash = "00SomethingElse";

        Assert.IsTrue(chain.IsValid());
    }

    /// <summary>
    /// Checks whether a chain survives the way it travels between two nodes: serialized to JSON and read back.
    /// A chain that does not stay valid over that roundtrip would never be accepted by a peer.
    /// </summary>
    [TestMethod]
    public void AChainStaysValidAfterAJsonRoundtrip()
    {
        var chain = new Chain();
        chain.InitializeChain();
        chain.CreateTransaction(TestDataProvider.GetTransaction());
        chain.ProcessPendingTransactions(TestDataProvider.MinerName);

        var readBackChain = JsonConvert.DeserializeObject<Chain>(JsonConvert.SerializeObject(chain));

        Assert.IsNotNull(readBackChain);
        Assert.AreEqual(chain.Blocks.Count, readBackChain.Blocks.Count);
        Assert.AreEqual(chain.GetLatestBlock().Hash, readBackChain.GetLatestBlock().Hash);
        Assert.IsTrue(readBackChain.IsValid());
    }
}
