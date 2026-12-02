# Feature flags

Flag values are evaluated at runtime on the server. The kebab-case keys are fixed in `FeatureFlagNames` and `FeatureFlagCatalog`; each value evaluates parent dependencies first, then Octopus Feature Flags (when `Octopus__FeatureFlags__ClientIdentifier` is set), then the `FeatureFlags` configuration section, then the catalog default (`false` for unknown keys). Full design: [Feature flags](../feature-flags.md).

## Turning a flag on or off

- **With Octopus Feature Flags:** the container needs `Octopus__FeatureFlags__ClientIdentifier` (injected from the built-in Octopus variable `Octopus.FeatureFlags.ClientIdentifier`). Create a toggle whose slug matches the kebab-case key (e.g. `show-priority-badges`, `building-management`); legacy compact slugs (`showprioritybadges`) and PascalCase names (`ShowPriorityBadges`) are also resolved as fallbacks. The app picks up flips within the provider's refresh interval with no redeploy.
- **Without Octopus:** set the configuration value, for example environment variable `FeatureFlags__vendor-management=true` (legacy `FeatureFlags__VendorManagement=true` is also recognized when the kebab-case key is unset), and restart the app.

## How to read the current values

Send GET to either route:

- `/api/features/flags`
- `/api/v1.0/features/flags`

The response is a JSON object mapping each kebab-case flag key to a boolean. `GET /api/diagnostics` returns the same map as `featureFlags`.

```bash
curl -sS "https://<host>/api/features/flags"
```

Both routes use the API sliding-window rate limit (100 requests per 60 seconds by default) and API-key authentication when enabled (`X-Api-Key`).

## What a disabled flag does

A MediatR request or MVC controller/action tagged `[RequiresFeature]` is rejected when its flag (or any parent dependency) is off: the single API and MVC endpoints return `403` `application/problem+json` naming the disabled feature, and MCP tools return an error result naming the feature.
