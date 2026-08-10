// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProgramTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="Program" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace BlockChain.Tests;

/// <summary>
/// A class to test the <see cref="Program"/> class. All of its logic sits in the menu loop of
/// <see cref="Program.Main"/>, so the tests feed the loop through the console: the input is a
/// <see cref="StringReader"/> and the output goes into a <see cref="StringWriter"/>. The tests never pass a
/// port, a node that listens would need a free one and would leave a server behind. They share the static
/// state of <see cref="Program"/> and the console, which is why they must not run in parallel.
/// </summary>
[TestClass]
[DoNotParallelize]
public class ProgramTests
{
    /// <summary>
    /// The console input of the test host, put back after every test.
    /// </summary>
    private readonly TextReader originalInput = Console.In;

    /// <summary>
    /// The console output of the test host, put back after every test.
    /// </summary>
    private readonly TextWriter originalOutput = Console.Out;

    /// <summary>
    /// Gives every test a chain and a port of its own. Both live in static members of
    /// <see cref="Program"/>, and the initialization inside <see cref="Program.Main"/> only replaces the
    /// blocks, so the queued transactions of one test would end up in the first block of the next one.
    /// </summary>
    [TestInitialize]
    public void ResetTheProgramState()
    {
        Program.BlockChain = new Chain();
        Program.Port = 0;
    }

    /// <summary>
    /// Gives the console back to the test host.
    /// </summary>
    [TestCleanup]
    public void RestoreTheConsole()
    {
        Console.SetIn(this.originalInput);
        Console.SetOut(this.originalOutput);
    }

    /// <summary>
    /// Checks whether the exit option ends the loop and whether the menu was written before.
    /// </summary>
    [TestMethod]
    [Timeout(30000)]
    public void MainEndsOnTheExitOption()
    {
        var output = RunMain("4\n");

        StringAssert.Contains(output, "4. Exit.");
    }

    /// <summary>
    /// Checks whether an input that is not a number only leads to the menu being written again. Up to version
    /// 1.0.6.0 it ended the process with a <see cref="FormatException"/> out of int.Parse.
    /// </summary>
    [TestMethod]
    [Timeout(30000)]
    public void MainWritesTheMenuAgainForAnInputThatIsNotANumber()
    {
        var output = RunMain("garbage\n\n4\n");

        Assert.AreEqual(3, CountOccurrences(output, "Please select an action:"));
    }

    /// <summary>
    /// Checks whether an input stream that ends without the exit option ends the loop as well. Without that the
    /// loop writes the menu forever, because a closed input never delivers a line again.
    /// </summary>
    [TestMethod]
    [Timeout(30000)]
    public void MainEndsWhenTheInputStreamEnds()
    {
        var output = RunMain(string.Empty);

        Assert.AreEqual(1, CountOccurrences(output, "Please select an action:"));
    }

    /// <summary>
    /// Checks whether a port that is not a number is reported and no server is started, instead of ending the
    /// process with a <see cref="FormatException"/> before anything else happened.
    /// </summary>
    [TestMethod]
    [Timeout(30000)]
    public void MainWithAPortThatIsNotANumberStartsNoServer()
    {
        var output = RunMain("4\n", "NotAPort", TestDataProvider.MinerName);

        StringAssert.Contains(output, "NotAPort is not a valid port, no server is started.");
        Assert.AreEqual(0, Program.Port);
    }

    /// <summary>
    /// Checks whether the name given as second argument is used.
    /// </summary>
    [TestMethod]
    [Timeout(30000)]
    public void MainUsesTheNameFromTheArguments()
    {
        var output = RunMain("4\n", "0", TestDataProvider.MinerName);

        StringAssert.Contains(output, $"Current user is {TestDataProvider.MinerName}.");
    }

    /// <summary>
    /// Checks whether an amount that is not a number drops the transaction instead of ending the process. The
    /// chain must still hold nothing but its genesis block afterwards.
    /// </summary>
    [TestMethod]
    [Timeout(30000)]
    public void MainDropsATransactionWithAnAmountThatIsNotANumber()
    {
        var output = RunMain($"2\n{TestDataProvider.ReceiverName}\nNotAnAmount\n4\n");

        StringAssert.Contains(output, "This is not a valid amount, the transaction was dropped.");
        Assert.AreEqual(1, Program.BlockChain.Blocks.Count);
        Assert.AreEqual(0, Program.BlockChain.PendingTransactions.Count);
    }

    /// <summary>
    /// Checks whether a transaction is mined into the chain of the node. Two blocks and one queued reward are
    /// left behind, the same result the readme describes for two nodes, only without the second one.
    /// </summary>
    [TestMethod]
    [Timeout(30000)]
    public void MainMinesATransactionIntoTheChain()
    {
        var output = RunMain($"2\n{TestDataProvider.ReceiverName}\n7\n4\n", "0", TestDataProvider.MinerName);

        StringAssert.Contains(output, "Please enter the amount.");
        Assert.AreEqual(2, Program.BlockChain.Blocks.Count);
        Assert.AreEqual(TestDataProvider.ReceiverName, Program.BlockChain.Blocks[1].Transactions[0].ToAddress);
        Assert.AreEqual(7, Program.BlockChain.Blocks[1].Transactions[0].Amount);
        Assert.AreEqual(1, Program.BlockChain.PendingTransactions.Count);
        Assert.IsTrue(Program.BlockChain.IsValid());
    }

    /// <summary>
    /// Runs <see cref="Program.Main"/> with the given console input and returns everything it wrote.
    /// </summary>
    /// <param name="input">The lines the console delivers.</param>
    /// <param name="args">The arguments of the program.</param>
    /// <returns>The console output as <see cref="string"/>.</returns>
    private static string RunMain(string input, params string[] args)
    {
        var output = new StringWriter();
        Console.SetIn(new StringReader(input));
        Console.SetOut(output);
        Program.Main(args);
        return output.ToString();
    }

    /// <summary>
    /// Counts how often the given text appears in the given output.
    /// </summary>
    /// <param name="output">The output to search in.</param>
    /// <param name="text">The text to count.</param>
    /// <returns>The number of occurrences as <see cref="int"/>.</returns>
    private static int CountOccurrences(string output, string text)
    {
        var count = 0;
        var index = output.IndexOf(text, StringComparison.Ordinal);

        while (index >= 0)
        {
            count++;
            index = output.IndexOf(text, index + text.Length, StringComparison.Ordinal);
        }

        return count;
    }
}
