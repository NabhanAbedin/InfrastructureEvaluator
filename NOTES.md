# Infrastructure Evaluator: Phase 1 plan

## Overview

Infrastructure Evaluator reviews a user's infrastructure and gives feedback on
security, design, and, eventually, cost. It combines its own graph analysis with
RAG and an LLM.

1. **Build a graph.** Parse an infrastructure file and turn it into an in-memory
   graph of services and how they relate.
2. **Check the graph.** Run rules that identify what may be missing or
   misconfigured. Small example files show what each rule should and shouldn't flag.
3. **Add context (later).** Something that looks wrong can be the right choice for
   reasons the file doesn't show. RAG and an LLM will use context from the user to
   explain each finding and its trade-offs.

The goal is not to find every possible error. It is to check a small set of design
choices that I can explain and defend.

### Early MVP

A graph-based tool that evaluates containerized architectures defined in a single
Docker Compose file. It uses deterministic analysis to identify security risks,
network misconfigurations, dependency risks, and reliability issues.

**Later phases:** AI-assisted recommendations, RAG, user context, Terraform, and
cost feedback.

## How I'll work

- Take one architecture from YAML to working output before starting the next.
- Pick a rule first, then write the example that breaks it.
- Break one thing at a time in each incorrect example.
- Use the reference docs to look things up, not as a checklist.
- If an unsupported feature doesn't affect the current check, report it as not
  analyzed and continue. If it would make the result wrong, stop with a clear message.
- Record shortcuts in `SIMPLIFICATIONS.md`.

## Round 1: two-tier and missing dependencies

**Rule:** every service listed in `depends_on` must be defined.

**Scope:** `services`, `image`, and the short, list-style `depends_on`.

### Step 1: Write the YAML examples

| File | Contents | Expected result |
|---|---|---|
| `Examples/Architecture/two-tier.yaml` | `app-service` depends on `app-db`; both are defined | 2 nodes, 1 edge, 0 observations |
| `Examples/Invalid/two-tier-missing-db.yaml` | Same file with `app-db` removed | 1 observation |

`Examples/Architecture/two-tier-full.yaml` is the realistic version, which later
rounds will use. Round 1 only needs the small file.

- [x] Both files are written by hand and checked with `docker compose config`.

### Step 2: Draw the graphs

List the nodes and edges for each file. Edges point from a service to what it
depends on: `app-service` → `app-db`.

Question to answer: how should the graph represent a dependency whose target
doesn't exist?

**Answer:** the builder records it in an unresolved list on the graph, as
"who asked" → "names that weren't found". It doesn't decide whether that's an
error; the rule does.

- [x] Both graphs and their expected observations are written down.

### Step 3: Design the classes

Design only what the two graphs need, and give each class one job.

| Responsibility | Folder |
|---|---|
| Hold the parsed YAML | `Parsing/` |
| Represent nodes, edges, and the graph | `Graph/` |
| Turn parsed YAML into a graph | `Graph/` |
| Check one rule | `Patterns/` |
| Represent one result | `Models/` |

`Analysis/` stays empty until Round 2 adds graph algorithms.

- [x] I can explain each class's job in one sentence.

### Step 4: Build the graph classes

Create the two-tier graph by hand in C#, without YAML. This tests the graph before
parsing is involved.

- [x] The graph in code matches the drawing (checked by `BuilderTests`, which
  fill in the parsing classes by hand).

### Step 5: Add the parser and builder

Read the YAML with YamlDotNet and build the same graph from it.

- [x] Builder written and tested.
- [ ] Parser reads the YAML into `InfraFile` and `ServiceSettings`.
- [ ] `two-tier.yaml` produces the same graph as Step 4.

### Step 6: Add the rule

Check the graph for missing dependencies. Each observation includes the rule name,
the affected service, a message, and evidence from the file.

- [x] Rule written and unit-tested with hand-built inputs.
- [ ] `two-tier.yaml` gives 0 observations (end to end, from the YAML file).
- [ ] `two-tier-missing-db.yaml` gives 1 observation (end to end).
- [ ] `Program.cs` connects parser → builder → rule and prints the observations.

Zero observations means none of my rules were broken, not that the infrastructure
is safe. The output should say so.

### Round 1 progress

**Pipeline:** YAML → `Parser` → `InfraFile` → `Builder` → `InfrastructureGraph`
→ `Rule` → `List<Observation>`. `Program.cs` calls each step; the steps don't
call each other.

**Built so far:**

