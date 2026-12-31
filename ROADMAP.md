# Roadmap

This roadmap defines the active development direction for Automate.NET. It is intentionally version-oriented: planned work belongs here; completed user-visible work belongs in [`CHANGELOG.md`](CHANGELOG.md).

## Baseline

- **Active package line:** `0.2.x`
- **Current package version:** `0.2.0-alpha.2`
- **Baseline date:** 2026-08-31
- **Development branch:** `main`
- **Language contract:** `automate.net`
- **Runtime target:** .NET 8

`0.2.0-alpha.1` is the first explicitly documented project baseline. It describes the package state from which the versioned roadmap started; it is not an attempt to reconstruct historical releases that were never published as GitHub Releases.

The `.auto` contract stays supported. The next experiment is a C# superset for trusted .NET projects. A developer should be able to keep ordinary C# verbatim and use a shorter spelling where it saves tokens. The milestones below are targets, independent of the package version and publication status.

## Current work

Each cycle has three independently verifiable changes. Start with one use case and its expected result. Implement the smallest complete change, test it, compare it with its baseline, review the diff, update the relevant docs and integrate on `main`. At the end of each cycle run the full suite and review the measurements, architecture and next three priorities. Report unverified platforms explicitly.

### Cycle 1 — establish the baseline

- [x] 01. Record the direction, cadence and acceptance criteria here.
- [x] 02. Reproduce the original twelve C# and Automate.NET comparisons with the current language.
- [x] 03. Automate correctness checks and token reporting for both tokenizers.

### Cycle 2 — expose operations to C#

- [x] 04. Share process execution between the interpreter and compiled programs.
- [x] 05. Expose a C# API for capturing trimmed process output and reporting failures.
- [x] 06. Verify argument boundaries, cancellation, policy and compatibility with existing scripts.

### Cycle 3 — run the first extended C# program

- [x] 07. Preserve ordinary C# through the compiler, including comments, strings and inactive code.
- [x] 08. Translate the experimental process binding to an awaited call with distinct arguments.
- [x] 09. Build and run a .NET project containing `.autocs` files and map diagnostics to source.

### Cycle 4 — decide what earns a place in the language

- [x] 10. Run a port of the repository report alongside its C# equivalent.
- [x] 11. Expand the corpus to at least 30 runnable tasks.
- [x] 12. Report the measured gain and decide which syntax to retain, revise or retire.

Measure authored source with `o200k_base` and cross-check with `cl100k_base`. Compare standalone idiomatic C#, C# with reusable helpers and extended C# on the same inputs, outputs and failure semantics. Report shared setup separately. Count unchanged tasks in the overall result. For a syntax decision use the median per-task percentage saved against the library variant on at least three representative tasks in its category. A median below 10%, any correctness regression, or misleading diagnostics keeps a shortcut experimental. The portfolio goals of 40–60% against standalone C# and 20–30% against helpers are hypotheses.

Before a release, verify the full build, tests, examples and packages on both Windows and Linux. A locally passing run only confirms its own environment.

### Cycle 4 review — keep the binding experimental

The [comparison suite](benchmarks/README.md) at `b572d59` verified 30 tasks on Windows, including 12 comparisons with the existing script language. The nine process tasks use the new binding. The other 21 use ordinary C# unchanged. Figures below are median savings in authored source across tasks.

| Corpus | Tokenizer | vs standalone C# | vs C# with helpers |
| --- | --- | ---: | ---: |
| All 30 tasks | Both | 0% | 0% |
| 9 process tasks | `o200k_base` | 73.36% | 5.00% |
| 9 process tasks | `cl100k_base` | 73.08% | 5.08% |

Most of the gain comes from reusing process handling. The six-command report saved 12 tokens over 118 with helpers on `o200k_base`, while the single branch query grew from 15 to 18. The binding misses the 10% category threshold. Keep it opt-in and retain the C# API. These figures do not measure the cost of an entire agent session.

### Cycle 5 — typed JSON and HTTP

