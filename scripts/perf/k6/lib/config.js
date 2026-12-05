// Shared configuration and helpers for the k6 performance scripts.
//
// BASE_URL is taken from the BASE_URL environment variable (k6 --env BASE_URL=... or the
// ambient environment) and defaults to the local UI.Server port used by Run-PerfLocal.ps1.
import http from 'k6/http';

export const BASE_URL = (__ENV.BASE_URL || 'http://127.0.0.1:5080').replace(/\/+$/, '');

const CORE_ASSEMBLY = 'ClearMeasure.Bootcamp.Core';
const SINGLE_API_PATH = '/api/blazor-wasm-single-api';

/**
 * POSTs one request through the single-API envelope (ClearMeasure.Bootcamp.Core.Messaging.WebServiceMessage).
 * The envelope is `{"Body": "<JSON of the request>", "TypeName": "<request FullName>, ClearMeasure.Bootcamp.Core"}`,
 * which is what src/UI/Server/Controllers/SingleApiController.cs binds and resolves.
 *
 * @param body serializable request object (camelCase properties, as System.Text.Json General defaults serialize).
 * @param typeName .NET full name of the request type, e.g. 'ClearMeasure.Bootcamp.Core.Queries.EmployeeGetAllQuery'.
 * @param tags k6 tags to attach to the request (used for per-endpoint latency thresholds).
 */
export function postSingleApi(body, typeName, tags) {
  const envelope = JSON.stringify({
    Body: JSON.stringify(body),
    TypeName: typeName + ', ' + CORE_ASSEMBLY,
  });
  const params = {
    headers: { 'Content-Type': 'application/json' },
    tags: tags || {},
  };
  return http.post(BASE_URL + SINGLE_API_PATH, envelope, params);
}
