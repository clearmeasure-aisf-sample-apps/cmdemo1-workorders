# Worker / NServiceBus messages not processed

## Symptoms
- Assigning a work order to the AI bot has no effect; the saga (`AiBotWorkOrderSaga`) never processes the `WorkOrderAssignedToBotEvent`.
- The Worker process (the NServiceBus message handler host) is not running or is not consuming messages.
- `/_telemetry` shows `sql.background` counts near zero (no NServiceBus SQL polling).

## Impact
- Background automation (AI bot work orders, auto-reformat) stops; user-initiated work still functions.

## Triage
1. `curl -s https://<env-host>/_telemetry` — check `sql.background` (NServiceBus SQL transport polling counts); near zero means the Worker is not active.
2. `curl -s "https://<env-host>/api/features/flags"` — confirm `ai-bot-worker` and its parent `ai-assistant` are on in `<env>`; a 403 naming `ai-bot-worker` means the flag gates it off.
3. Open the container app / Octopus environment for `<env>` and check whether the Worker container is running alongside the UI server (the Worker is a separate NServiceBus endpoint).

## Fix
- Worker process not running -> start it in the environment (it is deployed alongside UI.Server in the container app set).
- `ai-bot-worker` or `ai-assistant` flag off -> see [feature-flag-misconfigured](feature-flag-misconfigured.md).
- Worker running but messages not processed -> check the Worker's SQL connection and queue for `<env>`; restart the Worker.

## Escalate
If the Worker is up, flags are on, and the saga still does not act, raise an issue per [../support.md](../support.md) with the environment and the work-order number.

## Related
- [feature-flags.md](../feature-flags.md) — `ai-bot-worker` flag and its `ai-assistant` dependency.
- [health-endpoints.md](../health-endpoints.md) — `/_telemetry` background SQL counts.
- [environments.md](../environments.md) — environment names.