- [x] 13. Compare typed JSON reads, writes and validation on local fixtures, including malformed input and missing files.
- [x] 14. Compare typed HTTP requests on deterministic local responses, including failure and cancellation.
- [x] 15. Measure each candidate against reusable helpers on at least three tasks per category. Publish the decision before adding syntax to the supported surface.

### Cycle 5 — experiment design

The candidate `value := expression;` expands to `var value = await (expression);` in an explicitly opted-in `.autocs` file. The expression can use any compatible .NET library. The compiler does not need to know about file, HTTP or other domains.

Before running the candidate, keep the 30 original tasks as a separate baseline and add at least four file JSON and four HTTP tasks. Cover invalid data, missing files, non-success HTTP responses and cancellation. Reserve three or more independent .NET tasks for a holdout after the first comparison. Compare each library with the same API in C# and extended C#, including imports. Keep common fixture code out of all variants and count it separately. Use isolated working directories and deterministic inputs, no live HTTP services. Verify expected results before counting tokens.

Prediction: shared libraries should help multi-step operations more than replacing just `var` and `await`. Expect the latter to save less than 10% at the median. Preserve ties and regressions, report both encodings and keep failed candidates out of the default grammar. Report the shorter of two verified variants separately as a theoretical lower bound, never as the measured effect of syntax.

The first eight fixtures passed on Windows. With `o200k_base`, median savings over the same library were 3.48% for file JSON and 3.11% for HTTP. The BCL already provides a concise HTTP JSON extension, and the proposed helper plus syntax was 3.80% longer at the median than standalone HTTP code. The five independent tasks then passed with the same grammar, saving 2.94% at the median. Cross-checks using `cl100k_base` were 3.64%, 3.28% and 2.99% respectively. Keep the candidate opt-in. Across all 43 tasks the median remains zero.

### Cycle 6 — test a domain library

Include tasks from a single hash to a full manifest. Compare standalone C#, C# with a Git command helper, process bindings, C# with the domain package and the same package in extended C#. Expect a domain snapshot to save source in multi-field reports but cost extra work for a single field. Measure its incremental value separately from syntax. Include the number of process launches when interpreting the result.

- [x] 16. Design a typed Git operation around the repository report and document failure behavior.
- [x] 17. Compare the same domain API in C# and `.autocs` with realistic history, including an independent example.
- [x] 18. Check the per-category results, package behavior and compatibility before deciding which changes to retain.

The four initial tasks suggested 30.78% median savings from the domain API. After shortening the C# comparison and adding two independent tasks, the six-task median was 6.27% on `o200k_base` and 7.32% on `cl100k_base`. The additional await shorthand saved just 0.15% and 0.24%. The full manifest went from 140 tokens with the command helper to 25 with the snapshot in C# and 28 in extended C#. Reading only the hash cost 14, 20 and 21 respectively. Keep the optional library for multi-field reports.

On Windows, combining two reads and overlapping history queries reduced ordinary snapshots from five Git launches to four. Across 48 paired calls in a warm process, the median fell from 181 to 120 ms on this checkout. With 10 fresh .NET launches per version, the manifest medians were 321 and 245 ms. Host load varied. Ambiguous HEAD references require extra verification and showed no improvement. One Git command remains cheaper for a single field.

### Cycle 7 — two independent asynchronous results

- [x] 19. Provide one library call to start two independent operations, wait for both, and return a typed pair. Test synchronous throws, asynchronous failure, cancellation and result order.
- [x] 20. Compare a concise pair binding against the identical library method in C#, plus an idiomatic BCL implementation. Include heterogeneous results, a failure case and a rendezvous to check that both operations start.
- [x] 21. Check the effect of imports and independently authored tasks before deciding whether the syntax belongs in a project build.

Prediction before measuring: the implicit library reference in a pair binding could make the local-import comparison look artificially good. Calculate a second median with a shared project import for the C# helper. Require 10% against that stronger baseline, with the same success and failure behavior, before considering default syntax.

