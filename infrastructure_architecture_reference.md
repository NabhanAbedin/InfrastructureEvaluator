# Docker Compose infrastructure architecture and evaluation reference

**Audience:** project owner and coding agents. **Scope:** single-file Docker Compose static analysis on a conventional single Docker Engine host. **Reference date:** December 13, 2026.

## 1. Purpose and scope

Build an infrastructure analyzer that normalizes Compose configuration into a typed graph, evaluates security, networking and declared dependencies, and reports secondary reliability and persistence risks. Architecture patterns provide context for evaluating relationships; they are not mutually exclusive classifications. A graph is useful for traversing dependencies, comparing network memberships and identifying shared resources. Attribute-only checks can remain ordinary static rules. Phase 1 uses deterministic analysis. AI explanations and RAG are future work beyond Phase 1. Any future explanation must stay grounded in the analyzer's evidence.

The six target architecture patterns are two-tier, three-tier, reverse proxy/gateway, event-driven asynchronous processing, microservices and load balancing. Exclude specialized caching, observability, database replication, multi-host orchestration, automatic remediation, cloud provisioning and performance benchmarking from the MVP. Recognizing an unfamiliar service as a generic node remains appropriate.

This document is a reference and future fixture design specification, not authorization to create files or modify the repository. No example YAML files are included.

## 2. Architecture patterns

The arrows below describe intended logical communication, not Compose `depends_on` edges. Sources: [S1–S7].

### 2.1 Two-tier architecture

**Topology:** client → API → PostgreSQL; PostgreSQL mounts its own persistent volume.

The application tier handles business logic and queries the data tier. A client can be a browser, CLI or external application; it need not be a Compose service. An API and database are enough for this project's two-tier fixture. The advantage is a simple deployment and straightforward transactions. The API and database can still become bottlenecks, and losing the sole database can disable database-backed operations.

Compose representation: `api` and `orders-db` share a data network; the API uses the database service name and its container port (5432), not a host port. Only the API has an intended host entry point in the first stage. Give the DB a named data volume, a real readiness probe, and credentials scoped to the API and database. Use the image's documented data directory and credential mechanism for its chosen version.

Evaluation: identify declared host publication on the database, absent or uncertain persistence, startup dependencies and secret grants. Do not infer that the API actually queries the database solely from sharing its network. A connection setting referencing the DB is additional evidence, not execution proof. [S1, S8–S14]

### 2.2 Three-tier architecture

**Topology:** client → presentation tier → application tier → data tier.

Separate presentation, application logic and storage. Tiers refer to architectural responsibility and deployment boundaries; three containers do not automatically form three tiers. Presentation changes can be deployed independently of database logic, but introduce network calls and more configuration.

For this fixture use a server-side frontend (or a frontend server that forwards API calls), not an unexplained browser-only SPA: browser code cannot directly resolve Compose service names. `frontend` shares `web` with `api`; `api` shares `orders-data` with `orders-db`. The frontend must not join the data network. At this stage publish the frontend and remove the API's host publication. An API path served via the frontend must have a real forwarding implementation if the fixture is declared runnable.

Evaluation: check for frontend/data co-membership, unnecessary API or database host publication, and missing expected network membership. A dual-homed API is a deliberate boundary-crossing component, not automatic IP forwarding between its networks. Segmentation does not replace authorization. [S1, S8, S9]

### 2.3 Reverse proxy and API gateway

**Topology:** client → gateway → frontend or API.

A reverse proxy receives requests on behalf of upstream servers. Routing can use paths or hostnames; the proxy can also terminate TLS and forward requests. An API gateway may additionally enforce authentication, rate limits, aggregation or policy. NGINX alone does not prove those features are enabled. Central ingress simplifies client configuration and limits direct host exposure but creates a potential bottleneck and shared failure point.

