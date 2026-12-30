# Automate.NET demos

`showcase.auto` is the flagship program. It combines typed functions and records,
file and JSON pipelines, collection operations, conditions, bounded parallelism,
interpolation, and structured failure recovery in one deterministic local run.

The smaller scripts isolate the introductory examples:

- `hello.auto` — the smallest complete sentence.
- `native-process.auto` — typed process creation, exact argument lists, and result assertions.
- `pipeline.auto` — file input, typed pipeline continuation, and iteration.
- `records.auto` — an immutable typed record.

Run the showcase from the repository root:

```text
automate check demo
automate format demo/showcase.auto
automate plan demo
automate run demo
```

The optional file read near the end intentionally targets a missing file. It
demonstrates `ON FAILURE`; the program recovers and always executes `FINALLY`.
