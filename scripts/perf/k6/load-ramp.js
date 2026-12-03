// k6 load-ramp scenario for the UI.Server API surface.
//
// Run locally:  pwsh scripts/perf/Run-PerfLocal.ps1 -Script load-ramp.js
// Run against an environment (from the repo root, so results/load-latest.json lands in scripts/perf/k6/results/):
//   BASE_URL=https://<host> k6 run scripts/perf/k6/load-ramp.js
//
// Load model: ramping-arrival-rate on the two heaviest single-API calls (search + employees,
// 70/30 mix). Rate stages: 20->100/s, 100->300/s, 300->PEAK/s, then hold PEAK/s for STAGE.
// All rates are overridable via PEAK / STAGE env vars. preAllocatedVUs 50, maxVUs 300.
//
// The goal of a load test is to find the throughput knee (where latency bends / errors start),
// not per-request latency budgets. Thresholds are coarse: failures, p95 duration, dropped
// iterations.
import http from 'k6/http';
import { check } from 'k6';
import { Trend } from 'k6/metrics';
import { BASE_URL, postSingleApi } from './lib/config.js';

const CORE_QUERIES = 'ClearMeasure.Bootcamp.Core.Queries';

// Peak rate (requests/s) and stage duration (seconds).
const PEAK = __ENV.PEAK ? parseInt(__ENV.PEAK, 10) : 600;
const STAGE = __ENV.STAGE || '30s';

// Ramp stages: { target, duration } objects. startRate is the initial rate; each stage ramps to
// its target over its duration. The final stage ramps PEAK->PEAK (a hold).
const STAGES = [
  { target: 100, duration: STAGE },
  { target: 300, duration: STAGE },
  { target: PEAK, duration: STAGE },
  { target: PEAK, duration: STAGE },
];

const RAMP_TOTAL = STAGES.length * parseInt(STAGE, 10);

const durTrend = new Trend('dur_overall', true);

export const options = {
  scenarios: {
    ramp: {
      executor: 'ramping-arrival-rate',
      startRate: 20,
      stages: STAGES,
      preAllocatedVUs: 50,
      maxVUs: 300,
    },
  },
  thresholds: {
    http_req_failed: ['rate<0.01'],
    http_req_duration: ['p(95)<800'],
    dropped_iterations: ['count<100'],
  },
};

export default function () {
  // 70/30 mix: search vs employees.
  const endpoint = Math.random() < 0.7 ? 'search' : 'employees';
  const body = endpoint === 'search' ? {} : { skip: 0, take: 1000 };
  const typeName = CORE_QUERIES + (endpoint === 'search' ? '.WorkOrderSpecificationQuery' : '.EmployeeGetAllQuery');
  const response = postSingleApi(body, typeName, { ep: endpoint });
  check(response, { 'status is 200': (r) => r.status === 200 });
  durTrend.add(response.timings.duration, { ep: endpoint });
}

// Short text summary to stdout plus the full summary JSON under scripts/perf/k6/results/
// (path is relative to the k6 invocation directory; Run-PerfLocal.ps1 pins it to the repo root).
export function handleSummary(data) {
  const reqValues = (data.metrics && data.metrics.http_reqs && data.metrics.http_reqs.values) || {};
  const durValues = (data.metrics && data.metrics.http_req_duration && data.metrics.http_req_duration.values) || {};
  const dropped = (data.metrics && data.metrics.dropped_iterations && data.metrics.dropped_iterations.values) || {};
  const total = reqValues.count || 0;
  const avgRate = total > 0 ? total / RAMP_TOTAL : 0;
  const p95 = durValues['p(95)'] || 0;
  const p99 = durValues['p(99)'];
  console.log('\n=== k6 load-ramp summary: ' + BASE_URL + ' ===');
  console.log('ramp: 20->100->300->' + PEAK + '/s + hold, total ' + RAMP_TOTAL + 's');
  console.log('achieved rps (avg): ' + avgRate.toFixed(1) + ' (total requests ' + total + ')');
  console.log('p95=' + p95.toFixed(1) + 'ms' + (p99 !== null ? '  p99=' + p99.toFixed(1) + 'ms' : '') + '  (threshold p95<800ms)');
  console.log('dropped iterations: ' + (dropped.count || 0) + ' (threshold <100)');
  return {
    'scripts/perf/k6/results/load-latest.json': JSON.stringify(data, null, 2),
  };
}
