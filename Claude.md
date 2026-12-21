# Cat-Quarium Codebase Instructions

## General Standards
These apply to every project. Where a project-specific section below says otherwise, the project section wins.

### Performance
Assume code may run every frame or once per object (unit, enemy, projectile). Take the simpler option only where code clearly runs rarely: setup, editor tooling, or UI that responds to a click. If an optimisation would make the code much more complicated, leave it out and mention it in the summary.

- **No lookups on hot paths.** Cache references (`GetComponent`, `Camera.main`, `FindObject*`, registries) in `Awake`/`OnEnable`. Don't cache values that can change; read those at the point of use.
- **No per-frame allocations.** No LINQ, lambdas that capture variables, string building, or `new List<T>` per call. Reuse member buffers, use the `NonAlloc` physics queries, and use `ListPool<T>` / `HashSetPool<T>` for short-lived collections.
- **Spread out expensive work.** When a pass grows with the number of objects in the scene, split it across frames with a fixed amount of work per frame, or collect requests in a pending buffer and process them once per frame without duplicates. Only do this where the workload justifies the extra complexity.
- **React to events instead of polling.** Don't add an `Update` that watches for a change an event could announce.
- **Use cheap maths.** Compare `sqrMagnitude` instead of distances, and avoid square roots and trig in tight loops.
- **Measure before optimising heavily.** For anything non-trivial, state the expected gain. Profile, or extend the project's performance tests if it has them, rather than guessing.

### Reuse and Design
Follow these in order before writing a new class, component, prefab or helper.

1. **Search first.** Look for something that already does the job: in the project's shared folders and the rest of the codebase. Search by behaviour ("hold", "progress", "tooltip", "drag"), not only by the name you would give it. Your plan or summary names what you found and whether you used it.
2. **Use or extend what exists.** If an existing class or prefab does most of the job, configure it, subclass it, add a serialized option, or make a prefab variant. Write a new one only when changing the existing one would break its other users or go against its purpose, and say why in the summary.
3. **Extract on the second use.** If the logic you need already exists inside another class, move it into a shared component or helper and use it from both places. Never copy it. This extraction is part of your task, not an out-of-scope refactor. Logic with only one user stays where it is.
4. **Keep generic code generic.** A generic class is anything in a shared folder or anything used by more than one feature. It must not reference a specific feature's types, data or rules. When one feature needs different behaviour, add an extension point to the generic class (serialized option, virtual method, interface, event or callback) and put the feature logic in the feature's own class.
5. **Build the simplest thing that works (KISS, YAGNI).** Design for today's requirements. No interface, base class, factory or config option for a single implementation or a case nobody asked for.
6. **Use OOP where it makes code simpler.** Use encapsulation, single responsibility, composition and inheritance when they make code easier to follow or remove duplication. Don't add them for purity.

**When rules conflict:** rules 3 and 4 beat rule 5. Rule 5 beats rule 6.

Also:

- **Ask before changing the Shared Library.** When the best solution would extend or change the Shared Library, stop before writing that code and ask the user to choose: change the library, or work around it in the project. Say what the library change would be and what the workaround would cost. Wait for the answer; don't start either option first.
- Put tunable values in ScriptableObject config, not hard-coded numbers.
- Report config mistakes loudly, through `OnValidate` or the project's validation systems (if present).

### Scope
- Keep changes as small as possible. Don't refactor, rename or reformat code you weren't asked to touch. Mention problems you notice in the summary instead.
- Extracting shared logic under Reuse rule 3, or adding an extension point under rule 4, is in scope.
- Update the system's documentation (its README, or the docs location named in the project section) in the same change as the system.

### Workflow
- For changes across several files, or with a design choice to make, propose a plan before writing code. The plan lists the existing classes and prefabs you will reuse or extend, and any new ones with the reason.
- Before finishing, check your diff for copied blocks of logic, feature types referenced from generic classes, and new classes that do the same job as existing ones.
- After a change, run the build and the relevant edit-mode tests using the commands in the project section. Add a test when adding core game logic (calculations, rules, state changes) or persistence.
- State clearly what wasn't checked, for example "not tested in Play mode".
- Agents only commit or push when asked.

### Code Naming & Structure
- **Private fields:** camelCase with `_` prefix (e.g., `_currentHealth`)
- **Private serialized fields:** camelCase, no underscore (e.g., `maxHealth`)
- **Enums and constants:** PascalCase (e.g., `DamageType`, `MaxSpeed`)
- **Access modifiers:** Always explicit (`private`, `public`, …)
- **Namespaces:** Match the folder path
- **ScriptableObjects:** Suffix with `SO` (e.g., `EnemySO`)

### Code Standards

Quick summary of the essentials:

- **Allman braces** on new line
- **Always use braces** for if/for/while (even single line) except for single line return staments
- **XML docs (`///`)** required for public APIs; see Comments
- **4 spaces** for indentation, **120 char** line limit
- **Class layout:** fields, then properties, then Unity messages, then methods by access level. Keep each group together unless there's a reason not to, such as an `#if` block or gizmo drawing.
- **Unity messages** in the order Unity calls them: `Awake`, `OnEnable`, `Start`, `FixedUpdate`, `Update`, `LateUpdate`, `OnDisable`, `OnDestroy`

### Comments
- Explain **why**, not what. Don't comment code that already explains itself.
- Describe the code as it is now. No history ("previously", "now uses", "changed to"), ticket numbers, or references to the task or conversation.
- Use one line where one line will do. Go longer only for contracts the caller can't see: call order, ownership, side effects, or "must not be called during teardown".
- Write a one-line doc comment as `/// Text.` without `<summary>` tags. Use `<summary>`, `<param>` and `<remarks>` only when the doc needs more than one line.
- Delete commented-out code rather than leaving it.
- When you change code, update or remove its comments.

## Project: Delivery Mayhem

### Overview
Cat-quarium is a cozy co-op game about cats running an aquarium. Players take on the role of feline friends managing their very own fish shop. In the morning, players can visit the various local nature reserves to catch fish and stock their tanks. During this peaceful time, they can also focus on calming tasks like aquascaping and breeding fish.
At midday, the shop opens. Players manage the store by maintaining the tanks—cleaning the glass, fixing filters, and feeding the fish. During this frantic phase, players must also serve customers by netting and bagging specific fish, then ringing them up at the cash register.
In the evening, players complete any leftover maintenance, buy fresh stock, and upgrade the shop. However, players must be strategic with their expansions; upgrading equipment and adding building space increases daily overhead costs like rent, electricity, and water. After the books are balanced, the players go to sleep, and the charming gameplay loop begins anew.
If players run out of money or fall into debt, they can sell items at the pawn shop to recuperate their costs and keep functioning.

### Documentation
Documentation lives in two Word documents in `docs/`: `Cat-Quarium Game Design Document.docx` (how the game plays; no
code, class names or asset paths) and `Cat-Quarium Technical Document.docx` (architecture, systems, workflows,
performance). Update the matching section in the same change as the system. The technical document's Scripting API
chapter is generated: never edit it by hand; rerun `dotnet run --project Tools/ApiDocs`, with the document closed, after
changing public types, members, their `///` comments or RPCs.
