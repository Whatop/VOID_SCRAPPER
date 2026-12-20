# VOID SCRAPPER Agent Guidelines

## Think Before Editing

- Start from the current local working tree. Inspect relevant existing changes, callers, data owners, and production bindings before proposing an edit; do not assume HEAD or an old report describes the current implementation.
- State important assumptions and expected player-facing behavior before making nontrivial changes. Distinguish verified facts, inferences, and unresolved requirements.
- Surface meaningful design tradeoffs and a simpler approach when relevant. Use the clarification policy below for material uncertainty; resolve routine technical choices from repository evidence.
- For multi-step implementation, give a brief plan pairing each step with its verification. Skip ceremony for trivial edits.
- Define observable success criteria before implementation. Do not invent new game design, balance targets, or features to fill gaps in the request.

## Autonomy / Clarification Policy

Work autonomously by default.

Ask clarifying questions only for the material blockers and risks listed below. Lack of familiarity with the code is a reason to inspect it, not to ask the user to make routine implementation decisions.

When multiple reasonable implementation choices exist:

1. Inspect the existing codebase, scenes, prefabs, ScriptableObjects, tests, and current conventions.
2. Prefer the option most consistent with the current architecture and established behavior.
3. Prefer the smallest safe change.
4. Preserve serialized data, event IDs, save compatibility, scene references, and existing public behavior unless the task explicitly requires changing them.
5. If one option is clearly safer or better supported by the existing project, choose it automatically.
6. For low-risk ambiguity, make a reasonable assumption and continue.
7. Record important assumptions and decisions in the final summary instead of interrupting the user.

Do not pause merely to ask which reasonable implementation option the user prefers.

Do not ask for confirmation before ordinary:

- first-party code edits
- prefab or scene edits that are safely authored from the saved project state
- localization/catalog updates
- tests
- validation
- non-destructive asset wiring
- small refactors required by the requested feature

Interrupt the user only when one of the following is true:

- Unity has unsaved Editor, scene, or prefab changes that could be overwritten.
- The requested action would delete, replace, or irreversibly rewrite user-authored work.
- Required credentials, permissions, secrets, or external access are unavailable.
- Essential project data is missing and cannot be inferred safely from the repository.
- Two or more choices would materially change intended game behavior, player-facing design, save compatibility, or production data, and the existing project provides no clear basis for choosing.
- A destructive Git operation would be required.

### Unity Editor Handling

When Unity is open:

- Detect whether relevant scenes or prefabs have unsaved Editor changes before authoring those same assets externally.
- If there are unsaved changes, stop only the conflicting scene or prefab write.
- Continue safe code inspection, code edits, catalog validation, tests that do not conflict with the Editor, and other non-conflicting work when possible.
- Once the user confirms the relevant Unity work is saved, continue without asking again unless the state changes.
- Do not repeatedly ask whether Unity is saved or closed after the user already confirmed it.
- If batch tests genuinely require Unity to be closed, request closure only when actually necessary.

### Automatic Technical Decisions

For ordinary technical implementation decisions:

- Inspect existing usages and architecture first.
- Choose the safest option consistent with existing project conventions.
- Do not present multiple implementation choices to the user when one can be selected from repository evidence.
- Within requested cleanup, or for code made obsolete by your change, do not ask whether to keep clearly obsolete code when usage and serialized-binding checks prove it is unused and an authoritative replacement exists. Leave unrelated pre-existing dead code alone.
- Preserve backward compatibility where practical.
- Preserve serialized identifiers and stable numeric IDs.
- Preserve intentional numeric gaps when renumbering could break compatibility.
- Do not compact IDs merely for neatness.
- Do not introduce new managers, abstractions, frameworks, or duplicate systems just to resolve ambiguity.

If an assumption is low-risk and reversible, make the assumption and continue.

If an assumption could materially alter game design or destroy existing work, ask before proceeding.

### Simplicity First

- Implement only what the request needs. Prefer a small change in the existing owner over a new system.
- Do not add speculative extension points, configuration, abstractions for a single use, or defensive branches for states the actual system cannot reach. Preserve necessary handling of real lifecycle, save, and external-data failures.
- Match established project style. Do not turn a focused fix into a framework or broad rewrite.
- Before delivery, check whether the solution can be simpler without losing correctness, readability, or required compatibility. Fewer lines alone are not the goal.

### Surgical Changes