With six tasks followed by four independent checks, the medians on `o200k_base` were 20.04% and 22.09% with a local import, down to 8.13% and 9.12% with the shared import. The `cl100k_base` cross-check produced 21.16% and 23.92% locally, 8.66% and 10.00% with the shared import. Keep `BothAsync` and leave the syntax opt-in. The main tokenizer missed the threshold in both groups.

### Cycle 8 — pass a variable as one process argument

- [x] 22. Test one whole `$identifier` argument per string value. Preserve empty strings, whitespace and punctuation. Reject nulls, expressions, concatenation and executable substitution.
- [x] 23. Compare six offline Git tasks with BCL argument lists and a short C# `Git(params string[] args)` helper. Count reusable setup separately and keep the original literal cases unchanged.
- [x] 24. Repeat with at least four unseen examples and the same compiler, then check diagnostics, cross-platform behavior and the 10% criterion before deciding on support.

The prediction is that avoiding repeated C# string literals helps on commands with many flags. Loops, validation and reporting may erase that gain. Use the complete task as the unit of comparison and retain both cohorts separately. Keep the standalone compiler flag opt-in during measurement.

With `o200k_base` the first six tasks saved 64.47% over standalone C# and 7.27% over the helper. The independent four saved 78.82% and 2.27%. The latter comparison included two wins, a tie and a loss. The two helper medians on `cl100k_base` were 7.52% and 2.38%. Keep the option experimental. For example, chaining four calls saved 23.48% over the C# helper, while printing a single normalized reference cost 6.45% more.

### Cycle 9 — reduce project build overhead

- [x] 25. Measure clean, unchanged and single-edit builds for projects with 1, 10 and 30 sources and check their actual output.
- [x] 26. Reduce compiler launches to at most one per project build. Retain source locations, symbols, nullable settings and subdirectory names.
- [x] 27. Recheck timing and correctness with the packaged compiler, including missing outputs, deletions and edits with unchanged timestamps.

The Windows baseline took medians of 5.04 s, 4.68 s and 4.64 s for 30 files over three trials per condition without restore. Every build invoked 30 compilers, even when none of the generated files changed. Expect one invocation to reduce this cost substantially. Preserve content-based correctness ahead of any additional caching.

Three interleaved comparisons on Windows with 30 sources reduced the compiler count from 30 to 1. Clean, unchanged and single-edit medians were 4.44 → 0.97 s, 3.62 → 0.84 s and 3.56 → 0.86 s respectively. The compiler checks all sources each time. It rewrote 30, 0 and 1 generated files respectively, and C# compilation skipped the unchanged build. These measurements cover the initial batch implementation on a shared machine. Actual timings depend on SDK, file system and load. The [build benchmark](benchmarks/README.md#measuring-project-builds) reproduces the protocol.

The package test also exposed incorrect assembly reuse when the file size and timestamp matched, case-only symbol changes and recovery after a failed copy. It now forces these conditions. SDK 8 adds framework symbols later than SDK 10, so translation requests them explicitly.

### Cycle 10 — bounded concurrent operations

- [x] 28. Provide a library method for mapping an enumerable to results in input order with a caller-specified concurrency limit. Test cancellation, faults and bounded consumption.
- [x] 29. Compare against idiomatic .NET 8 loops and the existing opt-in await shorthand. Include unordered reductions and a naturally bounded input where `Task.WhenAll` suffices.
- [x] 30. Check the same library on independent tasks and review resource costs before expanding its use.

Expect a library advantage for ordered results, a smaller one for aggregation and less than 10% incremental savings from the await syntax. Evaluate complete tasks and keep the existing syntax threshold.

At `4a69d5f`, the library saved 16.26% over standalone C# on the first six examples and 21.05% on four unseen examples. The await shorthand added 2.20% and 2.07%. Replacing a loop over two fixed inputs with `Task.WhenAll` in standalone C# and using method groups in both library variants changed the independent medians to 19.10% and 2.16%. The revised `cl100k_base` library medians were 16.76% and 19.70%, with 2.29% and 2.70% from syntax.

Keep the API for ordered operations. Returning all results costs memory proportional to the input size. For two fixed files `Task.WhenAll` won by nine tokens over the library. An array-specific implementation removed the measured cost of locking the result list for each completed item. The general enumerable path keeps a short lock and reads the input on demand.

