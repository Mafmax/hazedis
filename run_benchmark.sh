#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ROOT_DIR"

echo "[hazedis] Starting Docker services..."
docker compose up -d

if [ "$#" -gt 0 ]; then
  BENCH_ARGS=("$@")
else
  BENCH_ARGS=(--file load.json --files payloads/payload-small.json,payloads/payload-medium.json,payloads/payload-large.json --redis localhost:6379 --hazelcast-addresses localhost:5701)
fi

echo "[hazedis] Running BenchmarkDotNet suite..."
dotnet run --configuration Release \
  --project src/Hazedis.Benchmarks/Hazedis.Benchmarks.csproj \
  -- "${BENCH_ARGS[@]}"

echo "[hazedis] Benchmark completed."
