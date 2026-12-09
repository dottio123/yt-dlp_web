✅ **Done**

- Wrote and checked `docs/orchestration/designs/clip-sponsor-queue-plan.md`. 8 ordered tasks with files, acceptance criteria, commands, and risks.
- Scoped registry, detached jobs, disconnect grace, batch UI, and API compatibility.

🧪 **Untested**

- Implementation checks listed for handoff. No app build or runtime tests run for the plan.

⚠️ **Read this**

- Main risks are cancellation races, delayed process-tree exit, and memory growth across browser IDs.
- Open question for rollout. Plain HTTP on non-loopback lacks a secure browser ID. Plan requires HTTPS or loopback for Home; `/api/download` stays compatible.
- Reload restores the list. Automatic result focus applies to the current page session.
- Ghostex declined `item done` because the coordinator owns the work item.