Add `gateway` using NGINX. Publish only its ingress port; remove the frontend's host publication. Define intended routes `/` to `frontend` and `/api/orders/` to `api`, on a shared `web` network. Keep the gateway off all database networks. The frontend can use relative API URLs via the gateway; if the prior server-side forwarding route remains, document why. For a runnable fixture, supply an actual NGINX configuration as a separately approved companion file or an explicitly supported embedded config; a mount path by itself does not implement routing. Validate URI rewriting, upstream ports and forwarded headers. HTTP on loopback is acceptable for a local fixture, not a claim of production TLS readiness.

Evaluation: find host-published internal services that may bypass the intended gateway; detect gateway membership on unnecessary sensitive networks; report a sole gateway as a candidate critical component. Do not assert actual routes, TLS, authentication or request filtering from the image name or mount alone. [S2, S3, S8, S9]

### 2.4 Event-driven / asynchronous architecture

**Topology:** API → broker → worker; worker → its authorized resources.

Synchronous requests wait for a response; asynchronous messages allow processing to occur independently. A producer sends a job or event, a broker routes/buffers it, and a consumer processes it. A work queue distributes tasks among competing workers; publish/subscribe can deliver copies to multiple independently bound queues. An event describes something that occurred, while a command/job asks a consumer to do something. A job queue is asynchronous but not automatically a complete event-driven business architecture.

Add `broker` (RabbitMQ) and `notification-worker`. When an order is created, the API publishes an OrderCreated event; a worker handles the notification asynchronously. The `messaging` network includes API, broker and worker; the worker does not need the orders database. Do not publish broker AMQP or its management port by default. Supply broker-specific credentials and use a named broker data volume if durable operation is intended. A runnable fixture needs actual producer/consumer code, queue/exchange/binding setup and acknowledgement behavior. If notification delivery is mocked, document it explicitly.

Benefits: loose temporal coupling, buffering bursts and independent consumer scaling. Costs: duplicates, eventual consistency, queue backlog, ordering constraints, more failure modes. Acknowledge only after successful processing; publisher confirms are distinct from consumer acknowledgements. Durable queues and persistent messages are not a complete guarantee against loss; retransmission can duplicate messages, so consumers should be idempotent. The API writing to the database and publishing an event is a dual-write problem; an outbox is a possible later improvement, not a feature to claim from YAML.

Evaluation: broker publication, shared network memberships, declared readiness dependencies and persistence. Broker existence does not establish queue durability, event routes, consumer acknowledgements, retry policies, dead-letter queues or delivery guarantees. [S4, S5, S6]

### 2.5 Microservices architecture

**Topology:** gateway → orders API and inventory API; each API owns its data; messages can coordinate work.

Microservices divide a system along business capabilities with independently deployable interfaces. Separate containers alone do not establish microservices. Data ownership means another service should interact through an API or event contract rather than directly manipulating private tables. A separate physical database per service is a useful fixture choice, not a universal requirement.

Evolve the existing order application by extracting inventory into `inventory-api` and `inventory-db`. Keep the original `api` identity for the orders capability. Add `inventory-data` accessible only to inventory API and DB. Add a gateway route `/api/inventory/`; connect inventory API to `messaging` for an intended order-created consumer if useful. Preserve the orders data network, worker and gateway. If an inventory reservation is asynchronous, represent an order as pending until confirmation rather than pretending the services share a transaction. Runtime implementations must document contract, idempotency and compensation behavior as applicable.

Benefits: ownership boundaries, independent deployment and scaling. Costs: latency, distributed transactions, operational overhead, versioning and partial failures. Avoid introducing services solely to increase node count.

Evaluation: detect shared database access opportunities, secret grants crossing ownership boundaries, common broker dependencies, long declared dependency chains and unneeded public ports. Domain independence and API semantics require explicit architectural intent or application evidence. [S7, S4]

### 2.6 Load balancing and horizontal scaling

**Topology:** gateway → interchangeable replicas of the orders API → shared orders DB.

