#!/usr/bin/env bash
# White box WB-01 .. WB-34: game systems, run inside the open Unity Editor.
#
# Needs: the Unity Editor open on this project (not in Play mode, scenes saved),
# the `unity` CLI, wrangler and node. Your own saves are backed up first and
# restored at the end, even if a test fails or you press Ctrl+C.
set -uo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../.." && pwd)"
PORT=8799
TMP="$(mktemp -d)"
PASS=0; FAIL=0

ev()   { unity command script eval --caller plugin --skill unity-cli --project-path "$ROOT" "$@" 2>&1; }
evf()  { ev --file "$1"; }
evc()  { ev --code "$1" | tail -1; }
state(){ evf "$HERE/acc_state.cs" | grep -o "STATE.*"; }
field(){ sed -nE "s/.* $2=([^ ]*).*/\1/p" <<<"$1"; }   # field "<state>" name
report(){ # id pass|fail text
  if [ "$2" = pass ]; then PASS=$((PASS+1)); printf '%s\tPASS\t%s\n' "$1" "$3"; else FAIL=$((FAIL+1)); printf '%s\tFAIL\t%s\n' "$1" "$3"; fi; }
tally(){ while IFS= read -r l; do echo "$l"; case "$l" in *$'\tPASS\t'*) PASS=$((PASS+1));; *$'\tFAIL\t'*) FAIL=$((FAIL+1));; esac; done; }
playing(){ [[ "$(evc 'return "P=" + UnityEditor.EditorApplication.isPlaying;')" == *P=True* ]]; }
wait_loaded(){ for _ in $(seq 1 60); do [[ "$(evc 'return "L=" + (PlayerSystem.Instance != null && PlayerSystem.Instance.IsPlayerDataLoaded && AccountSystem.Instance != null);')" == *L=True* ]] && return 0; sleep 2; done; return 1; }
wait_out(){ for _ in $(seq 1 ${2:-20}); do [[ "$(state)" == *"out=$1"* ]] && return 0; sleep 1; done; return 1; }
wait_stopped(){ for _ in $(seq 1 30); do playing || return 0; sleep 1; done; return 1; }
with_email(){ sed "s/__EMAIL__/$2/" "$HERE/$1" > "$TMP/$1"; evf "$TMP/$1"; }
start_play(){ evc 'UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>("Assets/_Game/04_Scenes/00_Boot.unity"); UnityEditor.EditorApplication.isPlaying = true; return "play";' >/dev/null; sleep 5; wait_loaded; }

# ---- preflight --------------------------------------------------------------
[[ "$(evc 'return "OK";')" == *OK* ]] || { echo "Unity Editor is not reachable. Open the project in Unity first."; exit 1; }
playing && { echo "The Editor is in Play mode. Stop it first."; exit 1; }
SAVES="$(evc 'return "PDP=" + UnityEngine.Application.persistentDataPath;' | sed 's/.*PDP=//')"
[ -d "$SAVES" ] || { echo "Save folder not found: $SAVES"; exit 1; }
cp -a "$SAVES" "$TMP/save_backup"
echo "Saves backed up from: $SAVES"

cleanup(){
  playing && { evc 'UnityEditor.EditorApplication.isPlaying = false; return "stop";' >/dev/null; wait_stopped; }
  evc 'UnityEditor.EditorPrefs.DeleteKey(AccountSystem.EditorServerOverrideKey); UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null; return "reset";' >/dev/null
  rm -rf "$SAVES" && cp -a "$TMP/save_backup" "$SAVES" && echo "Saves restored."
  [ -n "${WRANGLER:-}" ] && kill "$WRANGLER" 2>/dev/null
  rm -rf "$TMP"
}
trap cleanup EXIT

# ---- local server (same as run_worker_tests.sh) ----------------------------
( cd "$ROOT/payments/worker" && exec wrangler dev --local --port $PORT --persist-to "$TMP/kv" \
    --var AUTH_SECRET:wb-test-secret --var DEV_RETURN_CODE:true --var MIDTRANS_SERVER_KEY:wb-dummy-key >"$TMP/wrangler.log" 2>&1 ) &
WRANGLER=$!
for _ in $(seq 1 60); do curl -s "localhost:$PORT/health" >/dev/null && break; sleep 1; done

# ---- fresh save + Play mode -------------------------------------------------
find "$SAVES" -maxdepth 1 -name "*.json" -delete
evc "UnityEditor.EditorPrefs.SetString(AccountSystem.EditorServerOverrideKey, \"http://localhost:$PORT\"); return \"override\";" >/dev/null
start_play || { echo "Game did not finish booting."; exit 1; }

# ---- WB-01 .. WB-24 -----------------------------------------------------------
for f in u_damage u_gacha u_energy u_obj; do tally < <(evf "$HERE/$f.cs" | grep -E "^WB-"); done

