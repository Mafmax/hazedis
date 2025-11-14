@echo off
setlocal enabledelayedexpansion

set "ROOT_DIR=%~dp0"
cd /d "%ROOT_DIR%"

echo [hazedis] Starting Docker services...
docker compose up -d
if errorlevel 1 (
    echo [hazedis] Failed to start Docker services.
    exit /b 1
)

echo [hazedis] Running BenchmarkDotNet suite...
dotnet run --configuration Release ^
  --project src\Hazedis.Benchmarks\Hazedis.Benchmarks.csproj ^
  -- --file load.json --redis localhost:6379 --hazelcast-addresses localhost:5701
if errorlevel 1 (
    echo [hazedis] Benchmark failed.
    exit /b 1
)

echo [hazedis] Benchmark completed.
endlocal