A reverse proxy selects an upstream replica. Round robin, least connections and hashing are common approaches; choice depends on request characteristics and session requirements. Horizontal scaling adds instances rather than increasing resources of one instance. It can improve capacity and tolerate some process/container failures if traffic is routed around failures. It does not remove shared database, broker, gateway or host failure domains.

Keep the existing `api` service and declare two replicas using a supported Compose scaling setting, e.g. `scale` or consistent `deploy.replicas`, verified against the installed CLI. Never specify fixed `container_name` or identical fixed host ports on scaled replicas. Only gateway publishes a fixed ingress port. Internal service discovery and actual proxy upstream resolution must support all replicas and container replacement; do not assume DNS alone performs robust HTTP load balancing. For a runnable NGINX fixture, choose and verify a version-compatible upstream/DNS re-resolution approach; alternatively document explicit distinct upstream instances as a separate design, not the default service identity model. Keep session state out of individual replicas or explicitly account for it; do not add caching as a new scope requirement.

Evaluation: declared replica count, fixed-name or port conflicts, shared writable state, single upstream components and gateway reachability. CLI scale overrides and observed traffic distribution are not known from one YAML file. Do not claim high availability on a single host. [S3, S15, S16]

## 3. Infrastructure fundamentals

### 3.1 Docker networking and isolation

A bridge network is a communication domain for containers. Compose normally supplies a project-scoped default network for services without explicit memberships. Named networks let authors partition services; a service may join multiple networks. Containers sharing a normal bridge network have potential direct connectivity, subject to listening interfaces, network policies and runtime conditions. No shared network is not proof of zero communication through published ports, external routes or intermediaries.

`internal: true` restricts external connectivity for that network; members can communicate with each other. A service attached to another network may have external connectivity through it. `external: true` means a pre-existing resource managed outside the Compose project; it is not a synonym for Internet-facing. Host networking and shared network namespaces require distinct treatment rather than normal bridge assumptions.

Model service-to-network membership with alias/IP metadata; materialize the implicit default network when the supplied configuration supports that inference. If a service declares an unsupported or deferred `network_mode`, report its YAML path, mark the service's network membership as unresolved, and withhold reachability conclusions that depend on it. For example, treating `network_mode: none` as omitted would add a false default-network edge. Compute direct co-membership separately from dependency edges. Never use unrestricted transitive graph reachability through services as proof of packet forwarding. Flag unexpected membership relative to documented intent, not simply a high degree or a default network. [S8, S9]

### 3.2 Port publishing and ingress

A container port is where the process listens; publishing maps a host address/port to a container target. In ordinary bridge/NAT mode, `8080:80` commonly binds on all host interfaces, while `127.0.0.1:8080:80` limits intended access to the host (check engine version and routing mode). `expose` documents internal ports without publishing them to the host; it is neither a firewall nor a prerequisite for peers reaching a listening port. TCP and UDP are distinct.

Preserve host IP, published port/range, target, protocol and whether assignment is dynamic; handle short and long forms. Distinguish a declared host binding from proven public Internet accessibility, which depends on firewall, host and infrastructure. Detect overlapping fixed bindings with compatible protocols and overlapping host address scopes; do not claim a dynamic host port necessarily conflicts. Host networking may expose listeners without any `ports` entry. [S9, S10]

### 3.3 Service discovery

Compose DNS lets peers on a shared network resolve service names and network-scoped aliases. Container IPs can change on recreation; consumers should reconnect and resolve names instead of relying on fixed IPs. Connections between services use target/container ports. `localhost` inside a typical container refers to that container, not another service or the host. Browser requests run outside this DNS domain.

Model aliases on memberships. A connection URL containing a known service name can create an inferred endpoint reference with provenance, not a confirmed dependency. An unresolved hostname might be external, not necessarily an error. Handle host/shared network modes separately; report ambiguous aliases and assumptions. [S8]

### 3.4 Dependency ordering and readiness

