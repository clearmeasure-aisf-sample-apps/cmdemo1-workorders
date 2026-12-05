// k6 latency-budget scenario for the UI.Server API surface.
//
// Run locally:  pwsh scripts/perf/Run-PerfLocal.ps1
// Run against an environment (from the repo root, so results/latest.json lands in scripts/perf/k6/results/):
//   BASE_URL=https://<host> k6 run scripts/perf/k6/api-latency.js
//
// Load model: constant-vus (default 5 VUs for 30s; override with VUS / DURATION env vars).
// Rate limiter note: production appsettings enable the API sliding-window rate limiter at
// 100 permits / 60s per client (ApiRateLimitingOptions defaults). This scenario averages
// well above that budget; Run-PerfLocal.ps1 therefore runs the server with
// ASPNETCORE_ENVIRONMENT=Development, where ApiRateLimiting:Enabled=false, so the budgets
// measure request handling rather than 429s. The limiter itself is left untouched
// (see docs/verification/performance.md).
//
// Each endpoint gets its own Trend metric (dur_<endpoint>) because k6 v1.x does not expose
// per-tag values to handleSummary; thresholds and the summary table read those metrics.
import http from 'k6/http';
import { check } from 'k6';
import { Trend } from 'k6/metrics';
import { BASE_URL, postSingleApi } from './lib/config.js';

const VUS = __ENV.VUS ? parseInt(__ENV.VUS, 10) : 5;
const DURATION = __ENV.DURATION || '30s';

const CORE_QUERIES = 'ClearMeasure.Bootcamp.Core.Queries';

// The five representative endpoints, each tagged with `ep` for the built-in summary.
const ENDPOINTS = {
  ping: () => http.get(BASE_URL + '/api/ping', { tags: { ep: 'ping' } }),
  healthcheck: () => http.get(BASE_URL + '/_healthcheck', { tags: { ep: 'healthcheck' } }),
  'status-counts': () => http.get(BASE_URL + '/api/work-orders/status-counts', { tags: { ep: 'status-counts' } }),
  // Login list: the employee directory query the Search page sends before loading.
  employees: () =>
    postSingleApi({ skip: 0, take: 1000 }, CORE_QUERIES + '.EmployeeGetAllQuery', { ep: 'employees' }),
  // Default work-order search (no filters): the same WorkOrderSpecificationQuery the Search page
  // (src/UI.Shared/Pages/WorkOrderSearch.razor.cs) sends through the single API.
  search: () => postSingleApi({}, CORE_QUERIES + '.WorkOrderSpecificationQuery', { ep: 'search' }),
};

const ENDPOINT_NAMES = Object.keys(ENDPOINTS);

// p(95) latency budgets in ms, per endpoint.
const BUDGETS_MS = { ping: 50, healthcheck: 300, 'status-counts': 200, employees: 300, search: 500 };

const metricName = (name) => 'dur_' + name.replace(/-/g, '_');
const trends = {};
for (const name of ENDPOINT_NAMES) {
  trends[name] = new Trend(metricName(name), true);
}

const thresholdOptions = { http_req_failed: ['rate<0.01'] };
for (const name of ENDPOINT_NAMES) {
  thresholdOptions[metricName(name)] = ['p(95)<' + BUDGETS_MS[name]];
}

export const options = {
  scenarios: {
    main: {
      executor: 'constant-vus',
      vus: VUS,
      duration: DURATION,
    },
  },
  thresholds: thresholdOptions,
};

export default function () {
  const name = ENDPOINT_NAMES[Math.floor(Math.random() * ENDPOINT_NAMES.length)];
  const response = ENDPOINTS[name]();
  check(response, { 'status is 200': (r) => r.status === 200 });
  trends[name].add(response.timings.duration, { ep: name });
}

function endpointLine(data, name) {
  const values = (data.metrics && data.metrics[metricName(name)] && data.metrics[metricName(name)].values) || {};
  if (!values.med) {
    return '  ' + name.padEnd(14) + '  (no requests)';
  }
  const p95 = values['p(95)'] || 0;
  const budget = BUDGETS_MS[name];
  return (
    '  ' +
    name.padEnd(14) +
    '  p50=' + (values.med || 0).toFixed(1).padStart(9) + 'ms  p95=' + p95.toFixed(1).padStart(9) +
    'ms  (budget p95<' + budget + 'ms)  ' + (p95 < budget ? 'OK' : 'EXCEEDED')
  );
}

// Short text summary to stdout plus the full summary JSON under scripts/perf/k6/results/
// (path is relative to the k6 invocation directory; Run-PerfLocal.ps1 pins it to the repo root).
export function handleSummary(data) {
  const reqValues = (data.metrics && data.metrics.http_reqs && data.metrics.http_reqs.values) || {};
  const failedValues = (data.metrics && data.metrics.http_req_failed && data.metrics.http_req_failed.values) || {};
  const total = reqValues.count || 0;
  const failed = failedValues.count || 0;
  console.log('\n=== k6 latency summary: ' + BASE_URL + ' ===');
  console.log(
    'requests: ' + total + ', failed: ' + failed + ' (' + (100 * failed / Math.max(total, 1)).toFixed(2) + '%)'
  );
  console.log('per-endpoint latency (constant-vus ' + VUS + ' x ' + DURATION + '):');
  for (const name of ENDPOINT_NAMES) {
    console.log(endpointLine(data, name));
  }
  return {
    'scripts/perf/k6/results/latest.json': JSON.stringify(data, null, 2),
  };
}