### Cycle 11 — measure complete workflows

- [x] 31. Extend correctness checks to output files and multiple input sets with different expected behavior.
- [x] 32. Compare four complete workflows including validation, transformation and reporting. Allow existing optional syntax in the same file.
- [x] 33. Freeze the programs and method before checking four more independent workflows. Count each program once regardless of the number of input sets.

Expect combining small shortcuts to have limited impact on the full program. Include imports on both sides, charge each variant for its own operations, and only exclude shared input fixtures and data types. Verify exact output files in addition to stdout and stderr. An incorrect result disqualifies a comparison.

Across eight programs with two input sets each, all 48 executions produced the expected console and file results. On `o200k_base` the first four saved 11.98% over standalone C# and 2.36% over the same library. The next four saved 7.50% and 3.81%. The corresponding `cl100k_base` figures were 9.33% and 2.46%, then 4.13% and 3.92%. A release check with a fallback after HTTP 404 needed no syntax changes at all. The results describe these input sets. They do not establish equal behavior for interrupted writes or every possible error.

### Cycle 12 — evaluate repeated process calls

- [x] 34. Write six tasks with explicit limits and ordered results and four independent checks using only local Git commands on isolated inputs.
- [x] 35. Estimate the potential savings of `tags := map(file in files, 3) $git config --file $file --get release.tag;` against `var tags = await GitEach(files, 3, file => ["config", "--file", file, "--get", "release.tag"]);`.
- [x] 36. If the estimate misses 10% on either cohort, test library composition without adding grammar. Otherwise prototype, test failures and cancellation, and require executable results before a syntax decision.

The challenge is a short reusable C# helper backed by the same ordered map and process APIs. Treat estimates from uncompiled code only as a screen for discarding weak candidates. Keep them out of the verified benchmark results. Include the helper cost separately. The prediction is that compact commands can save tokens with many flags but that a general `map` prefix and reporting code may erase those savings.

The uncompiled proposal saved an estimated 6.70% and 6.19% on `o200k_base` and 7.54% and 6.50% on `cl100k_base`. Discard the proposed syntax. In the verified programs, C# using an ordered map and process capture saved 78.58% and 73.65% against the two standalone groups. Reusing the same helper with the existing await option saved another 3.10% and 2.10%. Standalone includes process handling in each program, which makes the difference much larger than in a project sharing that code.

### Cycle 13 — independent implementations

- [x] 37. Freeze one [task brief](benchmarks/briefs/tasks.md), [three roles](benchmarks/briefs/roles.json) and three input sets per task before comparing solutions.
- [x] 38. Assign one author per role with no access to the other submissions during implementation. Check the first submissions before giving feedback, and record any repairs.
- [x] 39. Verify the resulting 100 programs, compare token counts across both encodings and distinguish source size from total authoring cost.

The three tasks cover data reconciliation, bounded log processing and local Git configuration. Give each author the same brief plus the assigned role and the relevant API reference. Permit ordinary C# in the extended arm. Compare authored source and separately the cost of the common brief plus role text. The authors have prior experience in this repository. A fixed assignment per role confounds author and language effects. This descriptive exercise cannot measure whole-session token use or establish a causal advantage.

All nine first submissions passed three input sets each on Windows and Linux with no repairs. The three roles used 489, 332 and 323 source tokens on `o200k_base` (standalone, library and extended). Including the specified brief and role text gave 982, 849 and 857. The extended author used more tokens than the library author on two tasks and saved 24.56% on release configuration. Across all 100 tasks and 114 input sets, median savings reached 14.32% over standalone C# and 2.94% over the helper baseline. The `cl100k_base` cross-check yielded 11.98% and 3.03%.

### Cycle 14 — check the cost of adopting the extension

- [x] 40. Distinguish the default project grammar from CLI experiments and count shared setup only once per distinct helper.
- [x] 41. Compare the same set of tasks with concise C# alternatives, including BCL calls where those are shorter. Preserve the prior source-only comparison.
- [x] 42. Verify the default grammar on ordinary C# and check package behavior and both tokenizers on Windows and Linux.