`depends_on` declares lifecycle ordering, not network access or guaranteed runtime business dependency. Short form waits for a dependency to start, not necessarily for it to accept requests. Long form supports `service_started`, `service_healthy` and `service_completed_successfully`; the latter is useful for successful one-shot migrations. Preserve `required` and dependency-level `restart` on the edge. An omitted `required` defaults to `true`. With `required: false`, Compose warns when a dependency is unavailable. Keep optional edges in the declared graph and include them in structural validation. A dependency-level `restart: true` concerns explicit Compose-driven updates/restarts, not automatic runtime crash propagation.

Use directed edges dependent → prerequisite. Detect self-dependencies, cycles, long chains, and dependencies requiring health checks when no probe is known. Distinguish confirmed undefined targets from unresolved references that unsupported composition could supply. Images can provide inherited checks; absent YAML healthcheck is not conclusive. Use an optional migration service only when the workload requires it. Applications still need timeout/reconnect handling after startup. [S11, S12]

### 3.5 Health checks and restart policies

A healthcheck runs inside a container and records starting/healthy/unhealthy status. Probe the relevant readiness behavior using commands available in the selected image. `test`, `interval`, `timeout`, `retries`, `start_period` and supported `start_interval` define behavior. Distinguish `CMD` from `CMD-SHELL`, and inherited probes from explicit disabling. A process running is not necessarily ready; a passing probe is not proof of complete functionality. PostgreSQL's `pg_isready` is useful for accepting connections, not proof that migrations succeeded.

Service-level restart policies include `no`, `on-failure` (optionally capped), `always`, and `unless-stopped`. They respond to container exits according to policy; unhealthy status alone does not automatically restart a normal standalone Compose container. A one-shot migration should not be restarted indefinitely. Missing restart policies and health checks are contextual findings, not universal defects. Preserve both service-level and deploy-level settings separately; document supported execution mode. [S11–S13]

### 3.6 Secrets and container permissions

Least privilege means granting only the networks, credentials, files and capabilities a workload needs. Compose secrets are explicitly granted per service, usually mounted under `/run/secrets/`. Local file-backed secrets require host protection; they are not equivalent to an encrypted managed vault. The application/image must actually read the file, e.g. a documented `_FILE` setting; Compose does not automatically translate secrets into application credentials. Environment substitution is not a secret store, and interpolated values can appear in rendered configuration.

Prefer non-root where the selected image supports it; avoid blanket `privileged`, unnecessary `cap_add`, sensitive host mounts and Docker socket access. Consider `cap_drop`, `security_opt` (e.g. no-new-privileges) and `read_only` with explicitly necessary writable paths. Do not add hardening blindly to images requiring initialization privileges. A read-only Docker socket mount is not a safe API permission boundary.

Model secret grants and mount targets, never secret contents. Redact sensitive values in diagnostics, findings, logs, and any future AI payloads. Missing `user` does not prove root because an image can specify its own user. Detect literal credential-like configuration heuristically, avoiding false positives for placeholders or file paths. Do not commit actual secrets, including in intentionally flawed examples. [S12, S14, S17]

### 3.7 Persistent storage

The container writable layer survives some restarts but is lost when the container is removed/recreated. Named volumes have an independent lifecycle; bind mounts reference host files/directories; tmpfs is ephemeral. A named volume is not inherently a backup, replicated storage or proof the application writes to it. Mount at the data directory documented for the exact image version. Ordinary `compose down` preserves named volumes unless explicitly removed (e.g. `down -v`); external resources have separate lifecycle rules.

Model named volumes as nodes and mount target, read-only flag, type and source on service mount edges. Treat anonymous volumes, bind mounts and tmpfs distinctly. Detect two independent database instances sharing a writable data directory as a high-risk candidate, not all shared mounts as defects. Verify persistence against known stateful service data paths and disclose image metadata uncertainty. Never run destructive volume cleanup against user data. [S12, S18, S19]

### 3.8 Redundancy and failure propagation

