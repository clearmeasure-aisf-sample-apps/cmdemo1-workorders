// k6 soak scenario: steady moderate load held for a long time while watching process
// resources (working set, GC heap, threads) for growth over the run.
//
// Run locally:  pwsh scripts/perf/Run-PerfLocal.ps1 -Script soak.js -Duration 10m
// Run against an environment (from the repo root, so results/soak-latest.json lands in scripts/perf/k6/results/):
//   BASE_URL=https://<host> RATE=30 k6 run scripts/perf/k6/soak.js
//
// Load model: two scenarios with exec functions for DURATION (default 30m).
// - load: constant-arrival-rate (default 30/s; RATE env var) hitting the five representative endpoints.
// - sampler: one /_telemetry GET every 10s on a single VU, recording process vitals as k6 Gauges
//   (the summary reads first/last/min/max from the Gauges, so no cross-VU sample array is needed).
//
// Rate limiter note: as in api-latency.js, Run-PerfLocal.ps1 runs the server with
// ASPNETCORE_ENVIRONMENT=Development, where ApiRateLimiting:Enabled=false, so the budget
// measures request handling rather than 429s.
//
// /_telemetry is anonymous (no auth needed).
import http from 'k6/http';
import { check } from 'k6';
import { Gauge } from 'k6/metrics';
import exec from 'k6/execution';
import { BASE_URL, postSingleApi } from './lib/config.js';

const RATE = __ENV.RATE ? parseInt(__ENV.RATE, 10) : 30;
const DURATION = __ENV.DURATION || '30m';

const CORE_QUERIES = 'ClearMeasure.Bootcamp.Core.Queries';

// The five representative endpoints, same as api-latency.js.
const ENDPOINTS = {
  ping: () => http.get(BASE_URL + '/api/ping'),
  healthcheck: () => http.get(BASE_URL + '/_healthcheck'),
  'status-counts': () => http.get(BASE_URL + '/api/work-orders/status-counts'),
  employees: () => postSingleApi({ skip: 0, take: 1000 }, CORE_QUERIES + '.EmployeeGetAllQuery'),
  search: () => postSingleApi({}, CORE_QUERIES + '.WorkOrderSpecificationQuery'),
};

const ENDPOINT_NAMES = Object.keys(ENDPOINTS);

// Process vitals from the /_telemetry JSON (LiveTelemetrySnapshot.Process), as Gauges so the
// summary can report first (separate _first Gauges), last, min and max.
const GAUGES = {
  workingSetMb: new Gauge('working_set_mb'),
  gcHeapMb: new Gauge('gc_heap_mb'),
  threads: new Gauge('threads'),
  workingSetMbFirst: new Gauge('working_set_mb_first'),
  gcHeapMbFirst: new Gauge('gc_heap_mb_first'),
  threadsFirst: new Gauge('threads_first'),
};

const thresholdOptions = {
  http_req_failed: ['rate<0.01'],
  // The slowest endpoint (search, p95 budget 500ms in api-latency.js) sets the global cap here.
  'http_req_duration': ['p(95)<500'],
};

export const options = {
  scenarios: {
    load: {
      executor: 'constant-arrival-rate',
      rate: RATE,
      timeUnit: '1s',
      duration: DURATION,
      preAllocatedVUs: 20, // enough to absorb bursts at 30/s
      exec: 'load',
    },
    // One VU, one iteration every 10s for the same duration: one /_telemetry sample per 10s.
    sampler: {
      executor: 'constant-arrival-rate',
      rate: 1,
      timeUnit: '10s',
      duration: DURATION,
      preAllocatedVUs: 1,
      maxVUs: 1,
      exec: 'sample',
    },
  },
  thresholds: thresholdOptions,
};

// Steady load: pick a random endpoint from the five representative ones.
export function load() {
  const name = ENDPOINT_NAMES[Math.floor(Math.random() * ENDPOINT_NAMES.length)];
  const response = ENDPOINTS[name]();
  check(response, { 'status is 200': (r) => r.status === 200 });
}

// Sampler: one /_telemetry GET per iteration (every 10s) and record process vitals.
export function sample() {
  const response = http.get(BASE_URL + '/_telemetry', { tags: { name: 'telemetry' } });
  check(response, { 'status is 200': (r) => r.status === 200 });
  let p = response.json('process');
  if (!p) {
    p = response.json('Process');
  }
  const workingSetMb = p && (p.workingSetMb ?? p.WorkingSetMb);
  const gcHeapMb = p && (p.gcHeapMb ?? p.GcHeapMb);
  const threads = p && (p.threads ?? p.Threads);
  GAUGES.workingSetMb.add(workingSetMb);
  GAUGES.gcHeapMb.add(gcHeapMb);
  GAUGES.threads.add(threads);
  if (exec.scenario.iterationInTest === 0) {
    GAUGES.workingSetMbFirst.add(workingSetMb);
    GAUGES.gcHeapMbFirst.add(gcHeapMb);
    GAUGES.threadsFirst.add(threads);
  }
}

function growthLine(data, name, unit) {
  const values = data.metrics && data.metrics[name] && data.metrics[name].values;
  if (!values) {
    return '  ' + name.padEnd(24) + '  (no samples)';
  }
  const firstValues = data.metrics[name + '_first'] && data.metrics[name + '_first'].values;
  const first = firstValues ? firstValues.value : values.value;
  const last = values.value;
  const min = values.min;
  const max = values.max;
  const growth = last - first;
  return (
    '  ' +
    name.padEnd(24) +
    '  first=' + first + unit + '  last=' + last + unit + '  min=' + min + unit +
    '  max=' + max + unit + '  growth=' + growth + unit
  );
}

// Text summary to stdout plus the full summary JSON under scripts/perf/k6/results/.
export function handleSummary(data) {
  const reqValues = (data.metrics && data.metrics.http_reqs && data.metrics.http_reqs.values) || {};
  const failedValues = (data.metrics && data.metrics.http_req_failed && data.metrics.http_req_failed.values) || {};
  const total = reqValues.count || 0;
  const failed = failedValues.count || 0;
  console.log('\n=== k6 soak summary: ' + BASE_URL + ' ===');
  console.log(
    'requests: ' + total + ', failed: ' + failed + ' (' + (100 * failed / Math.max(total, 1)).toFixed(2) + '%)'
  );
  console.log('load: constant-arrival-rate ' + RATE + '/s x ' + DURATION + '; telemetry sample every 10s');
  console.log('resource growth over the run:');
  console.log(growthLine(data, 'working_set_mb', ' MB'));
  console.log(growthLine(data, 'gc_heap_mb', ' MB'));
  console.log(growthLine(data, 'threads', ''));
  return {
    'scripts/perf/k6/results/soak-latest.json': JSON.stringify(
      {
        ...data,
        soak: {
          workingSetMb: growthObject(data, 'working_set_mb'),
          gcHeapMb: growthObject(data, 'gc_heap_mb'),
          threads: growthObject(data, 'threads'),
        },
      },
      null,
      2
    ),
  };
}

function growthObject(data, name) {
  const values = data.metrics && data.metrics[name] && data.metrics[name].values;
  if (!values) {
    return null;
  }
  const firstValues = data.metrics[name + '_first'] && data.metrics[name + '_first'].values;
  const first = firstValues ? firstValues.value : values.value;
  const last = values.value;
  return { first, last, min: values.min, max: values.max, growth: last - first };
}
