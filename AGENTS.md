# AGENTS.md

## Project

Saraff DirectX DS is a TWAIN Certified Data Source that captures video from a USB web camera and makes snapshots via its shutter button. It ships net48 and net8 builds for x86 and x64; details live in the repository docs and in the Relate project memory.

Release build:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Configuration Release
```

## Project memory: Relate MCP

The `relate` MCP server (local stdio, configured in `.kilo/kilo.json`) persists durable project knowledge between sessions in `graph.rl`. Use it proactively in every session. Do not ask for permission to read or write memory.

Available tools: `relate_get_schema`, `relate_read_cypher`, `relate_write_cypher` (the server name may appear as a prefix).

Project key: `Saraff.Twain.DS.DirectX`.

### Session start

Before planning or editing:

1. Call `relate_get_schema`.
2. Load recent memory:

```cypher
MATCH (m:Memory)-[:ABOUT]->(:Project {key:'Saraff.Twain.DS.DirectX'})
RETURN m.kind AS kind, m.key AS key, m.text AS text, m.updatedAt AS updatedAt
ORDER BY m.updatedAt DESC
LIMIT 25
```

3. Search for the user's topic:

```cypher
MATCH (m:Memory)-[:ABOUT]->(:Project {key:'Saraff.Twain.DS.DirectX'})
WHERE toLower(m.text) CONTAINS toLower($q)
RETURN m.kind AS kind, m.key AS key, m.text AS text
LIMIT 20
```

Pass `{"q": "<topic>"}` as parameters. Treat memory as a hint and verify it against the code before acting.

### When to write

Write when you learn something durable and reusable:

- architecture or design decisions and their rationale;
- build, test, and release commands or constraints;
- runtime, loader, installer, or TWAIN behavior that is not obvious from the code;
- external prerequisites and environment quirks;
- stable user preferences.

Do not store secrets, tokens, credentials, personal data, transient task state, raw logs, or facts that are obvious from the repository.

### Schema

- `(:Project {key, name, description, createdAt, updatedAt})`
- `(:Memory {key, kind, text, tags, createdAt, updatedAt})`
- `(:Memory)-[:ABOUT]->(:Project)`
- `kind`: `fact`, `decision`, `gotcha`, `build`, `preference`
- `key` namespaces: `project/`, `architecture/`, `build/`, `gotcha/`, `decision/`, `runtime/`, `installer/`, `tests/`, `layout/`, `preference/`

### Upsert a memory

Use a stable key so repeated saves update instead of duplicating:

```cypher
MERGE (p:Project {key:'Saraff.Twain.DS.DirectX'})
  ON CREATE SET p.name='Saraff DirectX DS', p.createdAt=datetime()
MERGE (m:Memory {key:$key})
  ON CREATE SET m.createdAt=datetime()
SET m.kind=$kind, m.text=$text, m.tags=$tags, m.updatedAt=datetime()
MERGE (m)-[:ABOUT]->(p)
```

Parameters: `{ "key": "...", "kind": "...", "text": "...", "tags": ["..."] }`.

Write new durable facts before finishing a task.

### Correct or delete

- Correction: upsert the same `key` with corrected text and a fresh `updatedAt`.
- Delete only when the user asks: `MATCH (m:Memory {key:$key}) DETACH DELETE m`.

### Rules

- One fact per node; keep `text` roughly under 500 characters.
- Prefer specific, actionable facts over narrative.
- Keep `tags` short and lowercase.
- Do not edit `graph.rl` manually; use the MCP tools (or the `relate` CLI only when MCP is unavailable).
- The store allows one writer. If it reports `storage locked`, ask the user to close other sessions instead of deleting the file.