Redundancy provides alternate instances or paths; fault tolerance also requires routing, recovery and isolation. A single gateway, database or broker can be a critical dependency even when APIs have replicas. All containers on a single Docker host share a host failure domain. Startup dependency chains reveal deployment sensitivity, but runtime failure impact requires actual dependency and fallback semantics. An asynchronous queue may buffer work during a worker outage, but it cannot remove all broker failures or ensure unlimited backlog capacity.

Use reverse traversal of declared dependency edges to list potential startup impact. Flag paths consisting entirely of required edges as potential startup blockers. Distinguish dependents reachable only through paths that contain an optional edge. Treat unresolved paths as uncertain. Use separately evidenced runtime relationships for candidate operational blast radius. Do not count every reachable node as guaranteed failed. Examine fan-in, shared volumes and secret/network membership separately. A graph articulation point can help investigate a modeled request path, but a network membership node is not automatically an independent physical failure domain. Report replica declarations as desired state, not actual healthy instances. [S16, S20]

## 4. Agent instructions: cumulative examples, not disconnected demos

**Mandatory:** all architecture examples must represent successive versions of the same order-management application. Do not switch domains, replace PostgreSQL with unrelated engines, rename existing services gratuitously, or introduce unrelated technologies just to demonstrate syntax. Each stage must retain earlier capabilities unless a documented architectural change replaces their mechanism. A configuration improvement may remove an old host binding intentionally. Each stage is a standalone complete Compose YAML, not an override requiring previous files, so the single-file parser can analyze it independently.

The order-management scenario, naming and stage sequencing below are proposed implementation conventions, not existing repository facts. Inspect existing repository conventions before future creation. If conflicting names exist, adapt consistently and record the mapping.

| Stage / suggested directory | Change from previous stage | Expected services and learning goal |
| --- | --- | --- |
| 01-two-tier | Initial API + DB | api, orders-db; host API, persistent data, readiness |
| 02-three-tier | Add frontend; move ingress to frontend; segment web/data | prior services + frontend; frontend cannot directly reach DB on bridge network |
| 03-reverse-proxy | Add gateway; remove frontend host binding | prior services + gateway; only gateway publishes; intended routes documented |
| 04-event-driven | Add broker and notification worker | prior services + broker, notification-worker; messaging network and private broker |
| 05-microservices | Extract inventory capability | prior services + inventory-api, inventory-db; independent data ownership |
| 06-load-balanced | Scale orders API to two replicas | same service identities; gateway distributes to interchangeable instances if implemented |

### 4.1 Stable topology contract

- `orders-data`: api, orders-db at every stage; mark internal where compatible with intended local operation.
- `web`: frontend and api from stage 02; gateway joins from stage 03; inventory-api joins from stage 05. Frontend never joins a data network.
- `messaging`: api, broker, notification-worker from stage 04; inventory-api may join stage 05 when its intended subscription is documented. Broker and worker do not join web or orders-data by default.
- `inventory-data`: inventory-api and inventory-db only, starting stage 05.
- `orders-data-volume`, `broker-data-volume`, `inventory-data-volume`: separate named resources introduced with their owners; no independent database instances share a data directory.
- Suggested local host entry point: loopback port 8080, mapped to the current public-facing component's actual listening port. Database/broker ports remain internal. Do not confuse a network name with a public binding.
- Stable data services: PostgreSQL and RabbitMQ; pick explicit compatible image tags when creating fixtures, verify the documented paths and health commands, and record versions. Application ports, build contexts and secret files must correspond to actual assets if runnable.

### 4.2 Fixture modes and deliverables for future work

Choose one mode explicitly for each fixture family:

- **Static analysis fixture:** valid Compose structure, intended service roles documented; can refer to clearly identified synthetic app images/builds or ancillary paths. No claim that `up` works. Do not fabricate successful runtime tests.
- **Runnable demonstration:** all images/build contexts, config files, credentials setup and application behavior exist; real endpoints and message handlers implement the intended topology. Companion files require separate user authorization; do not silently expand a YAML-only task into application development.

