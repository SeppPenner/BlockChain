# Project rules for Claude

## What this is

BlockChain is a small example implementation of a block chain in C#: a console application that
mines blocks with a proof of work, keeps a list of transactions and synchronizes its chain with
other instances of itself over WebSockets. It follows the four c-sharpcorner articles linked in
`README.md`, so the code deliberately stays close to that tutorial. The repository is a code
example, it is **not** published as a NuGet package and there is no installer: no
`GeneratePackageOnBuild`, no push script, no setup folder. Consumers clone it and run it.

One solution `src/BlockChain.sln` with exactly two projects:

- `src/BlockChain/BlockChain.csproj`, `OutputType` `Exe`, the whole application.
- `src/BlockChain.Tests/BlockChain.Tests.csproj`, MSTest, added in version 1.0.7.0.

Layout inside `src/BlockChain`:

- `Program.cs`: the entry point. Holds the process wide state (`BlockChain`, `Port`, `name`) as
  static members, starts the server when a port was passed, and runs the console menu with the four
  options connect, add transaction, display chain and exit.
- `Block.cs`: one block. `CalculateHash` hashes time stamp, previous hash, the serialized
  transactions and the nonce with SHA-512 and returns Base64, `Mine` increments the nonce until the
  hash starts with as many `0` characters as the difficulty demands.
- `BlockChain.cs`: the chain. `InitializeChain` and `AddGenesisBlock` create the first block,
  `CreateTransaction` queues a transaction, `ProcessPendingTransactions` turns the queue into a
  block and pays the miner reward, `AddBlock` links and mines, `IsValid` walks the chain and checks
  every hash and every back link.
- `Transaction.cs`: the payload type, three properties, no logic.
- `P2PServer.cs`: a `WebSocketBehavior`. `Start` opens the `WebSocketServer`, `OnMessage` takes a
  chain from a peer and adopts it when it is valid and longer than the own one.
- `P2PClient.cs`: the other direction, one `WebSocket` per server URL in a dictionary, `Connect`,
  `Broadcast` and `Close`.
- `GlobalUsings.cs`: all usings of the project.
- `Properties/launchSettings.json`: the single profile `BlockChain` with the arguments `6001 Test`.
  The file is tracked on purpose, it documents how to start the thing in Visual Studio.

Layout inside `src/BlockChain.Tests`:

- `BlockTests.cs`: mining a fresh block, the leading zeros, a difficulty of zero, the nonce, and
  what the hash reacts to.
- `BlockChainTests.cs`: the genesis block, a second initialization, the transaction queue, the
  block that the queue becomes, the miner reward, the back link, `IsValid` with an untouched chain,
  a changed transaction, a broken back link, the genesis block it does not check, and the JSON
  roundtrip a chain survives between two nodes.
- `ProgramTests.cs`: the menu loop of `Main`, driven through a redirected console. It covers the
  three inputs that used to end the process and the transaction that goes into the chain.
- `TestDataProvider.cs`: the two names from the readme, a fixed time stamp and the transaction and
  block both test classes use.
- `GlobalUsings.cs`: all usings of the test project, including the alias
  `Chain = BlockChain.BlockChain`, which keeps the test code readable, see the quirks.

Repository root: `README.md` (the only user documentation, with the two node sample and the links
to the articles), `Changelog.md`, `License.txt` (MIT), `.gitattributes` and `.gitignore`. The
`.editorconfig` lives in `src`, not in the root. There is no `Updating.md`, no `HowToUse.md` and no
screenshots.

## Build

```powershell
dotnet build src/BlockChain.sln
```

```powershell
dotnet test src/BlockChain.sln
```

Running two nodes, which is the only way to exercise the P2P part:

```powershell
dotnet run --project src/BlockChain/BlockChain.csproj -- 6001 Test1
dotnet run --project src/BlockChain/BlockChain.csproj -- 6002 Test2
```

- Single target framework `net11.0` in both projects, no multi-targeting. `RuntimeIdentifiers` is
  `win-x64` in the application project, see the quirks.
- All build properties live directly in the two `.csproj` files and are duplicated there. There is
  **no** `Directory.Build.props` in this repository.
- `TreatWarningsAsErrors` is enabled, so every warning breaks the build, NuGet warnings (`NU****`)
  from restore included. A clean build reports zero warnings, keep it that way.