| Class | Folder | Job |
|---|---|---|
| `InfraFile`, `ServiceSettings` | `Parsing/` | Hold the parsed YAML, shaped like the file. No logic. |
| `Parser` | `Parsing/` | Stub only. |
| `ServiceNode` | `Graph/` | One service, with references to the services it depends on. |
| `InfrastructureGraph` | `Graph/` | Name → node dictionary, plus the unresolved dependencies. |
| `Builder` | `Graph/` | Pass 1 creates every node; pass 2 links them or records them as unresolved. |
| `Rule` | `Patterns/` | Turns unresolved dependencies into observations with a severity. |
| `Observation`, `ObservationType`, `Severity` | `Models/` | One result: type, service, message, evidence, severity. |

**Design decisions:**

- The builder records facts and always finishes. The rule judges them.
- Two passes make the result independent of the order of services in the file.
- Observations are returned to the caller, not stored in the graph.
- One observation per missing name, not per service.
- Evidence is the YAML path, such as `services.app-service.depends_on contains 'app-db'`.
- Parsing classes mirror the YAML. Graph classes represent its meaning.
- No interfaces yet. Add an `IRule` interface in Round 2, when there is a second rule.

**Tests (7 passing):**

- `BuilderTests`: correct dependency, correct dependency added in reverse order,
  one missing dependency, two missing dependencies on one service.
- `MissingDependencyRuleTest`: one missing, none missing, three missing across two
  services.

**Still to do in Round 1:**

- [ ] Rule tests check the missing name (for example, `Assert.Contains` on the evidence).
- [ ] Parser, then end-to-end tests with the YAML files (Steps 5 and 6).
- [ ] Fill in the rule notes for missing dependency below.
- [ ] Cleanup: rename `Rule` to `MissingDependencyRule`, use PascalCase method and
  record property names, remove the duplicate `services` list, make
  `ServiceNode.Name` read-only, remove unused `using` directives.
- [ ] Optional: rule tests build the graph by hand instead of through `Builder`, and
  don't rely on dictionary order.

**Parser issues to handle in Step 5:**

- YAML keys must map to C# properties (`services`, `image`, `depends_on`).
- YamlDotNet needs a parameterless constructor and settable properties.
- `ImageName` should be nullable, since a service may use `build` instead.
- The parser should create the `InfraFile`, not receive one.

**Later, outside Round 1:** `git init`, a `.gitignore`, and a CI workflow that
builds and runs the tests.

## Future ideas

Not planned yet. Revisit when the relevant phase starts.

### Unsupported keys, reported to two consumers

The parser currently ignores Compose keys it doesn't support, without reporting
them. Later, it should produce a list of those keys as part of its result. The
same list then goes to two places:

1. **The user:** shown in the analysis output as "not analyzed", next to the
   observations, so they know what the results don't cover.
2. **Me, the developer:** collected across runs as logs or telemetry, so I can see
   which unsupported keys appear most often and decide what to support next.

The parser only produces the list. Where it's sent is a separate decision.
Possible storage for the developer logs is DynamoDB, since Postgres may need to
run all the time, but choose this when there are real users and a hosting setup.

### Graph visualization

Show the user's Compose file as a diagram of the graph the tool already builds,
with the observations drawn on it:

- **Nodes:** services, possibly styled by role (database, app, proxy).
- **Edges:** dependencies. Declared edges are solid and inferred edges are dashed,
  so an inferred edge with no declared match shows an undeclared dependency.
- **Observations:** attached to what they're about. For example, a missing
  dependency points to a red "not defined" node, and a hardcoded secret is a
  warning badge on its service.
- **Networks:** boxes around the services they contain, once networks are modeled.

**Possible first step, with no frontend:** export the graph as a Mermaid or
Graphviz DOT diagram, for example from a CLI option. GitHub renders Mermaid in
Markdown, and the export proves the graph can be serialized cleanly.

**What matters now:** keep the graph and observations free of printing and
console logic, so a visualization only needs to read them.

## Later rounds

Each round adds one capability, with a correct and an incorrect example.

| Round | Capability | Incorrect example |
|---|---|---|
| 2 | Cycle detection | Two services that depend on each other |
| 3 | Networks, using three-tier | `frontend` joins the database network |
| 4 | Ports, using reverse proxy | `api` is published directly, bypassing the gateway |

Plan the remaining architectures (event-driven, microservices, and load balanced)
after Round 4.

## Rule notes

Fill this in for every rule before writing its code.

### Missing dependency

- **What does it check?**
- **Why does it matter?**
- **When is it okay to break it?**
