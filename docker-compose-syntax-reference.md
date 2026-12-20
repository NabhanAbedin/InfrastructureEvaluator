# Docker Compose Syntax Reference

This reference supports Phase 1 parser design, graph modeling, and code review. The input is a single Compose YAML file. The examples are syntax cases to consider as support grows.

## Implementation priorities

| Property | Implementation priority |
| --- | --- |
| `services` | Phase 1A |
| `image` | Phase 1A |
| `build` | Phase 1A |
| `container_name` | Phase 1A |
| `depends_on` | Phase 1A |
| `networks` | Phase 1A |
| `volumes` | Phase 1A |
| `ports` | Phase 1B |
| `environment` | Phase 1B |
| `healthcheck` | Phase 1B |
| `restart` | Phase 1B |
| `network_mode` | Phase 1B |
| Security and resource attributes | Phase 1C |
| Secrets and configs | Phase 1C |
| Namespace sharing | Later |
| Build-time dependencies | Later |
| Anchors and merges | Later |
| Include and extends | Later |

A property's priority covers its supported forms. For example, Phase 1A covers build declarations and Phase 1B covers network modes such as `host` and `none`. Build-time service references and namespace sharing through `network_mode: "service:proxy"` are scheduled for later.

The parser must report unsupported features that appear in the input. Include the YAML path in the diagnostic and mark the affected information as unresolved so downstream analysis can distinguish unsupported syntax from an omitted field.

## Service definitions and build configuration

`services` is a mapping keyed by service name. A file can declare one service or several. Use the service key as the graph identity and preserve `container_name` as optional metadata.

| Syntax | What to preserve |
| --- | --- |
| `image: postgres:16-alpine` | The declared image reference. |
| `build: ./backend` | The build context in short form. |
| `build: {context: ./backend, dockerfile: Dockerfile, target: production}` | The context, Dockerfile path, and target stage. Treat the Dockerfile path as a reference. |
| `args: {APP_VERSION: "1.0"}` or `args: ["APP_VERSION=1.0"]` inside `build` | Equivalent mapping and list forms for the argument. A bare argument name leaves the value unspecified. |
| `image` and `build` on the same service | Both declarations. `pull_policy` affects how Compose chooses between pulling and building. |