- `NU1803` (HTTP source usage during restore) is the one warning suppressed via `NoWarn`. Fix
  warnings instead of extending that list. `NuGetAudit` and `NuGetAuditMode=all` are on, so a
  vulnerable transitive package fails the build too.
- Versions come from GitVersion.MsBuild out of the git tags, for example `1.0.7-1` for the first
  commit after tag `1.0.6`. Never edit a version property or an assembly version by hand.
- Restore needs nuget.org. If a private feed is configured globally on the machine and answers 404
  for public packages, restore fails with `NU1301`. Then build with an explicit source:
  `dotnet build src/BlockChain.sln --source https://api.nuget.org/v3/index.json`.
- Tests are MSTest, in the single test project `src/BlockChain.Tests`, which follows the same
  package set as the sibling repositories: `Microsoft.NET.Test.Sdk`, `MSTest.TestAdapter`,
  `MSTest.TestFramework`, `coverlet.collector` and `GitVersion.MsBuild`. `dotnet test` runs 26 tests,
  they need no network and no free port. `ProgramTests` redirects the console and resets the static
  members of `Program`, which is why the class is marked `[DoNotParallelize]` and why the tests must
  never pass a real port.
- Beyond the tests, a behaviour change is verified by actually starting a node, and a change to the
  P2P part by starting two of them. Never claim a run happened without running it.

## Code conventions

Follow the surrounding code, it is consistent throughout every file:

- File header comment block with `<copyright file="..." company="Hämmer Electronics">` and a
  `<summary>`, then the file-scoped namespace.
- XML doc comments on every type and every member, private members and constants included, no
  exceptions.
- `Nullable`, `ImplicitUsings` and `LangVersion latest` are enabled.
- New `using` directives go into the `GlobalUsings.cs` of the respective project, inside the
  existing `#pragma warning disable IDE0065` block, never at the top of a file. The editorconfig
  requires usings inside the namespace (`csharp_using_directive_placement=inside_namespace:warning`),
  which global usings cannot satisfy, that is what the pragma is for. Do not add other pragmas. The
  comment text in that block is German because Visual Studio generated it, leave it alone.
- Fields, properties, methods and events are always accessed with `this.` qualification
  (`dotnet_style_qualification_for_*` at severity `warning`). Static members of `Program` are
  reached as `Program.BlockChain` and `Program.Port` from the two P2P classes.
- `src/.editorconfig` also enforces braces everywhere, no multiple blank lines, four spaces, CRLF,
  UTF-8, file scoped namespaces, `System` usings sorted first and `IDE0005` as warning. Analyzer
  warnings are fixed, not silenced.

## Known quirks

Do not silently "clean up" these, they are existing behaviour:

- **The type `BlockChain` lives in the namespace `BlockChain`.** The project, the assembly, the
  namespace and the central class all carry the same name, and `Program` has a static property
  `BlockChain` of type `BlockChain` on top of that. It compiles because the compiler prefers the
  type over the namespace here, but it is the reason the test project aliases the type as `Chain` in
  its `GlobalUsings.cs`. Do not rename anything to "fix" this, the JSON that goes over the wire and
  the article the code follows both depend on the names.
- **Process wide static state.** `P2PClient` and `P2PServer` read and replace `Program.BlockChain`
  directly instead of getting the chain passed in. That is why there can only ever be one chain per
  process and why the classes cannot be unit tested without starting a node.
- **`Program.Server` never handles a message.** WebSocketSharp creates its own `P2PServer` instance
  per connection through `AddWebSocketService<P2PServer>`, so the instance in `Program` exists only
  to call `Start` on it. Consequently `chainSynched` is per connection, not per process, which is
  what makes the "send my chain once" logic work at all.
- **Leading zeros are Base64 characters, not bits.** `CalculateHash` returns
  `Convert.ToBase64String`, and `Mine` compares the first `Difficulty` characters of that string
  against `0`. With the default difficulty `2` that is one chance in 4096 per attempt, not the 8
  bits the wording suggests. Raising the difficulty by one multiplies the work by 64.
- **`IsValid` never checks the hash of the genesis block.** Its loop starts at index one, so the
  first block is only covered indirectly, through the back link of its successor. A chain that holds
  nothing but a genesis block is therefore valid with any hash at all. There is a test that pins
  this down, it is the tutorial's behaviour and not an oversight of the test.
