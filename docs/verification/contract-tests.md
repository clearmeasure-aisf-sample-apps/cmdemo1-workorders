# Contract Tests

Contract tests guard the message boundary between the Blazor WebAssembly **consumer** and the
server **provider**. The client posts a single `WebServiceMessage` (`src/Core/Messaging/WebServiceMessage.cs`)
to one endpoint (`SingleApiController`). The message carries:

- `TypeName` — the remote type's `FullName + ", " + AssemblyName`, exactly as
  `new WebServiceMessage(request)` builds it.
- `Body` — the `System.Text.Json` serialization of the request.

The remote type always implements `IRemotableRequest` or `IRemotableEvent` (both in
`src/Core`). The server resolves `TypeName` back to a `Type` with `Type.GetType` and
deserializes `Body` into it (`WebServiceMessage.GetBodyObject()`).

## Why rolling deploy matters

During a rolling deploy, browsers keep running the **old, cached** WASM client against the
**new** server. If a change renames or moves a remotable type, renames or removes a property,
or changes a property's type, the old client's `TypeName`/`Body` no longer match the new server —
silently breaking in-flight users with no build-time signal. Nothing guarded this before these
tests; the contract file below is that guard.

## What is checked

`src/UnitTests/Contracts/remotable-message-contract.json` records, for every concrete type in the
Core assembly implementing `IRemotableRequest` or `IRemotableEvent`, its `TypeName`, its interface
membership (`IsRequest` / `IsEvent`), and each **wire-contract** property's name and JSON-relevant
type name (also in `FullName, AssemblyName` form so it resolves via `Type.GetType`). A
wire-contract property is a public instance property with a public setter or an `init` accessor —
the properties `System.Text.Json` actually deserializes. Get-only computed properties (for example
`TransitionVerbPastTense`, `Role`, and `StateTransitionEvent` on state commands) are not part of the
wire contract and are intentionally not recorded. The file is sorted, deterministic, and
pretty-printed.

Recording `IsRequest` / `IsEvent` in the file means **discovery never calls `Type.GetType`**: a
removed type fails its own `TestCaseSource` case instead of crashing NUnit discovery.

The tests in `src/UnitTests/Contracts/RemotableMessageContractTests.cs` verify:

- **ShouldHaveACommittedContractFile** — the contract file exists (a missing file is a failure,
  not a zero-case pass).
- **ShouldKeepEveryPublishedMessageType** — every `TypeName` in the contract still resolves and
  still carries the `IRemotableRequest`/`IRemotableEvent` membership recorded in the file.
- **ShouldKeepEveryPublishedProperty** — for every contract entry, every recorded property still
  exists with the same type. Additions pass; removals, renames, and type changes fail.
- **ShouldRoundTripASampleOfEachContractType** — for each contract type, a minimal instance is
  wrapped in `new WebServiceMessage(instance)` and passed through `GetBodyObject()`; the
  deserialized type must equal the original (consumer → provider round trip).
- **ShouldListNewMessageTypesInTheContract** — every current remotable type is present in the
  contract file, so adding a new type forces a deliberate contract update.

Per-type and per-property failures are reported individually via `TestCaseSource` with private
static sources that only read the JSON file (no `Type.GetType` at discovery time).

## How to run

```
dotnet test src/UnitTests -c Release --filter "FullyQualifiedName~RemotableMessageContractTests"
```

## How to regenerate the contract deliberately

A normal CI test must never write into the source tree, so regeneration is an **explicit** test
only. When a remotable type or property is **added on purpose**, run it directly:

```
dotnet test src/UnitTests -c Release --filter "FullyQualifiedName~RemotableMessageContractTests.ShouldRegenerateContract"
```

The generator is production-free: `src/UnitTests/Contracts/RemotableContractBuilder.cs` builds the
model from Core-assembly reflection; the model records live in
`src/UnitTests/Contracts/RemotableTypeContract.cs` and `RemotablePropertyContract.cs`.

## Results

At the time of writing the contract covers **41 remotable types** and **79 wire-contract
properties** across the Core assembly. All contract tests pass (162 test cases, including
per-type and per-property cases).

## Proof it catches a break

Temporarily renamed `UserName` → `UserNameRenamed` on `UserLoggedInEvent` in Core (plus its
validator, handler, and one test reference) and ran the contract tests. One case failed as expected:

```
Failed ShouldKeepEveryPublishedProperty(
  "ClearMeasure.Bootcamp.Core.Model.Events.UserLoggedInEvent, ClearMeasure.Bootcamp.Core",
  "UserName", "System.String, System.Private.CoreLib") [37 ms]
  Error Message:
   Shouldly.ShouldAssertException : property should not be null but was
    Property 'UserName' was removed or renamed on
    'ClearMeasure.Bootcamp.Core.Model.Events.UserLoggedInEvent, ClearMeasure.Bootcamp.Core'
```

The Core change was then reverted (`git checkout` of the Core file and the touched test file) and
the full contract suite is green again.

## Bug found

None. Every remotable type round-trips through `WebServiceMessage`/`GetBodyObject()` without
error, every `TypeName` resolves, and every recorded property is serializable. No production
change was required.