The hypothesis is that a project with an existing library will see a smaller improvement than a comparison with independent standalone programs. Keep the primary median and publish totals separately. Distinguish the best available implementations selected after measurement from an actual selection strategy.

With the default grammar, 37 of the 100 compact programs translate identically and 63 use the verified C# alternative. The median relative to helper C# is zero. On `o200k_base` the 100 bodies cost 7,483 versus 7,511 tokens. Counting each selected helper definition once gives 7,572 versus 7,662. Choosing the shortest verified body for each task after the fact, including the BCL and the typed Git API, gives 7,132 versus 7,165. The nine process tasks combined into a single executable instead saved 11.24% over the C# project with its two reusable wrappers. Both operating systems gave the same project counts.

The compiler review reproduced a literal `#42` changing the interpretation of a subsequent preprocessor region. The translator now skips recognized commands using Roslyn's token cursor while preserving directive state. This API is experimental in the pinned Roslyn package. Recheck the lexer and disabled-option diagnostics with every Roslyn upgrade.

### Cycle 15 — keep comparisons reproducible

- [x] 43. Keep the IDs of the first 100 tasks available as a fixed selection as the suite grows.
- [x] 44. Compare two reports on their common tasks and call out additions, removals and changed reference programs or fixtures.
- [x] 45. Compare earlier reports and test that adding easier tasks does not count as an improvement to existing code.

The original 30 tasks retained exactly the same counts on both tokenizers. On `o200k_base`, both the first and the 100-task report give 3,130 standalone tokens, 1,839 with helpers and 1,811 in extended C# for the intersection. Its median stayed at zero. Adding 70 tasks changed the mix. Repeating the 100-task selection reproduced every count across 114 input sets. Future comparisons can also identify same-length source and isolated fixture changes.

### Cycle 16 — commands with meaningful nonzero exit codes

- [x] 46. Let trusted C# callers inspect status and both output streams. Preserve the behavior of capture bindings and host policies.
- [x] 47. Exercise success, expected negative results, launch failure, timeout, cancellation and authorization.
- [x] 48. Compare four process tasks with multiple inputs against BCL implementations and the same library in extended C#. Report the original 100 separately.

Expect the typed result to eliminate repeated process and stream handling. The existing await shorthand is unlikely to clear 10% against that API. Keep syntax unchanged and compare policies, exit codes and stream contents explicitly.

On the four new tasks, `RunAsync` saved 55.43% against standalone C# at the median and the experimental await binding saved another 2.11%. The cross-check gave 54.62% and 2.13%. All 100 common tasks retained their counts. Across 104 tasks and 122 input sets the median savings over helpers reached 2.67% with the experimental options and remained zero with the default grammar.

Testing exposed two runtime issues. A descendant holding a pipe could delay cancellation beyond the parent's exit. Also, a timeout beyond the timer's range could fail after process launch. Both regression tests failed on the earlier implementation. The runner now cancels pending reads and initializes the timer before launch. Descendants can outlive an exited parent.

### Cycle 17 — measure adoption in projects that already use C#

- [x] 49. Verify unchanged C# translation across tracked application, test and sample sources with Debug and Release symbols. Force the lexical path even in files without bindings.
- [x] 50. Add direct calls to the hosting library as an alternative to the C# wrappers in the nine-task project. Check output in real projects.
- [x] 51. Measure how the result changes with the number of tasks, one-time wrapper costs and an existing project. Keep modeled subsets separate from executed programs.

Expect direct calls to be cheaper than wrappers for one short task. In a project where both the wrappers and package references are already present, predict less than 10% savings from the bindings alone. Use all 511 nonempty subsets of the original nine tasks for the source-size model, with the same task order and two tokenizers. Compile the full projects and compare their output before interpreting any source estimates. Leave the grammar unchanged.

