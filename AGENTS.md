# Realm of Ink development rules

- Module ownership and branches are listed in docs/TEAM.md. Keep changes scoped to the relevant module.
- Work in small stages. State acceptance criteria, implement, compile when tools exist, run relevant tests, and record evidence in docs/STATUS.md.
- Distinguish source implementation, standalone compilation, Unity compilation, tests, integration, and verified builds. Never fabricate screenshots, performance, contributions, or completion.
- Unity scenes and render assets are generated with editor APIs. Preserve edited scenes. Commit metadata and actual package resolution after Unity import.
- Shared contracts, engine versions, render assets, and input conventions are confirmed together. Task 01 maintains the integration entry points.
- Keep custom Phong and Shadow implementations owned by 03 and 05. Engine lighting placeholders do not satisfy these course requirements.
- Keep credentials and private material outside the repository. Record resource licenses.
- Preserve existing history and edited scenes. Publish playable builds after actual validation.
