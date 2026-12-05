// k6 shadow-traffic scenario: every request goes to the PRIMARY (the only response the
// "user" sees) and an identical copy is mirrored to the SHADOW (e.g. a PR build) whose
// response is discarded but measured: shadow errors (status >= 500 or connection failure),
// status mismatches vs the primary, and shadow latency vs primary latency.
//
// Run locally:  pwsh scripts/shadow/Start-ShadowPair.ps1
// Run against two live instances:
//   PRIMARY_URL=http://127.0.0.1:5111 SHADOW_URL=http://127.0.0.1:5112 k6 run scripts/shadow/k6/shadow.js
//
// Load model: constant-arrival-rate (default RATE=20 req/s for DURATION=60s).
//
// Safety: the scenario only ever sends READ requests (GETs and the read-only single-API
// queries). Never mirror write requests, and never point SHADOW_URL at production data.
// Reuses scripts/perf/k6/lib/config.js for the single-API envelope shape.
import http from 'k6/http';
import { check } from 'k6';
import { Trend, Rate, Counter } from 'k6/metrics';

const PRIMARY_URL = (__ENV.PRIMARY_URL || 'http://127.0.0.1:5111').replace(/\/+$/, '');
const SHADOW_URL = (__ENV.SHADOW_URL || 'http://127.0.0.1:5112').replace(/\/+$/, '');
const DURATION = __ENV.DURATION || '60s';
const RATE = __ENV.RATE ? parseInt(__ENV.RATE, 10) : 20;

const CORE_QUERIES = 'ClearMeasure.Bootcamp.Core.Queries';
const SINGLE_API_PATH = '/api/blazor-wasm-single-api';

// The representative endpoints, same list and request shapes as scripts/perf/k6/api-latency.js.
// Each entry builds a raw k6 batch request object against whichever base URL it is given, so
// the primary and the mirror are byte-identical apart from the host. The single-API envelope
// matches scripts/perf/k6/lib/config.js (postSingleApi).
function singleApiBody(body, typeName) {
  return JSON.stringify({
    Body: JSON.stringify(body),
    TypeName: typeName + ', ClearMeasure.Bootcamp.Core',
  });
}

const ENDPOINTS = {
  ping: (url) => ({ method: 'GET', url: url + '/api/ping', tags: { ep: 'ping' } }),
  healthcheck: (url) => ({ method: 'GET', url: url + '/_healthcheck', tags: { ep: 'healthcheck' } }),
  'status-counts': (url) => ({
    method: 'GET',
    url: url + '/api/work-orders/status-counts',
    tags: { ep: 'status-counts' },
  }),
  employees: (url) => ({
    method: 'POST',
    url: url + SINGLE_API_PATH,
    body: singleApiBody({ skip: 0, take: 1000 }, CORE_QUERIES + '.EmployeeGetAllQuery'),
    headers: { 'Content-Type': 'application/json' },
    tags: { ep: 'employees' },
  }),
  search: (url) => ({
    method: 'POST',
    url: url + SINGLE_API_PATH,
    body: singleApiBody({}, CORE_QUERIES + '.WorkOrderSpecificationQuery'),
    headers: { 'Content-Type': 'application/json' },
    tags: { ep: 'search' },
  }),
};

const ENDPOINT_NAMES = Object.keys(ENDPOINTS);

const primaryDuration = new Trend('primary_duration', true);
const shadowDuration = new Trend('shadow_duration', true);
const shadowErrors = new Rate('shadow_errors');
const shadowStatusMismatch = new Rate('shadow_status_mismatch');
const shadowRequests = new Counter('shadow_requests');

export const options = {
  scenarios: {
    main: {
      executor: 'constant-arrival-rate',
      rate: RATE,
      timeUnit: '1s',
      duration: DURATION,
      preAllocatedVUs: 10,
      maxVUs: 50,
    },
  },
  thresholds: {
    // Tagged per-instance so the built-in failure metric only counts the primary's failures.
    'http_req_failed{target:primary}': ['rate<0.01'],
    'shadow_errors': ['rate<0.01'],
    'shadow_status_mismatch': ['rate<0.01'],
  },
};

export default function () {
  // Round-robin over VUs so the mirrored pair always hits the same endpoint.
  const name = ENDPOINT_NAMES[__VU % ENDPOINT_NAMES.length];
  const primaryReq = Object.assign({}, ENDPOINTS[name](PRIMARY_URL), { tags: { ep: name, target: 'primary' } });
  const shadowReq = Object.assign({}, ENDPOINTS[name](SHADOW_URL), { tags: { ep: name, target: 'shadow' } });

  const responses = http.batch([primaryReq, shadowReq]);
  const primary = responses[0];
  const shadow = responses[1];

  // Only the primary's response is authoritative; check() it exclusively.
  check(primary, { 'primary status is 2xx': (r) => r.status >= 200 && r.status < 300 });

  primaryDuration.add(primary.timings.duration, { ep: name, target: 'primary' });
  shadowDuration.add(shadow.timings.duration, { ep: name, target: 'shadow' });
  shadowErrors.add(shadow.status === 0 || shadow.status >= 500, {});
  shadowStatusMismatch.add(shadow.status !== primary.status, { ep: name });
  shadowRequests.add(1, {});
}

// Short text summary to stdout plus the full summary JSON under scripts/shadow/k6/results/
// (path is relative to the k6 invocation directory; Start-ShadowPair.ps1 pins it to the repo root).
export function handleSummary(data) {
  const values = (m) => ((data.metrics && data.metrics[m] && data.metrics[m].values) || {});
  const shadowErr = values('shadow_errors');
  const mismatch = values('shadow_status_mismatch');
  const totalShadows = values('shadow_requests').count || 0;
  const shadowErrRate = (shadowErr.rate || 0) * 100;
  const mismatchRate = (mismatch.rate || 0) * 100;

  console.log('\n=== k6 shadow summary ===');
  console.log('primary p95: ' + (values('primary_duration')['p(95)'] || 0).toFixed(1) + 'ms');
  console.log('shadow p95: ' + (values('shadow_duration')['p(95)'] || 0).toFixed(1) + 'ms');
  console.log('shadow error rate: ' + shadowErrRate.toFixed(2) + '% (threshold < 1%)');
  console.log('shadow status mismatch rate: ' + mismatchRate.toFixed(2) + '% (threshold < 1%) of ' + totalShadows);
  console.log('primary: ' + PRIMARY_URL + ', shadow: ' + SHADOW_URL);
  console.log('');
  return {
    'scripts/shadow/k6/results/shadow-latest.json': JSON.stringify(data, null, 2),
  };
}
