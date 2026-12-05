(function () {
  'use strict';

  function nullIfZero(value) {
    if (value === undefined || value === null) {
      return null;
    }
    return value > 0 ? value : null;
  }

  function collect() {
    var body = {
      Route: window.location.pathname,
      TtfbMs: null,
      DomContentLoadedMs: null,
      LoadMs: null,
      LcpMs: null,
      Cls: null
    };
    try {
      var nav = performance.getEntriesByType('navigation')[0];
      if (nav) {
        body.TtfbMs = nullIfZero(nav.responseStart);
        body.DomContentLoadedMs = nullIfZero(nav.domContentLoadedEventEnd);
        body.LoadMs = nullIfZero(nav.loadEventEnd);
      }
      if (typeof PerformanceObserver === 'function') {
        var lcpValues = [];
        try {
          new PerformanceObserver(function (list) {
            var entries = list.getEntries();
            for (var i = 0; i < entries.length; i++) {
              lcpValues.push(entries[i].startTime);
            }
          }).observe({ type: 'largest-contentful-paint', buffered: true });
        } catch (e) { }
        body.LcpMs = lcpValues.length > 0 ? Math.max.apply(null, lcpValues) : null;
        var clsSum = 0;
        try {
          new PerformanceObserver(function (list) {
            var entries = list.getEntries();
            for (var i = 0; i < entries.length; i++) {
              if (!entries[i].hadRecentInput) {
                clsSum += entries[i].value;
              }
            }
          }).observe({ type: 'layout-shift', buffered: true });
        } catch (e) { }
        body.Cls = clsSum > 0 ? clsSum : null;
      }
    } catch (e) { }
    return body;
  }

  var sent = false;

  function send() {
    if (sent) {
      return;
    }
    sent = true;
    try {
      if (!navigator.sendBeacon) {
        return;
      }
      navigator.sendBeacon('/_rum', new Blob([JSON.stringify(collect())], { type: 'application/json' }));
    } catch (e) { }
  }

  try {
    window.churchBulletinRum = { collect: collect };
    window.addEventListener('load', function () {
      setTimeout(send, 3000);
    });
  } catch (e) { }
})();