[Compose services](https://docs.docker.com/reference/compose-file/services/) · [Build specification](https://docs.docker.com/reference/compose-file/build/)

## Service relationships

| Syntax | Graph meaning |
| --- | --- |
| `depends_on: [db]` | A startup dependency from the declaring service to `db`. The short form uses the service-started condition. |
| `depends_on: {db: {condition: service_healthy, restart: true, required: false}}` | A startup dependency with edge attributes. Conditions include `service_started`, `service_healthy`, and `service_completed_successfully`. Edge-level `restart` applies to explicit Compose operations on the dependency. |
| `networks: [backend]` or `networks: {backend: {aliases: [api]}}` | Both attach the service to the same network. Preserve aliases on the attachment. |
| `network_mode: host`, `none`, or `service:proxy` | Preserve the networking mode. The service form references another service's network namespace. Apply implicit default network membership only when no alternative network mode applies. |
| `ipc: "service:db"` or `pid: "service:db"` | A reference to another service's IPC or PID namespace, respectively. |
| `links: ["db:database"]` or `volumes_from: ["db:ro"]` | Service references with different meanings. Preserve the link alias or inherited mount access where present. |
| `build.additional_contexts: {base: "service:base"}` | A build-time dependency on another service's image. Additional contexts also accept a list of `NAME=VALUE` entries. |

For top-level `networks`, capture empty definitions and properties such as `driver`, `internal`, `external`, and `name`. Services using Compose's implicit default network can share one network node. An explicitly defined `default` network can supply its settings.

[Compose workload specification](https://docs.docker.com/reference/compose-file/workload-spec/) · [Compose networks](https://docs.docker.com/reference/compose-file/networks/) · [Build specification](https://docs.docker.com/reference/compose-file/build/)

## Ports, mounts, and resource grants

| Syntax | What to preserve |
| --- | --- |
| `ports: ["8080:80"]` or `ports: [{target: 80, published: "8080"}]` | Host and container ports. Preserve `host_ip` and `protocol` when supplied. |
| `ports: ["127.0.0.1:8080:80"]`, `["53:53/udp"]`, or `["80"]` | Loopback binding, UDP, and a dynamically assigned host port, respectively. |
| `expose: ["8080"]` | A declared container port without a host publishing rule. Network reachability needs separate evidence. |
| `volumes: ["db-data:/data"]` or `volumes: [{type: volume, source: db-data, target: /data}]` | A service-to-volume mount. Preserve the target and access mode on the mount. |
| `volumes: ["/app/data"]` or `volumes: ["./config:/config:ro"]` | An anonymous volume and a read-only bind mount, respectively. Preserve the mount type and any declared source path. |
| `secrets: [db_password]` or `secrets: [{source: db_password, target: db-password}]` | A service-to-secret grant. Preserve the resource reference and any target or permission settings. `configs` supports similar short and long forms. |

Top-level `volumes` may have empty definitions or properties such as `driver`, `external`, and `name`. Top-level `secrets` and `configs` declare or reference resources that services can be granted access to. Record source references while leaving referenced file contents unread.

[Compose container specification](https://docs.docker.com/reference/compose-file/container-spec/) · [Compose volumes](https://docs.docker.com/reference/compose-file/volumes/) · [Compose secrets](https://docs.docker.com/reference/compose-file/secrets/) · [Compose configs](https://docs.docker.com/reference/compose-file/configs/)

## Service metadata and defaults

| Field | Cases that affect analysis |
| --- | --- |
| `healthcheck` | `test` can be a string or a list beginning with `CMD`, `CMD-SHELL`, or `NONE`. Capture timing fields such as `interval`, `timeout`, `retries`, `start_period`, and `start_interval`. Distinguish an omitted check, which can inherit from the image, from an explicitly disabled check using `disable: true` or `test: [NONE]`. |
| `environment` | Mapping and list forms can express the same value. Distinguish `APP_MODE=` or `APP_MODE: ""` from a bare `APP_MODE` list item or `APP_MODE:`, which leaves the value to be resolved. Keep values out of observations that could expose sensitive configuration. |
| `env_file` | A path, a list of paths, or entries with `path` and options such as `required` and `format`. Record the references and treat their contents as unknown. |
| `restart` | A service-level recovery policy such as `unless-stopped` or `on-failure:3`. Keep it separate from dependency edge settings. |
| `command` and `entrypoint` | String and list forms. Preserve the distinction between `null` for using the image default and an explicit empty string or list for clearing the corresponding default. |
| `deploy`, `labels`, and `profiles` | Deployment settings can declare replicas and resource limits. Labels accept list or mapping syntax. A profiled service can be present in the file while its activation depends on the selected profiles or how Compose is invoked. |

[Compose container specification](https://docs.docker.com/reference/compose-file/container-spec/) · [Compose deploy specification](https://docs.docker.com/reference/compose-file/deploy/) · [Compose profiles](https://docs.docker.com/reference/compose-file/profiles/)

## YAML reuse and unresolved input

- **Anchors, aliases, and merges.** `&defaults`, `*defaults`, and `<<: *defaults` can reuse YAML within a single file. An `x-` extension can hold reusable settings. Resolve supported fragments before building relationships so merged fields contribute to the correct service. [Compose fragments](https://docs.docker.com/reference/compose-file/fragments/) · [Compose extensions](https://docs.docker.com/reference/compose-file/extension/)
- **Interpolation.** Expressions can appear in values such as `image: "my-app:${TAG:-latest}"` and `ports: ["${HOST_PORT:-8080}:80"]`. Capture the difference between `${VAR-default}` and `${VAR:-default}`, which also uses the fallback for an empty value. Other cases include required values (`${VAR:?error}`), replacements (`${VAR:+value}`), and escaped dollars (`$$`). Preserve unresolved expressions when the supplied input lacks the required values. [Compose interpolation](https://docs.docker.com/reference/compose-file/interpolation/)
- **Composition.** Top-level `include` loads other Compose files, and `extends` can reuse service definitions from the same file or another file. In single-file analysis, report external references as unresolved when their contents are unavailable. A referenced service or resource may be defined there. [Compose include](https://docs.docker.com/reference/compose-file/include/) · [Compose extends](https://docs.docker.com/compose/how-tos/multiple-compose-files/extends/)

## How this informs Phase 1

- **Parser.** Normalize equivalent syntax forms while retaining meaningful distinctions between omitted, explicitly empty, disabled, and unresolved values.
- **Graph builder.** Use typed relationships. Two services can have a startup dependency, a namespace-sharing reference, and a build-time dependency at the same time.
- **Analyzer.** Tie observations to what the supplied input establishes. For example, an omitted healthcheck leaves image-level health behavior unknown, and an unresolved host port cannot establish a port collision.
- **Fixtures.** Start with service declarations, dependency edges, and explicit versus implicit network membership. Add paired short-form and long-form fixtures as support grows, and write down their expected nodes, edges, and attributes.
