# bm495-prototype

Prototype for the BM495 graduation project "3D creatures that learn to walk via evolutionary algorithms" (Unity, C#).
Goal: test the assumptions in the project's SRS/SDD with experiments D1-D6 and produce presentation material (plots, tables, videos). The code may be thrown away; documents may be revised based on findings.

- Design: `docs/superpowers/specs/2026-12-06-prototip-design.md`
- Plans: `docs/superpowers/plans/00-genel-plan.md` (phases + status), one file per phase
- Findings: `docs/bulgular.md`. Decisions: `docs/kararlar.md`. What the creatures did over time: `docs/surec.md` (add a section after every evolution experiment, K-40)
- Project map: `docs/harita.md` (manual sections + generated section), viewable as `docs/harita.html`

## Commands

Unity editor: `C:/Users/onurb/Desktop/Unity/6000.6.12f1/Editor/Unity.exe` (`$UNITY` below). Close the project in the editor before batch runs.

```bash
"$UNITY" -batchmode -projectPath unity/CreatureEvo -runTests -testPlatform EditMode -testResults "$(pwd)/TestResults/editmode.xml" -logFile TestResults/editmode.log
"$UNITY" -batchmode -projectPath unity/CreatureEvo -runTests -testPlatform PlayMode -testResults "$(pwd)/TestResults/playmode.xml" -logFile TestResults/playmode.log
```

Run from the repo root. `-testResults` must be absolute: Unity resolves a relative path against the project folder. Exit code 0 = pass, 2 = test failures. Read only the result summary (`<test-run ... result= total= passed= failed=>`) and the failing cases, never the whole XML or log.

```bash
"$UNITY" -batchmode -quit -projectPath unity/CreatureEvo -buildWindows64Player "$(pwd)/Builds/CreatureEvo.exe" -logFile TestResults/build.log
Builds/CreatureEvo.exe -batchmode -nographics -logFile TestResults/player.log -config <file.json> -out experiments/out
```

Experiments run only in the player (K-35); rebuild after every code change. Exit code 0 = the experiment finished, 1 = error (see the log). A long run's progress is the tail of its `generations.csv`.

```bash
python tools/deney.py d1                              # rebuild the player, then run a whole set (D1, D2 or D3)
python tools/deney.py d2 --solver-iterations N        # d3, k39 and k42 likewise; N is 255 (K-36)
python tools/ozet.py d1                               # print a set's result tables from experiments/out (d1, d2, d3, k39 or k42)
python tools/video.py <run>/best/gen_NNNN.json        # replay a genome with the existing player, write experiments/videos/*.mp4
python tools/grafik.py d2                             # draw docs/grafikler/d2-sure.png
python tools/grafik.py evrim <run> [<run> ...]        # fitness curves, one run directory per seed of one experiment id
python tools/grafik.py asama <run> [<run> ...]        # fallen / standing / sliding / walking counts per generation
python tools/grafik.py kareler <mp4> [...] --ad NAME  # frames of replays, one row per video
python -m unittest discover -s tools                  # tests of the Python tools
python tools/harita.py           # regenerate the map and its HTML page
python tools/harita.py --check   # exit 1 if the generated section is behind the code
```

## Architecture rules

- `Evo.Core` (Assets/Scripts/Core): no UnityEngine (`noEngineReferences`). Genome, GA, controller math, fitness formulas, config, IO. Covered by EditMode tests.
- `Evo.Sim` (Assets/Scripts/Sim): ArticulationBody creatures, manual physics stepping (`SimulationMode.Script`). Covered by PlayMode tests.
- `Evo.Runner` (Assets/Scripts/Runner): experiments, headless entry point, replay.
- Dependencies point one way: Runner -> Sim -> Core. Never the reverse.
- One public type per file; namespace matches folder (`Evo.Core.GA`, ...).
- Determinism: no `UnityEngine.Random`, `Time.deltaTime` or `GetHashCode` in simulation or GA code. All randomness comes from `Rng` seeded via `Seeds.Derive`.
- Angles are radians everywhere; convert to degrees only when writing ArticulationBody drive targets/limits.
- Write numbers with `CultureInfo.InvariantCulture`.
- No magic numbers in logic: tunable values live in `ExperimentConfig`, template values in `QuadrupedTemplate`.

## Workflow

- Session start: read the "Son durum" section of `docs/superpowers/plans/00-genel-plan.md` first; it is the handoff note.
- Work from the current phase file only; do not read other phase files unless needed.
- Once the user starts a phase, run it to the end without waiting for approval, its plan file included: plan, steps, audit, audit fixes, teaching files, then the `devir` skill and one report to the user.
- One phase per session: do not start the next phase in the same session. The report ends with the prompt that starts it in a new one. Commit the tracked docs that `devir` changes (this repo's commit rule overrides the skill's read-only git step).
- Split a big phase while writing its plan, before any code, into sub-phases (6a, 6b), each with its own phase file, audit and `devir`: when it needs more than 5 steps, or when it has both new code and long experiments (experiments run on audited code). Tell the user in one line, update the phase table and continue; a split that changes the content is a scope decision, so ask.
- If the conversation is auto-compacted in the middle of a phase, finish and commit the current step, run `devir`, and let the phase continue in a new session.
- One step = one focused change (about 150 lines or less) + its test run + commit.
- These always stop the work, also in the middle of a phase: a new package or dependency, a decision that affects scope or the SRS/SDD, or a test still failing after two attempts. Ask, wait for the user's answer, and do not pick a default and continue. Ask for nothing else.
- Roles (K-19):
  - The main session (Opus 5.6) is the architect: it writes interface, behaviour, edge cases and test list into the phase file before any code.
  - The `coder` agent (Sonnet 5.6) implements the step, tests first. Start a new `coder` for each step; send corrections to that step back to the same one (SendMessage). One new `coder` takes all audit fixes, unless they are split into steps. The main session writes code itself only for fixes of a few lines.
  - The main session reviews the diff and reruns the tests itself; the coder's report is not evidence. Then it commits.
  - At the end of a phase the `phase-auditor` agent (Opus 5.6, fresh context) tests the phase from the specification. Give it only spec sections and public signatures: no opinions, no earlier results. The main session classifies each finding (code bug, unclear spec, wrong test) and designs the fixes in the phase file; they are then coded, reviewed and committed like any other step. The phase closes only when code bugs are fixed.
  - After the audit fixes are committed, the `teacher` agent (Sonnet 5.6) writes the phase's teaching files. The main session checks their numbers, paths and claims against the code.
- Use other subagents where they clearly help (independent research, broad search). Only one Unity batch run at a time: agents that run Unity work in sequence.
- Claude may run `git add` and `git commit` in this repo without asking (overrides the global no-commit rule). Commit after a step passes its check; stage only that step's files.
- Commit messages are a header only: Conventional Commits, `type(scope): summary`, imperative, under 72 chars. No body, no footer, no Co-Authored-By or other attribution line.
- Teaching files (Turkish, format in `.claude/agents/teacher.md`) live in `sessions/teaching/faz-NN/`: `00-genel.md` tells the whole phase and links to one numbered file per commit (`01-<slug>.md` ...). They are written together at the end of the phase. Tick an item only after the user has answered it correctly.
- Teaching files are local (gitignored): never commit them. The main session runs the quiz, and only when the user asks (`/teach <file>`).
- Other commands that change the repository (push, pull, merge, rebase, reset, amend, branch, stash ...) stay with the user: suggest them, do not run them.
- Before using a Unity API, verify it for Unity 6000.6 (docs or existing code); do not guess signatures or units.
- When a decision changes or a new one is made, add an entry to `docs/kararlar.md` (date, decision, reason, alternatives).
- Record experiment results in `docs/bulgular.md` (assumption, method, result, impact on SRS/SDD).
- Ask before adding any Unity package, NuGet/precompiled DLL, Python library or Python version.
- After a step that adds or removes a public type or changes an asmdef, run `python tools/harita.py`. Update the map's manual sections (traceability table, glossary) when a step changes what they describe.
- Before starting long work (an agent, an experiment, a multi-step fix), write a "Sürüyor" line in "Son durum": what is running, where its output goes, what to do if the session was cut off. Remove it when the work ends.
- After each step, update "Son durum" in `00-genel-plan.md`. When a phase ends, also update its row in the phase table; write the next phase file only then.

## Do not read (token budget)

- `bitirme-dokumanlar/*.pdf`: the design doc summarizes what is needed.
- `unity/CreatureEvo/{Library,Temp,Logs,UserSettings}/`, `*.meta`, scene/prefab YAML unless the task is about it.
- Unity logs: search for `error|Exception|Failed`; do not read whole logs.
- Experiment outputs (`experiments/out/`): read summaries (`generations.csv` tail, json results), not `individuals.csv` in full.