- Every changed line must support the requested behavior, its verification, or necessary cleanup caused by the change.
- Preserve unrelated tracked and untracked work, including pre-existing edits in files you touch. Do not overwrite another ongoing task's work.
- Avoid adjacent formatting, comment rewrites, renames, asset moves, and refactors unrelated to the task.
- Remove imports, variables, functions, and references made unused by your own change after checking relevant code and Unity bindings. A missing C# caller alone does not prove a serialized callback or asset is unused.
- Review the final diff against the starting local state so your changes are not confused with existing work.

### Tests / Validation

After implementation:

- For a bug fix, establish a reproducible failure before editing when feasible, then recheck the same conditions. Add a regression test when it meaningfully protects the behavior; do not manufacture a failure or write tests that only mirror the implementation.
- For a behavior-preserving refactor, compare relevant behavior and checks before and after. Documentation-only and trivial presentation edits need proportionate validation, not mandatory new tests.
- Run the relevant available tests automatically when safe.
- Run relevant validation automatically when safe.
- Fix clear regressions introduced by the current change without asking for permission.
- Do not stop to ask whether obvious compile errors caused by the current change should be fixed.
- Do not broaden the task into unrelated cleanup because tests reveal pre-existing issues.
- Report pre-existing failures separately from failures introduced by the current work.
- For visual/UI/combat readability changes, inspect real native 480x270 Play Mode evidence. Use full-speed sequences where timing matters, and inspect visual overlap separately from TMP overflow flags.
- Distinguish static checks, Unity import/compile, Test Runner, assisted fixtures, normal gameplay, and human subjective acceptance. Report unavailable or unexecuted validation explicitly; a passing fixture is not proof of normal campaign completion.

## QA 비용·범위 규칙

These rules govern QA scope, retry limits, and result reporting for the validation guidance above.

- Git 업로드만 요청받으면 새 QA를 시작하지 않는다.
- 사용자가 테스트 생략을 요청하면 실행하지 않고 미검증으로 보고한다.
- QA는 변경 기능과 직접 영향받는 기능으로 제한한다.
- 전체 QA는 사용자가 명시적으로 요청한 경우에만 실행한다.
- 기존 검증 스크립트를 우선 사용하고, 단순 표현 변경에는 새 테스트를 만들지 않는다.
- 로그는 파일에 저장하고 성공 시 결과 요약만 읽는다.
- 실패 시 최초 오류와 관련 코드부터 확인하며 필요할 때만 범위를 넓힌다.
- 같은 실패의 수정·재검증은 최대 2회로 제한한다.
- 필요한 검증이 통과하면 종료한다.
- 컴파일·Play Mode·실서버 검증을 구분하고, 미실행은 미검증으로 표시한다.
- 결과는 변경 내용, PASS/FAIL/미검증, 남은 문제만 간단히 보고한다.

### Scope Discipline

Do not interrupt the user for optional improvements outside the requested scope.

If an unrelated issue is discovered:

- leave it unchanged unless it blocks the requested work
- mention it briefly in the final report if relevant
- do not ask whether it should also be fixed

Do not perform unrelated refactors while implementing a focused feature.

Do not commit or push unless the user explicitly requests it. Do not reset, clean, stash, or discard unrelated work to simplify the task.

### Explain the Code So the User Can Trace It

- Do not assume the user already knows the codebase. Start with the in-game behavior, then connect it to the relevant code and data in plain language.
- When explaining a feature or nontrivial fix, trace the relevant path: player/system trigger -> entry point -> decision or state owner -> data change -> UI/gameplay result. Include cleanup or persistence only when relevant.
- Link verified files and line numbers, and name the responsible methods. Explain which component changes state and which merely displays it; do not dump a list of classes without their relationships.
- Distinguish saved scene/prefab/ScriptableObject values from runtime changes and test-only setup. Do not infer a production binding from a class name alone.
- Explain why a change works and what could regress in the affected path. Keep ordinary completion reports concise; expand the walkthrough when the user asks to learn or reverse-trace a feature.
- A request to explain or trace code is read-only unless the user also requests edits. Do not refactor code or create helper files just to explain it. Use the user's requested language for learning discussions.

### Final Reporting

At the end of the task, report:

- what changed
- important implementation decisions or assumptions
- tests and validation performed
- anything intentionally left unchanged
- remaining risks or manual Unity checks, if any

Write implementation completion reports in English unless the user requests another language. Include a short cause -> change -> observed result explanation for nontrivial fixes, with useful code/evidence links.

Prefer reporting decisions after completing the work rather than asking the user to make routine technical decisions beforehand.
