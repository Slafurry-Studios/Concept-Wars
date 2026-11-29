# White box tests

These scripts produced the **Observed** column of the *White Box* sheet in
[`../ConceptWars_Testing.xlsx`](../ConceptWars_Testing.xlsx). Each one prints
`WB-xx  PASS|FAIL  <what it saw>` and ends with a pass count.

| Runner | Cases | Needs | Time |
|---|---|---|---|
| `run_worker_tests.sh` | WB-35 – WB-46 (Worker) | `wrangler`, `node` | ~15 s |
| `run_unity_tests.sh` | WB-01 – WB-34 (game systems) | Unity Editor open on this project, `unity` CLI, `wrangler`, `node`, `python3` | ~3 min |

WB-47 – WB-51 can't be scripted: they need a Midtrans sandbox key, a real
email or a WebGL build in Brave, so they are tested by hand (see their
*Scenario* and *Expected Result* in the sheet).

## Run

From the repository root:

```bash
Testing/whitebox/run_worker_tests.sh
```

```bash
Testing/whitebox/run_unity_tests.sh
```

Each runner exits with code 0 only when every case passes.

## What the runners do (and don't touch)

- **Server:** a local `wrangler dev` on port 8799 with test-only values
  (`AUTH_SECRET=wb-test-secret`, `DEV_RETURN_CODE=true` so login codes come
  back in the response, and a dummy `MIDTRANS_SERVER_KEY`). It uses a
  throwaway KV in a temp folder that is deleted afterwards. **The production
  Worker and its KV are never called.**
- **Worker orders:** four test orders (`cw-wbtest0000a…d`) are written
  straight into the throwaway KV. Creating a real order needs a Midtrans
  sandbox key (WB-47).
- **Unity:**
  - Your saves in `Application.persistentDataPath` are backed up first and
    restored at the end, even after a failure or Ctrl+C.
  - The game is pointed at the local server through the
    `ConceptWars.AccountServerOverride` EditorPref.
  - It plays from `00_Boot`.
  - Afterwards the override is removed, the Play mode start scene is reset,
    and Play mode is stopped.
- **Before running the Unity runner:** stop Play mode and save your scenes,
  and don't use the Editor while it runs.
- **Play mode stops twice during the account tests:** WB-32 and WB-33 log in
  across accounts, which restarts the game. That's expected.

## Files

| File | Used for |
|---|---|
| `worker_tests.mjs` | WB-35 – WB-46 HTTP calls (`WB_BASE` env var sets the server, default `http://localhost:8799`) |
| `u_damage.cs` | WB-01 – WB-06 |
| `u_gacha.cs` | WB-07 – WB-13 (spends and grants gems on the test save) |
| `u_energy.cs` | WB-14 – WB-18 |
| `u_obj.cs` | WB-19 – WB-24 |
| `acc_*.cs` | WB-25 – WB-34, one step of the account flow each; `acc_state.cs` prints the AccountSystem state the runner checks |

Every `.cs` file is a `unity command script eval` snippet, run inside the
open Editor. To run one on its own (in Play mode):

```bash
unity command script eval --caller plugin --skill unity-cli --project-path "$PWD" --file Testing/whitebox/u_damage.cs
```