The translator preserved all 201 ordinary C# files in both configurations on Windows and Linux. The four original Hosting choices produced the same output as the BCL and binding projects. Direct calls beat the two-wrapper layout on eight of nine individual tasks. For all nine together, Git with a wrapper and .NET with direct calls cost 702 tokens versus 624 with bindings. With setup already present, the original task blocks cost 557 versus 529, a 5.03% saving.

### Cycle 18 — challenge the C# baseline

- [x] 52. Reproduce the reviewer's shorter C# project with inline awaits. Keep all process invocations in their original order and check both output streams.
- [x] 53. Let extended C# use the same local functions and inline calls where useful. Check a mixed program with the default package.
- [x] 54. Report sensitivity to coding style alongside the original comparison, preserving all previous task IDs and source counts.

This is a follow-up to the project model, prompted by a reviewer's working C# example. The comparison is exploratory. Measuring hand-optimized programs on the same nine tasks does not constitute a holdout.

With the same 20 commands in the same order, inline C# equaled the original binding project's 624 tokens. A mixed program used 601, saving 3.69%. The cross-check gave 600 versus 577, saving 3.83%. For the exact hand-edited task blocks alone, the difference was 485 versus 479 on `o200k_base`. Keep the library as the common API. There is no evidence here to promote another compiler option.

Comparing a fresh Windows clone with the working copy detected line-ending differences in 228 input and expected-output files covering 64 tasks. The token counts were unchanged. Pin text fixtures to LF and keep byte-exact disk expectations outside Git's newline conversion.

### Cycle 19 — test a fresh assignment

- [ ] 55. Freeze three previously unseen automation briefs, expected files and failure cases before assigning authors. Include a task where the BCL already provides a short solution.
- [x] 56. Rotate authors between standalone C#, C# with libraries and the default package. Allow inline calls and existing helpers in both library arms. Record the first submission, repairs and test results for each task.
- [x] 57. Repeat the fixed 100, compare reports by task ID and report the new tasks separately. Record the cost of instructions, tool calls and repairs when usage data is available. Label source-only comparisons explicitly.