Prefer static fixtures first because Phase 1 concerns parsing and graph representation. Use one baseline file per stage, with a separate small intent/expected-results manifest if the repository allows it. The manifest is a testing oracle, not hidden input to the single-file analyzer. Record stage ID, inherited capabilities, deliberate changes, intended flow, expected node/edge counts, expected findings, limitations and validation commands. Keep syntax coverage in the syntax fixture directory, not by forcing every feature into every architecture.

### 4.3 Future negative variants

Create variants only after baselines are stable and the user asks. Change one fault at a time so regression results are attributable. Suggested mutations: stage 01 DB host publication or incorrect storage target; stage 02 frontend added to orders-data; stage 03 API host binding (potential bypass); stage 04 broker host publication; stage 05 inventory API added to orders-data or granted orders credentials; stage 06 fixed container name on a scaled service or conflicting fixed host port. Dependency cycles and dangling references may be invalid Compose and belong in a distinct invalid-fixture suite. Use fake credentials only.

### 4.4 Acceptance checks for future agents

1. Validate reviewed, trusted fixtures and their references using the repository's supported Compose version. Record `docker compose version` and `docker compose -f <path> config --quiet` and supply harmless fixture values for required substitutions. Quiet mode suppresses normal output, but configuration loading can still read host files and resolve external references. For submitted input, parse only the supplied YAML with YamlDotNet. Leave external files, remote references, and host environment values unresolved and report the affected YAML paths. Redact sensitive values from diagnostics, findings, and logs. [S21, S22]
2. Confirm stage delta against its predecessor, including deliberate removals, consistent identities and network memberships. Verify all referenced resources are declared or explicitly external; validate paths if runnable.
3. Test normalized graph snapshots against the current implementation phase. Phase 1A assertions cover supported typed nodes, membership and mount edges, and dependency direction, conditions, and options. Add published port assertions in Phase 1B and replica assertions once replica parsing is supported. Check that supported defaults and shorthand normalize consistently.
4. Validate expected findings and non-findings once their evidence is supported. For example stage 02 frontend lacks direct shared-network adjacency to orders-db; stage 03 gateway is sole declared host ingress; stage 05 databases have distinct data networks and volumes; stage 06 still has one orders DB and gateway.
5. For separately authorized, trusted runnable fixtures, test actual HTTP routing, service DNS, readiness, event delivery, persistence across controlled recreation and replica behavior. Use isolated project names and disposable test volumes. Never equate syntax validation with runtime success.
6. Report commands actually run, results, limitations and untested assumptions. Do not weaken parser validation to accommodate incorrect examples. Do not create fixtures as part of reading this reference.

## 5. Analysis model and evidence boundaries

| Evidence | Representation | What is safe to claim |
| --- | --- | --- |
| Service key, image/build, healthcheck, restart, ports, scale | Service node attributes | Declared configuration, not observed state |
| Network, volume, secret, config definitions | Typed resource nodes | Declared resources and metadata |
| networks | CONNECTED_TO edge | Network membership and potential direct adjacency under supported assumptions |
| depends_on | DEPENDS_ON edge | Declared lifecycle prerequisite |
| volume mounts | MOUNTS edge | Declared access path, type and mode |
| secrets/configs | USES_SECRET / USES_CONFIG edge | Declared grants, not actual access |
| image names, endpoint strings | Role hints / inferred references | Candidate role or connection, with evidence |
| application/proxy config or runtime traces not supplied | Unknown | Do not fabricate behavior |

Use separate confidence classes: **declared fact**, **derived fact under documented assumptions**, **inferred risk**, **unknown**. Architecture labels may have several simultaneous candidates. `depends_on` must never be silently relabeled as traffic; shared-network edges are not proof of a request. Keep findings traceable to service keys and YAML paths. Include severity, confidence, evidence, rationale, remediation and limitations. Severity depends on context, not just pattern presence.

### 5.1 Initial rule backlog (proposed, not implemented)

