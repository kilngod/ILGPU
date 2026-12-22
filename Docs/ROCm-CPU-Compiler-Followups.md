# CPU compiler follow-ups retained on rocm_fixes

These CPU findings are separate from the reduced-storage ROCm loop-header repair
in MethodEmitter.cs. Do not broaden that repair or claim CPU fixes from its GPU
qualification. Keep the structured ROCm regression in RuntimeFoldExecutionTests.
CPU uses its own vectorized/masked emission path. No CPU fix or upstream PR merge
is included here. No packages are needed for reproduction or PR review.

## Tracked findings

| ID | Status and reproducer | Observed failure | Acceptance control |
| --- | --- | --- | --- |
| CPU-001 | Open: vectorized stored-fold compilation, O0/O1/O2 | CS1503: float[] passed where scalar float/int operands are required | Both stored-fold kernels compile and execute against independent .NET Half words, including zero, 1, 33, 65 and 129 terms |
| CPU-002 | Open: nested vector selection emission, same fixture | CS0136: generated _sel_..._t temporary collides with an enclosing local | No generated-name collision; nested selections and while-loop joins preserve per-lane results |
| CPU-003 | Open, confirmed on unchanged eac89529 and patched compiler | CPU_BasicLoopExecutionTests.LoopWithBreak_ProducesCorrectOutput returns 21 instead of 15 | Exact output 15,15,15,15, plus unchanged continue/zero-trip/per-lane controls |

CPU-001/002 arose after fixing an ambiguous System.Half reference in the new
fixture. That fixture ambiguity is corrected and is not a compiler finding.
CPU-003 is directly confirmed on the unchanged source baseline
`eac895296e7e34ef6c8edf77fd95af9504ba9707`. CPU-001/002 reproduce in the separate
CPU emitter, which this GPU patch does not modify; a dedicated unchanged-baseline
retest of those new fixtures remains part of PR review. Do not equate the two
forms of baseline evidence.

## Reproduction and PR acceptance

The maintained input is
`Src/ILGPUC.Tests/TestPrograms/BasicLoop/RuntimeFoldStorage.cs`.
The opt-in `KnownIssues/CpuRuntimeFoldFollowupTests.cs` asserts the intended
passing behavior; enabling it currently fails, rather than accepting bad output.
Leave it opt-in while the CPU repair is pending. Build the test project normally
with GeneratePackageOnBuild=false and IsPackable=false, then:

```powershell
$env:ILGPU_RUN_CPU_FOLD_FOLLOWUPS='1'
dotnet test Src/ILGPUC.Tests/ILGPUC.Tests.csproj -c Debug --no-build --no-restore --blame-hang-timeout 360s --filter 'FullyQualifiedName~CpuRuntimeFoldFollowupTests' -p:GeneratePackageOnBuild=false -p:IsPackable=false
Remove-Item Env:ILGPU_RUN_CPU_FOLD_FOLLOWUPS
dotnet test Src/ILGPUC.Tests/ILGPUC.Tests.csproj -c Debug --no-build --no-restore --blame-hang-timeout 360s --filter 'FullyQualifiedName~CPU_BasicLoopExecutionTests.LoopWithBreak_ProducesCorrectOutput' -p:GeneratePackageOnBuild=false -p:IsPackable=false
```

Use an isolated checkout for each PR plus its declared dependencies. Record the
exact PR head, dependency commits, compiler hash, raw TRX and emitted failing C#.
Re-run O0/O1/O2, per-lane divergence, zero-trip, break/continue and nested-selection
controls before declaring any item resolved. Preserve the existing GPU CAS,
publication and runtime-fold qualification. A matching description is a candidate,
not a demonstrated fix; do not merge a broad stack solely on its title.

## Open PR review — 21 December 2026

Reviewed the live list of 169 open upstream PRs and the descriptions/file patches
of the candidates below. Heads are time-specific; recheck them before testing.
No candidate has been executed against these exact CPU reproducers yet.

| PR | Recorded head | Relationship / next action |
| --- | --- | --- |
| [1819: compiler correctness hardening](https://github.com/m4rs-mt/ILGPU/pull/1819) | d4df35fb47d61bec652e400453f2fac6927f1733 | Highest-priority candidate for CPU-001/002: CPU operand typing, nested merge selection boundaries, vectorization classification/cache and buffer changes. Patch comments explicitly discuss nested selections colliding with outer selections. Test the exact repro; coverage is unconfirmed. Also review its control-flow changes for CPU-003. |
| [1739: CPU backend fixes](https://github.com/m4rs-mt/ILGPU/pull/1739) | 89bc9c3ac84c0e1cf009b03123d7a6f09d5ba375 | Candidate for CPU-003: snapshots branch/switch conditions before successor phi writes in scheduled CPU emission. It depends on 1738 and the earlier CPU scheduling stack; the local old masked emitter may differ. Do not assume direct applicability. |
| [1815: CPU test compile and test infrastructure](https://github.com/m4rs-mt/ILGPU/pull/1815) | 5536ec83c9d8f1a98e7b6eeadd4a27cb8d718256 | Useful coverage follow-up: compiles generated CPU classes/launchers and adds O0 checks. Not itself proof that these vectorization/runtime errors are fixed. |
| [1810: loop helpers and pointer selects](https://github.com/m4rs-mt/ILGPU/pull/1810) | 7fa923f994198156047df27f3466cff05b12518c | Related loop/pointer coverage; no exact match established. |
| [1808: out-parameter loops and unchecked CPU kernels](https://github.com/m4rs-mt/ILGPU/pull/1808) | 33b62223755a54dc0b481b458220e868f3de6e0b | Related CPU arithmetic/loop work, but its unchecked context and array lifetime changes do not demonstrate fixes for these three findings. |

Local raw investigation (not shipped via Git): sibling Maths
`WorkTracking/Work-CK/runtime-fold-tests-a1/`, including cpu-diagnostic.log,
baseline-cpu-break.trx, execution-final.trx, open-prs.json and pr-*-files.json.
The CK outline links these retained findings. No external issue/comment was sent.
