#!/usr/bin/env bash
set -euo pipefail

echo "=== InfoTrack Solicitor Prospecting ==="

echo "[1/4] Restoring .NET packages..."
dotnet restore --verbosity quiet

echo "[2/4] Building .NET solution..."
dotnet build --verbosity quiet --no-restore

echo "[3/4] Installing client dependencies..."
(cd client && npm install --silent)

echo "[4/4] Starting servers..."
echo "  API:  http://localhost:5001"
echo "  SPA:  http://localhost:5173"
echo ""

dotnet run --project src/InfoTrack.Api --no-build --urls "http://localhost:5001" &
API_PID=$!

(cd client && npx vite --port 5173) &
VITE_PID=$!

trap "kill $API_PID $VITE_PID 2>/dev/null" EXIT INT TERM

wait