The six architecture stages describe fixture progression. Use the [Compose syntax reference](docker-compose-syntax-reference.md#implementation-priorities) for implementation priorities. Run a rule when its required evidence is supported.

| Implementation phase | Evidence and example checks |
| --- | --- |
| Phase 1A | Declared dependency structure and startup impact, network membership, and mount evidence. NET-02 also needs documented intent and resolved membership. STATE-01 needs reliable image data-path evidence. |
| Phase 1B | Port publication and overlap, environment declarations, readiness probes, service restart policies, and supported network modes. Gateway bypass also needs intended ingress policy. |
| Phase 1C | Container security attributes, resource settings, and secret or config grants. Ownership checks also need documented intent. |

Replica-dependent checks require explicit support for replica declarations. Where a rule depends on architectural intent or runtime evidence, report the evidence gap when that input is unavailable.

| Rule | Evidence and algorithm | Qualification |
| --- | --- | --- |
| NET-01 sensitive host publication | Role hint + normalized port binding | Host-exposed candidate; not necessarily Internet-exposed |
| NET-02 boundary violation | Network membership intersection + intent | Without intent, warn about potential reachability only |
| NET-03 fixed port overlap | Compare binding scope, protocol and port ranges | Runtime mode and dynamic ports matter |
| NET-04 potential gateway bypass | Gateway hint + other published app bindings | Requires intended gateway policy; not proven routing |
| DEP-01 cycle or missing target | Directed cycle detection and symbol resolution across declared edges | Distinguish required and optional edges, and confirmed undefined targets from unresolved references. Keep optional edges in structural validation. |
| DEP-02 readiness gap | Condition + known healthcheck attributes | Inherited image probe may be unknown |
| DEP-03 dependency impact | Reverse traversal and fan-in, retaining dependency requiredness | Required-only paths identify potential startup blockers. Paths that necessarily include an optional edge have conditional impact. |
| SEC-01 privileged/sensitive mounts | Attribute and mount inspection | Contextual risk; avoid leaking secrets |
| SEC-02 excessive secret grants | Grant adjacency + ownership intent | Grant alone does not prove misuse |
| SEC-03 literal credential candidate | Redacted static inspection | Heuristic; placeholders not actual secrets |
| STATE-01 uncertain persistence | Role + mount target coverage | Verify exact image data path |
| STATE-02 shared writable storage | Volume/mount fan-in | Legitimate sharing is possible |
| REL-01 candidate shared critical component | Replica count + evidenced dependency paths | No availability guarantee; single-host caveat |
| REL-02 scaling conflict | Desired replicas + fixed name/port | Distinguish declared from CLI override |
| REL-03 absent recovery configuration | Health/restart attributes | Long-running vs one-shot; inherited checks unknown |

## 6. Sources and recommended reading order

The following authoritative documentation was located during research. Azure references are used for vendor-neutral architectural concepts, not to add Azure services to the project. Docker/NGINX/RabbitMQ references govern concrete implementation behavior. Read relevant version-specific documentation when implementing. The explanations above are project-oriented synthesis, not copied tutorials.

- **S1 — [Microsoft: N-tier architecture](https://learn.microsoft.com/en-us/azure/architecture/guide/architecture-styles/n-tier).** Tiers, separation, constraints and trade-offs.
- **S2 — [Microsoft: API gateways](https://learn.microsoft.com/en-us/azure/architecture/microservices/design/gateway).** Gateway responsibilities and service boundary principles.
- **S3 — [NGINX reverse proxy](https://docs.nginx.com/nginx/admin-guide/web-server/reverse-proxy/) and [HTTP load balancing](https://nginx.org/en/docs/http/load_balancing.html).** Upstream routing and balancing implementation.
- **S4 — [Microsoft: Event-driven architecture](https://learn.microsoft.com/en-us/azure/architecture/guide/architecture-styles/event-driven).** Producer/channel/consumer architecture and trade-offs.
- **S5 — [RabbitMQ tutorials](https://www.rabbitmq.com/tutorials) and [AMQP concepts](https://www.rabbitmq.com/tutorials/amqp-concepts).** Work queues, exchanges, bindings and pub/sub.
- **S6 — [RabbitMQ reliability guide](https://www.rabbitmq.com/docs/reliability).** Acknowledgements, confirms, reconnects and failure behavior.
- **S7 — [Microsoft: Microservices architecture](https://learn.microsoft.com/en-us/azure/architecture/microservices/migrate-monolith).** Ownership, independence, communication and distributed complexity.
- **S8 — [Docker: Networking in Compose](https://docs.docker.com/compose/how-tos/networking/) and [Networks reference](https://docs.docker.com/reference/compose-file/networks/).** DNS, implicit networks and isolation.
- **S9 — [Docker: Networking overview](https://docs.docker.com/engine/network/) and [Host driver](https://docs.docker.com/engine/network/drivers/host/).** Networking modes and assumptions.
- **S10 — [Docker: Port publishing](https://docs.docker.com/engine/network/port-publishing/).** Bind addresses, NAT, routing and publication semantics.
- **S11 — [Docker: Startup order](https://docs.docker.com/compose/how-tos/startup-order/).** Readiness and lifecycle dependencies.
- **S12 — [Compose Specification](https://compose-spec.github.io/compose-spec/spec.html) and [Services reference](https://docs.docker.com/reference/compose-file/services/).** Normative syntax and field semantics; primary implementation reference.
- **S13 — [Docker: Restart policies](https://docs.docker.com/engine/containers/start-containers-automatically/) and [Dockerfile reference](https://docs.docker.com/reference/dockerfile/).** Exit policies and health probe behavior.
- **S14 — [Docker: Compose secrets](https://docs.docker.com/compose/how-tos/use-secrets/) and [Secrets reference](https://docs.docker.com/reference/compose-file/secrets/).** Sources and per-service grants.
- **S15 — [Docker: Compose up](https://docs.docker.com/reference/cli/docker/compose/up/) and [Deploy specification](https://docs.docker.com/reference/compose-file/deploy/).** Scaling and desired state.
- **S16 — [Microsoft: Reliability design principles](https://learn.microsoft.com/en-us/azure/well-architected/resiliency/principles).** Redundancy and failure-domain thinking.
- **S17 — [Docker Engine security](https://docs.docker.com/engine/security/).** Privileges, capabilities and host attack surface.
- **S18 — [Docker: Volumes](https://docs.docker.com/engine/storage/volumes).** Volume lifecycle and persistence.
- **S19 — [Docker: Bind mounts](https://docs.docker.com/engine/storage/bind-mounts/).** Host coupling and mount permissions.
- **S20 — [Microsoft: Failure mode analysis](https://learn.microsoft.com/en-us/azure/well-architected/reliability/failure-mode-analysis).** Dependency impact and candidate critical components.
- **S21 — [Docker: Compose config](https://docs.docker.com/reference/cli/docker/compose/config/).** Configuration validation and normalization.
- **S22 — [Docker: Trust model for Compose files](https://docs.docker.com/compose/trust-model/).** File access and external reference resolution during configuration loading.

Suggested study sequence: S1 and S8–S14 alongside stages 01–02; S2–S3 for stage 03; S4–S6 for stage 04; S7 for stage 05; S15–S16 and S20 for stage 06. Consult S12 throughout and S17–S19 for hardening and storage.

## 7. Limitations and decisions

This is a design reference, not a repository audit, tested deployment or proof of runtime behavior. No existing repository files were inspected, no example YAML was generated, and no Docker commands were run. The order-management domain, service names, local port, proposed fixture modes and rule identifiers are suggested defaults selected for continuity. Adapt them to established repository conventions before implementation. Source documentation was located via web research; version-specific image paths, concrete proxy configuration, actual application contracts and exact Compose CLI compatibility must be verified at fixture creation. Do not treat future rule suggestions as implemented features.
