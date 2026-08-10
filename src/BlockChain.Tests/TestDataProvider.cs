// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestDataProvider.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to provide the test data used in the tests.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace BlockChain.Tests;

/// <summary>
/// A class to provide the test data used in the tests.
/// </summary>
public static class TestDataProvider
{
    /// <summary>
    /// The name of the miner used in the tests. It is the name the readme uses for the first node.
    /// </summary>
    public const string MinerName = "Test1";

    /// <summary>
    /// The name of the receiver used in the tests. It is the name the readme uses for the second node.
    /// </summary>
    public const string ReceiverName = "Test2";

    /// <summary>
    /// A fixed time stamp. The tests need one because <see cref="Block.CalculateHash"/> hashes the time
    /// stamp, so two blocks can only get the same hash when they carry the same one.
    /// </summary>
    public static readonly DateTime TimeStamp = new(2026, 8, 10, 12, 0, 0);

    /// <summary>
    /// Gets a <see cref="Transaction"/> from the miner to the receiver.
    /// </summary>
    /// <returns>A <see cref="Transaction"/>.</returns>
    public static Transaction GetTransaction()
    {
        return new Transaction
        {
            FromAddress = MinerName,
            ToAddress = ReceiverName,
            Amount = 7
        };
    }

    /// <summary>
    /// Gets a <see cref="Block"/> with the fixed time stamp and one <see cref="Transaction"/>, not mined yet.
    /// </summary>
    /// <returns>A <see cref="Block"/>.</returns>
    public static Block GetBlock()
    {
        return new Block
        {
            TimeStamp = TimeStamp,
            PreviousHash = null,
            Transactions = new List<Transaction> { GetTransaction() }
        };
    }
}
