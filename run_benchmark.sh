#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ROOT_DIR"

echo "[hazedis] Starting Docker services..."
docker compose up -d

echo "[hazedis] Running BenchmarkDotNet suite..."
dotnet run --configuration Release \
  --project src/Hazedis.Benchmarks/Hazedis.Benchmarks.csproj \
  -- --file load.json --redis localhost:6379 --hazelcast-addresses localhost:5701

echo "[hazedis] Benchmark completed."
