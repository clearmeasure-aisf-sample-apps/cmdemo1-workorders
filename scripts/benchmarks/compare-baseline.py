#!/usr/bin/env python3
"""Compare BenchmarkDotNet results against a stored baseline and gate on a percentage threshold.

Usage:
    python3 scripts/benchmarks/compare-baseline.py \
        --baseline docs/verification/benchmark-baseline.json \
        --results-dir BenchmarkDotNet.Artifacts/results \
        --threshold 0.20 \
        [--write-baseline]

Reads every *-report-full-compressed.json in the results directory, builds a map
{FullName: Mean (ns)}, compares it to the baseline map, prints a table, and exits 1 if any
current Mean exceeds baseline * (1 + threshold). Current benchmarks missing from the baseline
are reported as NEW, not failures. --write-baseline writes the current map (sorted keys,
indent 2) as the new baseline file.
"""

import argparse
import glob
import json
import os


def parse_args():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--baseline",
        default="docs/verification/benchmark-baseline.json",
        help="Path to the baseline JSON file ({FullName: Mean}).",
    )
    parser.add_argument(
        "--results-dir",
        default="BenchmarkDotNet.Artifacts/results",
        help="Directory containing *-report-full-compressed.json reports.",
    )
    parser.add_argument(
        "--threshold",
        type=float,
        default=0.20,
        help="Regression threshold as a fraction (0.20 == 20%%).",
    )
    parser.add_argument(
        "--write-baseline",
        action="store_true",
        help="Write the current results map as the new baseline file.",
    )
    return parser.parse_args()


def build_current(results_dir):
    """Read every compressed report and build {FullName: Mean (ns)}."""
    pattern = os.path.join(results_dir, "*-report-full-compressed.json")
    mapping = {}
    for path in sorted(glob.glob(pattern)):
        with open(path, encoding="utf-8") as file:
            report = json.load(file)
        for benchmark in report.get("Benchmarks", []):
            full_name = benchmark.get("FullName")
            statistics = benchmark.get("Statistics", {})
            mean = statistics.get("Mean")
            if full_name is None or mean is None:
                continue
            mapping[full_name] = float(mean)
    return mapping


def load_baseline(path):
    if not os.path.exists(path):
        return {}
    with open(path, encoding="utf-8") as file:
        return {key: float(value) for key, value in json.load(file).items()}


def write_baseline(path, mapping):
    with open(path, "w", encoding="utf-8") as file:
        json.dump(dict(sorted(mapping.items())), file, indent=2)
        file.write("\n")


def main():
    args = parse_args()
    current = build_current(args.results_dir)
    baseline = load_baseline(args.baseline)

    names = sorted(set(current) | set(baseline))
    print(f"{'Benchmark':<60} {'Baseline':>14} {'Current':>14} {'Change':>8}  Status")
    regressions = 0
    for name in names:
        if name not in baseline:
            print(f"{name:<60} {'-':>14} {current.get(name, 0):>14.0f} {'-':>8}  NEW")
            continue
        if name not in current:
            print(f"{name:<60} {baseline[name]:>14.0f} {'-':>14} {'-':>8}  MISSING")
            continue
        baseline_mean = baseline[name]
        current_mean = current[name]
        change = (current_mean - baseline_mean) / baseline_mean
        status = "OK"
        if change > args.threshold:
            status = "REGRESSION"
            regressions += 1
        print(f"{name:<60} {baseline_mean:>14.0f} {current_mean:>14.0f} {change:>8.1%}  {status}")

    if args.write_baseline:
        write_baseline(args.baseline, current)
        print(f"Baseline written to {args.baseline}")

    if regressions:
        print(f"{regressions} regression(s) above the {args.threshold:.0%} threshold.")
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