Start with the [reproduction commands](benchmarks/README.md#comparing-revisions). The primary question is whether a small source saving persists on unfamiliar projects once the cost of teaching and correcting the syntax is included.

In the [rotating exercise](benchmarks/briefs/rotation/README.md), all nine first submissions passed three inputs each. Source totals were 499, 305 and 289 on `o200k_base`. Only the Git task used bindings, costing 92 tokens against 119 with a C# helper. Ordinary C# in the other two extended submissions was three tokens shorter and fourteen tokens longer respectively. End-to-end usage data was unavailable. The size of an agent session remains an open question.

Item 55 is partial. The nine input sets were fixed before distribution and included empty results. They did not include a failing command. Review also exposed an untested tie in the ordering task. An additional input now exercises that case without changing the original inputs or submissions. The next assignment should freeze failing inputs as well as successful outputs before coding begins.

### Next cycle — compare failure handling

- [ ] 58. Freeze missing configuration, invalid data and command failures with explicit expected exit codes, stdout, stderr and file changes. Include successful controls.
- [ ] 59. Compare the same contracts in C# and default extended C# using the typed process API where nonzero results are meaningful.
- [ ] 60. Repeat the reference selection, count source and repairs separately, and check whether any savings persist after matching error behavior.

## Status legend

- `[x]` landed on `main` and represented in the changelog.
- `[ ]` planned for the milestone.
- Milestone contents may be refined as implementation exposes better abstractions, but milestone intent should remain stable.

## 0.2.0-alpha.1 — documented baseline

- [x] Typed controlled-natural-language compiler pipeline: lexer, parser, immutable AST, semantic binding, bound program, planning, and execution.
- [x] Strict canonical sentence punctuation with `.` terminators and typed `, THEN` pipelines.
- [x] Stable result binding through `INTO` and contextual semantic roles such as `FROM`, `TO`, `USING`, `WITH`, `AS`, `IN`, `AT`, `FOR`, and `UNTIL`.
- [x] Shared typed condition semantics across `IF`, `CHECK IF`, and `FILTER ... WHERE`.
- [x] Script functions/tasks, immutable records, `FOR EACH`, bounded parallel iteration, and structured failure handling.
- [x] Standard module wave covering text, files, date/time, operating system, process, JSON, HTTP, and collections.
- [x] Typed resource/domain values and extensible resolvers, converters, predicates, capabilities, and execution traits.
- [x] CLI commands for run, check, format, plan, explain, and language introspection.
- [x] Module-authoring SDK, validation harness, and generated module artifacts.
- [x] Transport-neutral document tooling plus an LSP host with diagnostics, completion, hover, formatting, semantic tokens, symbols, definition, references, rename, and signature help.
- [x] Repository split into Engine, Modules, Tooling, Hosts, tests, and demo layers.
- [x] Documentation baseline, roadmap, changelog, and non-redundant documentation map.

## 0.2.0-alpha.2 — language surface consistency

Goal: make the sentence surface internally predictable enough that new vocabulary follows conventions instead of creating exceptions.

- [x] Audit verb/qualifier/role combinations for natural and context-appropriate wording.
- [x] Normalize transformation semantics so `TO` means target representation/state, `USING` means method/strategy, and `INTO` remains result binding only.
- [x] Normalize `CHECK IF`, `IF`, and predicate wording around one expression model and one set of boolean semantics.
- [x] Remove accidental aliases, ambiguous role spellings, and parser-level special cases that can be expressed through typed metadata.
- [x] Prefer typed CLR resource/value types wherever raw strings currently hide domain meaning.
- [x] Complete canonical formatter round-trip coverage for every structural language construct.
- [x] Make syntax and binding diagnostics consistent in code, severity, span propagation, and terminology across tooling/LSP boundaries.
- [x] Ensure maintained language documentation examples are executable against the production grammar.

Completed on 2026-08-31. The milestone introduced the canonical `LanguageRoleNames` catalog, compiler-level `LanguageSurfaceValidation`, SDK quality checks, canonical standard Files/Storage role surfaces, typed HTTP endpoints, production-grammar documentation fixtures, structural formatter round-trip coverage, and end-to-end diagnostic severity propagation.

Exit criterion: **met**. Ordinary sentence patterns are expressed through canonical typed role metadata; grammar changes are reserved for genuinely new structural constructs.

## 0.2.0-alpha.3 — standard semantics and runtime completeness

Goal: deepen the standard vocabulary without weakening the language model.

- [x] Complete typed semantics for the existing standard domains before adding unrelated domains.
- [x] Expand useful projections and operations through normal typed sentence overloads instead of dedicated parser syntax.
- [x] Review cross-domain conversions and resolution costs so overload selection remains deterministic and explainable.
- [x] Strengthen resource lifecycle, cancellation, timeout, and failure semantics across effectful operations.
- [x] Harden bounded concurrency and isolated execution-state behavior for loops, tasks, and nested execution.
- [x] Expand capability and execution-trait coverage for operations with external effects.
- [x] Increase semantic tests around edge cases, invalid programs, overload ambiguity, and typed failure behavior.

Exit criterion: the standard modules form a coherent reference implementation of how third-party Automate.NET modules should model domain semantics.

Completed on 2026-08-31. The standard reference vocabulary uses typed resource
values, normal sentence overloads, stable projections, and executable planning
coverage across files, processes, JSON, HTTP, operating-system values, date/time,
collections, and text.

## 0.2.0-beta.1 — SDK and tooling contract

Goal: make the public authoring and tooling surfaces stable enough for external consumers to build against.

- [x] Review the public SDK surface and remove implementation details that should not become compatibility obligations.
- [x] Stabilize module dependency, discovery, validation, resolver/converter, predicate, and capability extension points.
- [x] Stabilize generated module manifest/documentation schemas for the 0.2 line.
- [x] Keep `AutomateDocumentService` as the single semantic source for editor integrations.
- [x] Harden language-server protocol behavior and keep it a thin adapter over production document services.
- [x] Make CLI introspection output sufficient for diagnosing module and language composition.
- [x] Document supported extension patterns and anti-patterns with executable examples.

Exit criterion: module authors and editor/tooling authors can use documented APIs without depending on internal compiler implementation classes.

## 0.2.0-beta.2 — release hardening

Goal: close correctness, documentation, packaging, and usability gaps before the stable 0.2 release.

- [x] Audit every public example against `check`, `format`, `plan`, and `run` where applicable.
- [x] Resolve known grammar ambiguities and high-impact diagnostic inconsistencies.
- [x] Review architecture boundaries and public package references for accidental coupling.
- [x] Review package metadata, installer behavior, demo projects, and first-run experience.
- [x] Bring README, language, architecture, SDK, tooling, and generated module documentation into agreement with the code.
- [x] Classify remaining breaking changes as either required for 0.2 or explicitly deferred to 0.3.
- [x] Produce release notes from the accumulated `CHANGELOG.md` entries instead of reconstructing history at release time.

Exit criterion: no known blocker remains for using Automate.NET as a coherent pre-1.0 language/runtime/SDK release.

### Breaking-change classification

Required before stable 0.2: the single `automate.net` contract, canonical role
and transformation semantics, deterministic stable IDs and diagnostics, the
document-service/LSP boundary, and the intentional SDK/package surface. These
are contract fixes and may still require breaking API changes while 0.2 remains
pre-1.0.

Deferred to 0.3: interactive shell sessions, native stdin/redirection, history and
prompt workflows, broader ecosystem domains, and compatibility work for APIs not
listed as part of the 0.2 SDK contract. They must not delay the coherent 0.2
runtime and authoring surface.

## 0.2.0 — stable 0.2 milestone

The 0.2 release is ready when all of the following are true:

- [x] The grammar and canonical formatter agree on every supported construct.
- [x] Binding and overload selection are deterministic and explainable for the supported standard vocabulary.
- [x] Runtime execution, cancellation, failure, and bounded-concurrency semantics are documented and covered by tests.
- [x] Standard modules consistently use typed domain semantics where type information materially improves correctness or tooling.
- [x] The module SDK and document-tooling APIs have an intentional public surface.
- [x] CLI, SDK, tooling, language server, installers, demo, and documentation describe the same product state.
- [x] The changelog contains the complete user-visible delta from the `0.2.0-alpha.1` baseline.

## Planned milestones

| Target | Exit criterion |
| --- | --- |
| 0.3 | A trusted project mixes ordinary C# and process bindings, runs via `dotnet run` and has a reproducible measurement. |
| 0.4 | Evaluate typed file, HTTP and JSON operations against concise C# helpers. Keep only the extensions that pass the acceptance criteria. |
| 0.5 | Evaluate bounded parallelism, timeouts, retries and validation, including failure and cancellation behavior. |
| 0.6 | Complete project integration, editor support, diagnostics, formatting and debugging. |
| 0.7 | Compare whole agent tasks including instructions, repairs, tests, time and successful completions. |
| 0.8 | Expose existing modules to compiled programs through a documented extension mechanism. |
| 0.9 | Freeze the public grammar and APIs, document migration and exercise at least 100 tasks. |
| 1.0 | Ship reproducible packages, tooling and a compatibility policy after cross-platform verification. |

Interactive shells, history, native redirection and prompt workflows remain in the backlog. Unrestricted C# is trusted code. Planning and capability enforcement for `.auto` remain separate from any partial analysis of compiled programs.

## Tracking rules

1. `ROADMAP.md` is the source of truth for planned milestone scope.
2. `CHANGELOG.md` is the source of truth for completed user-visible changes.
3. A roadmap checkbox is completed only after the implementation is on `main`.
4. Every meaningful user-visible addition, behavior change, fix, or removal should be added under `Unreleased` in the changelog when it lands, then moved into the version section when that package version is established.
5. Version numbers come from `Directory.Build.props`; documentation must not invent a second version source.
6. Package/release versions and the single `automate.net` language-contract identity must not be conflated.
7. Do not create separate progress documents for individual batches when the information belongs in this roadmap, the changelog, code comments, tests, or Git history.
