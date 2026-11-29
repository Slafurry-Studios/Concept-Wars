#!/usr/bin/env bash
# White box WB-35 .. WB-46: the Cloudflare Worker (payments/worker), run locally.
# Starts `wrangler dev` with test-only values and a throwaway KV, seeds 4 test
# orders, runs worker_tests.mjs, then stops the server. Production is never touched.
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../.." && pwd)"
PORT=8799
KV="$(mktemp -d)"
LOG="$KV/wrangler.log"

cd "$ROOT/payments/worker"
wrangler dev --local --port $PORT --persist-to "$KV" \
  --var AUTH_SECRET:wb-test-secret --var DEV_RETURN_CODE:true --var MIDTRANS_SERVER_KEY:wb-dummy-key \
  >"$LOG" 2>&1 &
WRANGLER=$!
trap 'kill $WRANGLER 2>/dev/null || true; rm -rf "$KV"' EXIT

for _ in $(seq 1 60); do curl -s "localhost:$PORT/health" >/dev/null && break; sleep 1; done
curl -s "localhost:$PORT/health" >/dev/null || { echo "Worker did not start, see $LOG"; exit 1; }

# a = paid, b = pending, c = failed, d = pending
for o in a:paid b:pending c:failed d:pending; do
  id="${o%%:*}"; st="${o##*:}"
  wrangler kv key put --local --preview --persist-to "$KV" --binding ORDERS "order:cw-wbtest0000$id" \
    "{\"orderId\":\"cw-wbtest0000$id\",\"productId\":\"gems_300\",\"playerId\":\"wbplayer01\",\"amount\":15000,\"status\":\"$st\",\"createdAt\":1}" >/dev/null 2>&1
done

WB_BASE="http://localhost:$PORT" node "$HERE/worker_tests.mjs" | grep -E "^WB-|passed"