- **A node that exits right after a transaction loses the broadcast.** The receiving node processes
  the close of the connection before the last data frames, so the chain never arrives. Two nodes
  only sync while both stay alive, which is what the two console windows in the readme do. This is
  worth knowing before hunting for a bug in the sync logic, it is in WebSocketSharp and in the
  send-then-close order of the client.
- **The hash input is culture dependent and ASCII.** `CalculateHash` interpolates
  `this.TimeStamp` without a format, so the string depends on the current culture of the process,
  and it converts the result with `Encoding.ASCII`, which turns every umlaut in a name into `?`.
  Two nodes on machines with different regional settings compute different hashes for the same
  block and therefore reject each other's chains. Changing either one changes every hash, so it is
  a deliberate decision and not a cleanup.
- **The miner is paid in the next block.** `ProcessPendingTransactions` first turns the queue into
  a block and only then puts the reward transaction into the now empty queue. The reward for block
  `n` is therefore mined into block `n + 1`, and the reward for the last block of a session is
  never mined at all.
- **`InitializeChain` swallows queued transactions into the genesis block.** It throws away all
  blocks and lets `CreateGenesisBlock` take over whatever sits in `PendingTransactions`, so a second
  call turns queued transactions into the content of the new first block, mined without a reward for
  anybody. In `Main` that makes no difference because it is the first call, elsewhere it would.
- **`WebSocketSharp-netstandard` is a fork and version 1.0.1 is its last release.** The original
  `WebSocketSharp` has no stable release at all, only prereleases. `dotnet list package --outdated`
  reports nothing for this package because 1.0.1 really is the newest version, that is not an
  oversight.
- **`RuntimeIdentifiers` is `win-x64` although nothing here is Windows specific.** Version 1.0.6.0
  dropped `net11.0-windows`, `WinExe` and Windows Forms ("Moved to Linux as well.") but kept the
  identifier list. It only preselects what `dotnet publish -r` offers, the build and a normal
  publish work on Linux regardless.
- **The server address is hardcoded.** `P2PServer` listens on `ws://127.0.0.1:<port>`, only the
  port comes from the command line. Without a port argument no server starts and the node is a pure
  client.
- **AppVeyor badge without CI in the repository.** `README.md` links an AppVeyor build that is
  configured outside of this repository. There is no `.github` folder and no pipeline file here.
- **`src/BlockChain.sln.DotSettings`** is tracked and holds nothing but a ReSharper user dictionary
  with the single word `Haemmer`. Leave it alone.
- **`.gitattributes` sets `* text=auto`** and every rule of the Visual Studio template below it is
  commented out. There is no binary file in this repository, a new one would need its own rule.
- **`README.md` is spelled in capitals** here, unlike the `Readme.md` of the sibling repositories.
  Renaming it breaks the links in the badges and in the changelog.

## Releasing

1. Make the change.
2. Add an entry at the top of `Changelog.md` in the existing format:
   `* **Version 1.0.7.0 (2026-08-10)** : Short description.`
3. Commit that.
4. Tag the commit with the plain version number, no `v` prefix (`1.0.6`, `1.0.5`, ...). The existing
   tags are lightweight tags, create new ones the same way.
5. Push the commits and the tag.

The version in the `Changelog.md` has four parts (`1.0.7.0`), the tag has three (`1.0.7`).
GitVersion turns the tag into the assembly version, so an untagged commit produces something like
`1.0.7-1+Branch.master.Sha...`. There is no installer to build and no package to push, so the
release ends with the push.

## Git

- **Never amend a commit.** No `git commit --amend`, not for a typo in the message, not to add a
  forgotten file, not even when the commit is still local. Write a follow-up commit instead. The
  release versions come from tags on exact commits, an amended commit leaves its tag pointing at a
  commit that no longer exists in the branch.

## Writing style

- Commit messages are written **in English only**: short, precise subject line, explanatory body
  when needed.
- Code comments and comments in project files such as `.csproj` are **always English**, regardless
  of the language used in the conversation.
- **No em dashes or en dashes** (`—`, `–`), neither in prose, commit messages, code comments nor
  documentation. Use a regular hyphen, comma, colon, parentheses or a separate sentence.
- German texts (documentation, chat replies) always use real umlauts and ß, never ASCII
  transliterations such as `ae`, `oe`, `ue` or `ss`. Identifiers, file names and configuration keys
  stay unchanged where umlauts are technically undesirable.