# ---- WB-25 .. WB-34: AccountSystem -------------------------------------------
E1="wb-acc1-$(date +%s%N)@example.com"; E2="wb-acc2-$(date +%s%N)@example.com"

tally < <(with_email acc_1.cs "$E1" | grep -E "^WB-")                      # WB-27, starts login
wait_out "login1=" 20; s="$(state)"
[[ "$s" == *"login1=Uploaded"* && "$(field "$s" rev)" == 1 && "$(field "$s" dirty)" == False ]] \
  && report WB-28 pass "new account -> Uploaded, revision 1" || report WB-28 fail "$s"

out="$(evf "$HERE/acc_2.cs")"; tally < <(grep -E "^WB-" <<<"$out")         # WB-25
t1="$(sed -nE 's/.*T1=([0-9.]+).*/\1/p' <<<"$out")"; sleep 3
t2="$(evf "$HERE/acc_save_again.cs" | grep -o 'T2.*')"; sleep 7; s="$(state)"
b="$(sed -nE 's/.*before=([0-9.]+).*/\1/p' <<<"$t2")"; a="$(sed -nE 's/.*after=([0-9.]+).*/\1/p' <<<"$t2")"
awk -v t1="$t1" -v b="$b" -v a="$a" 'BEGIN{exit !(t1>4.9 && b<4 && a>4.9)}' && [ "$(field "$s" rev)" = 2 ] \
  && report WB-26 pass "upload in ${t1}s; 2nd save reset ${b}s -> ${a}s; one upload (revision 2)" || report WB-26 fail "T1=$t1 $t2 / $s"

TOKEN="$(evf "$HERE/acc_token.cs" | grep -oE 'TOK .*' | cut -c5-)"
curl -s -X PUT "localhost:$PORT/save" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"data":{"player":"{}"},"baseRevision":2,"summary":{"playerName":"other device"}}' >/dev/null
evf "$HERE/acc_coins.cs" >/dev/null; sleep 7; s1="$(state)"
evf "$HERE/acc_resolve_local.cs" >/dev/null; wait_out "resolveLocal=" 15; s2="$(state)"
[[ "$(field "$s1" conflict)" == True && "$(field "$s1" rev)" == 2 && "$(field "$s2" rev)" == 4 && "$(field "$s2" conflict)" == False ]] \
  && report WB-29 pass "409 -> conflict at revision 2; keep local -> revision 4" || report WB-29 fail "$s1 / $s2"

evf "$HERE/acc_offline.cs" >/dev/null; sleep 4; s1="$(state)"
evf "$HERE/acc_online.cs" >/dev/null; sleep 28; s2="$(state)"
awk -v u="$(field "$s1" uploadIn)" 'BEGIN{exit !(u>20 && u<=30)}' && [[ "$(field "$s1" dirty)" == True && "$(field "$s2" rev)" == 5 && "$(field "$s2" dirty)" == False ]] \
  && report WB-31 pass "offline -> retry in $(field "$s1" uploadIn)s; back online -> revision 5" || report WB-31 fail "$s1 / $s2"

evf "$HERE/acc_badtoken.cs" >/dev/null; wait_out "badTokenSync=" 15; s="$(state)"
[[ "$(field "$s" loggedIn)" == False && "$s" == *player* ]] \
  && report WB-30 pass "401 -> logged out, local files kept" || report WB-30 fail "$s"

with_email acc_login.cs "$E2" >/dev/null; wait_stopped
files="$(cd "$SAVES" && ls *.json 2>/dev/null | tr '\n' ' ')"
acct="$(python3 -c "import json,sys;a=json.load(open(sys.argv[1]));print(a['accountId'],a['ownerAccountId'],a['email'])" "$SAVES/account.json")"
read -r id owner mail <<<"$acct"
[[ "$id" == "$owner" && "$mail" == "$E2" ]] && report WB-32 pass "StartedFresh: owner = new account, game restarted" || report WB-32 fail "$acct"
[[ "$files" == "account.json " ]] && report WB-34 pass "only account.json left: $files" || report WB-34 fail "files: $files"

start_play || { echo "Game did not boot for WB-33."; exit 1; }
with_email acc_login.cs "$E1" >/dev/null; wait_stopped
acct="$(python3 -c "import json,sys;a=json.load(open(sys.argv[1]));print(a['ownerAccountId']==a['accountId'],a['syncedRevision'],a['email'])" "$SAVES/account.json")"
read -r same rev mail <<<"$acct"
[[ "$same" == True && "$rev" == 5 && "$mail" == "$E1" && -f "$SAVES/player.json" ]] \
  && report WB-33 pass "LoadedCloud: revision 5 written, owner = account 1" || report WB-33 fail "$acct"

echo; echo "$PASS passed, $FAIL failed"
[ "$FAIL" -eq 0 ]
