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

set "ARGS=%*"
if "%ARGS%"=="" set "ARGS=--file load.json --files payloads/payload-small.json,payloads/payload-medium.json,payloads/payload-large.json --redis localhost:6379 --hazelcast-addresses localhost:5701"

echo [hazedis] Running BenchmarkDotNet suite...
dotnet run --configuration Release ^
  --project src\Hazedis.Benchmarks\Hazedis.Benchmarks.csproj ^
  -- %ARGS%
if errorlevel 1 (
    echo [hazedis] Benchmark failed.
    exit /b 1
)

echo [hazedis] Benchmark completed.
endlocal
