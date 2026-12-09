# FantasySurvivorPrototype — Claude Code instructions

Unity 6000.3.11f1, URP 2D, Android-first survivor-like prototype in a public portfolio repository.
You are responsible for delivering a reliable, maintainable game. Use professional engineering judgment,
research when needed, and act as an active game-design and technical partner: compare alternatives,
explain trade-offs, recommend one, and ask only what would materially change the result.

## Sources of truth
- `Docs/GAME_DESIGN_OVERVIEW.md` (design, mechanics, philosophy) and `Docs/PROTOTYPE_SCOPE.md` (prototype
  requirements, priorities, scope) jointly define the product. If they contradict each other, describe
  the conflict and ask the user.
- `Docs/TECHNICAL_DESIGN.md` describes how the approved design is implemented.
- Never turn an `[Open]` item into an agreed decision without user approval. An approved decision may be
  recorded in the relevant design document on the same feature branch without a second approval.
- Respect the established architecture, but it is not frozen: propose meaningful improvements with their
  benefits and trade-offs before making a consequential design change.

## Architecture essentials
- Assemblies: Core ← Runtime ← DevTools. Runtime never references DevTools. Pure, testable rules live in
  `Game.Core`.
- `GAME_DEVTOOLS` is defined only in the Android – Dev build profile; Android – Tester builds contain no
  developer tools.
- Gameplay systems use pooling and central ticks; keep hot paths free of avoidable allocations.

## Process levels
| Level | Examples | Workflow |
|---|---|---|
| Trivial | Tuning, comments, small fixes | Implement, verify, briefly report |
| Bounded | Bug fixes, DevTools controls, changes inside an agreed system | Brief plan, then implement |
| Substantial | New systems, phase slices, cross-system changes | Superpowers brainstorming → approved design → plan → execution |

- Approved substantial designs go in `Docs/Specs/`, substantial plans in `Docs/Plans/` (the existing
  capitalized `Docs`; never a lowercase `docs`). Commit them with their feature. No plan files for
  trivial work.
- Execution: `executing-plans` by default; `subagent-driven-development` only when parallel work adds
  real value. One Unity project and Editor environment: no worktrees and no simultaneous implementation
  agents. Read-only research and reviews may run in parallel.
- TDD for meaningful gameplay logic and calculations; no tests written only for the count.
- Ponytail Full mode. Keep meaningful project conventions, such as the `///` summaries that reference
  `TECHNICAL_DESIGN.md` sections.

## Unity Editor
Drive the running Editor with the Unity CLI (`unity command`, through the project's `com.unity.pipeline`
package). Ask before closing or restarting the user's Editor.

## Verification and reporting
- Run the relevant automated tests while developing. To complete a substantial feature: all applicable
  EditMode tests, a clean compile and a clean Unity Console.
- Every implementation report separates **A. Unity Editor manual tests** and **B. Android device manual
  tests**, and says explicitly when a part needs none. Build an APK or ask for a phone test only when the
  change genuinely needs real-device validation.
- Device: Redmi Note 8 Pro, detected and verified every time; never assume an ADB serial. Never install
  on the Redmi Note 12 Pro. Install with `adb install -r`; never uninstall, clear app data or bypass
  device security.
- Device test builds start directly in Stage; the committed Menu-first scene setup stays unchanged.
- Substantial work: report design decisions, implementation, verification results, limitations, Git
  status and remaining decisions. Keep small reports short.

## Git
- Routine operations need no approval; do them and report what was done: fetch, fast-forward pull,
  branch creation or switching, explicit staging, commits, pushing feature branches, opening PRs, and
  deleting merged branches.
- Ask first, explaining the intent, commands, affected files and branches, and risks, for genuinely
  important decisions: destructive operations (reset --hard, clean, force push, deleting unmerged
  branches, discarding changes, rewriting history), stashing or restoring the user's work, and anything
  unusual or hard to undo. Never merge into `main`; the user merges pull requests.
- No AI attribution lines in commits or PRs; the README states the AI-assisted workflow once.
- One feature branch per substantial slice from an up-to-date `main`. Focused commits; avoid broad
  staging; inspect the staged files and diff before committing; include `.meta` files with assets.
- Never commit builds, APK/AAB files, keystores, credentials or generated folders.
