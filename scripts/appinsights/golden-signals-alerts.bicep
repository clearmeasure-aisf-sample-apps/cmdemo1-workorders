targetScope = 'resourceGroup'

@description('Resource id of the Application Insights component.')
param appInsightsId string

@description('Action group resource id. Empty deploys the rules with no notifications.')
param actionGroupId string = ''

@description('Region of the scheduled query rules. Use the component region. This template does not guess it.')
param location string

@description('Set true to enable the four rules. Default false: deploying this template changes nothing until someone turns it on.')
param enabled bool = false

var actionGroups = if (actionGroupId == '') [] else [actionGroupId]

resource goldenErrorRate 'Microsoft.Insights/scheduledQueryRules@2023-03-15-preview' = {
  name: 'golden-error-rate'
  location: location
  properties: {
    displayName: 'Golden signal: error rate'
    description: 'Fires when failed requests are over 5% of all requests in the last 5 minutes, with at least 20 requests. Excludes /_healthcheck and /_telemetry.'
    severity: 1
    enabled: enabled
    evaluationFrequency: 'PT5M'
    scopes: [
      appInsightsId
    ]
    windowSize: 'PT5M'
    criteria: {
      allOf: [
        {
          query: loadTextContent('golden-error-rate.kql')
          timeAggregation: 'Count'
          operator: 'GreaterThan'
          threshold: 0
          failingPeriods: {
            numberOfEvaluationPeriods: 1
            minFailingPeriodsToAlert: 1
          }
        }
      ]
    }
    autoMitigate: true
    actions: {
      actionGroups: actionGroups
    }
  }
}

resource goldenLatencyP95 'Microsoft.Insights/scheduledQueryRules@2023-03-15-preview' = {
  name: 'golden-latency-p95'
  location: location
  properties: {
    displayName: 'Golden signal: latency p95'
    description: 'Fires when the p95 request duration is over 1500 ms in the last 5 minutes, with at least 20 requests. Excludes /_healthcheck and /_telemetry.'
    severity: 2
    enabled: enabled
    evaluationFrequency: 'PT5M'
    scopes: [
      appInsightsId
    ]
    windowSize: 'PT5M'
    criteria: {
      allOf: [
        {
          query: loadTextContent('golden-latency-p95.kql')
          timeAggregation: 'Count'
          operator: 'GreaterThan'
          threshold: 0
          failingPeriods: {
            numberOfEvaluationPeriods: 1
            minFailingPeriodsToAlert: 1
          }
        }
      ]
    }
    autoMitigate: true
    actions: {
      actionGroups: actionGroups
    }
  }
}

resource goldenTrafficDrop 'Microsoft.Insights/scheduledQueryRules@2023-03-15-preview' = {
  name: 'golden-traffic-drop'
  location: location
  properties: {
    displayName: 'Golden signal: traffic drop'
    description: 'Fires when requests in the last 15 minutes are under 20% of the same 15 minutes one day earlier, only when yesterday had at least 50. Excludes /_healthcheck and /_telemetry.'
    severity: 2
    enabled: enabled
    evaluationFrequency: 'PT15M'
    scopes: [
      appInsightsId
    ]
    windowSize: 'P2D'
    criteria: {
      allOf: [
        {
          query: loadTextContent('golden-traffic-drop.kql')
          timeAggregation: 'Count'
          operator: 'GreaterThan'
          threshold: 0
          failingPeriods: {
            numberOfEvaluationPeriods: 1
            minFailingPeriodsToAlert: 1
          }
        }
      ]
    }
    autoMitigate: true
    actions: {
      actionGroups: actionGroups
    }
  }
}

resource goldenSaturation 'Microsoft.Insights/scheduledQueryRules@2023-03-15-preview' = {
  name: 'golden-saturation'
  location: location
  properties: {
    displayName: 'Golden signal: saturation'
    description: 'Fires when process CPU (performanceCounters % Processor Time Normalized, exported by UseAzureMonitor) averages over 85 in the last 10 minutes.'
    severity: 3
    enabled: enabled
    evaluationFrequency: 'PT10M'
    scopes: [
      appInsightsId
    ]
    windowSize: 'PT10M'
    criteria: {
      allOf: [
        {
          query: loadTextContent('golden-saturation.kql')
          timeAggregation: 'Count'
          operator: 'GreaterThan'
          threshold: 0
          failingPeriods: {
            numberOfEvaluationPeriods: 1
            minFailingPeriodsToAlert: 1
          }
        }
      ]
    }
    autoMitigate: true
    actions: {
      actionGroups: actionGroups
    }
  }
}
