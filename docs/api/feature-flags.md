# Feature Flags

The read-only endpoint returns the current application feature flags as a JSON object. Each property name is a kebab-case flag key and its Boolean value indicates whether that flag is enabled right now.

Routes:

- `GET /api/features/flags`
- `GET /api/v1.0/features/flags`

With the checked-in `appsettings.json` and no Octopus client identifier, the baseline payload is:

```json
{
  "show-priority-badges": true,
  "building-management": false,
  "vendor-management": false,
  "early-access-banner": false
}
```

The controller sends `FeatureFlagsQuery` on the bus; values come from dependency resolution, Octopus Feature Flags via OpenFeature, then the `FeatureFlags` configuration section, then `FeatureFlagCatalog.GetDefault`. `GET /api/diagnostics` returns the same map as `featureFlags`. See [Feature flags](../feature-flags.md).
