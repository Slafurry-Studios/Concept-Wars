import crypto from "node:crypto";
const B = process.env.WB_BASE || "http://localhost:8799";
const KEY = "wb-dummy-key";
const out = [];
const rec = (id, pass, observed) => { out.push({ id, pass, observed }); console.log(`${id}\t${pass ? "PASS" : "FAIL"}\t${observed}`); };
const call = async (method, path, body, headers = {}) => {
  const r = await fetch(B + path, { method, headers: { "Content-Type": "application/json", ...headers }, body: body === undefined ? undefined : (typeof body === "string" ? body : JSON.stringify(body)) });
  let j = null; const t = await r.text(); try { j = JSON.parse(t); } catch {}
  return { s: r.status, j, h: r.headers, t };
};
const sig = (o, c, g) => crypto.createHash("sha512").update(o + c + g + KEY).digest("hex");

// WB-35 CORS
{
  const a = await call("OPTIONS", "/health", undefined, { Origin: "https://html-classic.itch.zone" });
  const b = await call("OPTIONS", "/health", undefined, { Origin: "https://evil.example.com" });
  const ao = a.h.get("access-control-allow-origin"), bo = b.h.get("access-control-allow-origin");
  rec("WB-35", ao === "https://html-classic.itch.zone" && !bo, `itch.zone -> ${ao}; evil.example.com -> ${bo ?? "(no header)"}`);
}
// WB-36 createOrder validation
{
  const a = await call("POST", "/orders", { productId: "gems_300", playerId: "x" });
  const b = await call("POST", "/orders", { productId: "gems_999999", playerId: "wbplayer01" });
  rec("WB-36", a.s === 400 && a.j?.error === "invalid_player" && b.s === 400 && b.j?.error === "unknown_product", `short playerId -> ${a.s} ${a.j?.error}; unknown product -> ${b.s} ${b.j?.error}`);
}
// WB-37 bad signature
{
  const r = await call("POST", "/midtrans/notify", { order_id: "cw-wbtest0000d", status_code: "200", gross_amount: "15000.00", transaction_status: "settlement", signature_key: "deadbeef" });
  const g = await call("GET", "/orders/cw-wbtest0000d?playerId=wbplayer01");
  rec("WB-37", r.s === 401 && r.j?.error === "invalid_signature" && g.j?.status === "pending", `notify -> ${r.s} ${r.j?.error}; order still ${g.j?.status}`);
}
// WB-38 valid settlement -> paid
{
  const n = { order_id: "cw-wbtest0000d", status_code: "200", gross_amount: "15000.00", transaction_status: "settlement", payment_type: "qris" };
  n.signature_key = sig(n.order_id, n.status_code, n.gross_amount);
  const r = await call("POST", "/midtrans/notify", n);
  const g = await call("GET", "/orders/cw-wbtest0000d?playerId=wbplayer01");
  rec("WB-38", r.s === 200 && g.j?.status === "paid", `notify -> ${r.s}; order status -> ${g.j?.status}`);
}
// WB-39 amount mismatch -> failed
{
  const n = { order_id: "cw-wbtest0000b", status_code: "200", gross_amount: "1000.00", transaction_status: "settlement" };
  n.signature_key = sig(n.order_id, n.status_code, n.gross_amount);
  const r = await call("POST", "/midtrans/notify", n);
  const g = await call("GET", "/orders/cw-wbtest0000b?playerId=wbplayer01");
  rec("WB-39", r.s === 200 && g.j?.status === "failed", `paid 1000 for a 15000 order -> status ${g.j?.status}`);
}
// WB-40 claim once, then 409
{
  const a = await call("POST", "/orders/cw-wbtest0000a/claim", { playerId: "wbplayer01" });
  const b = await call("POST", "/orders/cw-wbtest0000a/claim", { playerId: "wbplayer01" });
  rec("WB-40", a.s === 200 && a.j?.status === "claimed" && b.s === 409 && b.j?.alreadyClaimed === true, `1st claim -> ${a.s} ${a.j?.status}; 2nd -> ${b.s} alreadyClaimed=${b.j?.alreadyClaimed}`);
}
// WB-41 not paid / wrong player
{
  const a = await call("POST", "/orders/cw-wbtest0000c/claim", { playerId: "wbplayer01" });
  const b = await call("POST", "/orders/cw-wbtest0000d/claim", { playerId: "someoneelse1" });
  rec("WB-41", a.s === 409 && a.j?.error === "not_paid" && b.s === 404, `failed order claim -> ${a.s} ${a.j?.error}; wrong playerId -> ${b.s} ${b.j?.error}`);
}
// WB-42 throttle
const email = `wb${Date.now()}@example.com`;
let code;
{
  const a = await call("POST", "/auth/request", { email });
  code = a.j?.devCode;
  const b = await call("POST", "/auth/request", { email });
  rec("WB-42", a.s === 200 && b.s === 429 && b.j?.error === "too_soon", `1st request -> ${a.s}; 2nd within 60 s -> ${b.s} ${b.j?.error}`);
}
// WB-43 wrong code x5 -> expired
{
  const wrong = code === "000000" ? "111111" : "000000";
  const seen = [];
  for (let i = 0; i < 5; i++) { const r = await call("POST", "/auth/verify", { email, code: wrong }); seen.push(`${r.s}:${r.j?.error}${r.j?.attemptsLeft !== undefined ? "(" + r.j.attemptsLeft + ")" : ""}`); }
  const after = await call("POST", "/auth/verify", { email, code });
  rec("WB-43", seen[3].includes("wrong_code(1)") && seen[4].includes("code_expired") && after.j?.error === "code_expired", `5 wrong tries: ${seen.join(", ")}; correct code afterwards -> ${after.j?.error}`);
}
// Get a real session for the save tests
const email2 = `wb${Date.now()}b@example.com`;
const rq = await call("POST", "/auth/request", { email: email2 });
const vf = await call("POST", "/auth/verify", { email: email2, code: rq.j?.devCode });
const token = vf.j?.token;
const auth = { Authorization: "Bearer " + token };
// WB-44 tampered / expired token
{
  const [body, s] = token.split(".");
  const payload = JSON.parse(Buffer.from(body, "base64url").toString());
  const forged = Buffer.from(JSON.stringify({ ...payload, sub: "acc_someoneelse" })).toString("base64url") + "." + s;
  const expiredBody = Buffer.from(JSON.stringify({ ...payload, exp: Date.now() - 1000 })).toString("base64url");
  const expiredSig = crypto.createHmac("sha256", "wb-test-secret").update(expiredBody).digest("base64url");
  const ok = await call("GET", "/auth/me", undefined, auth);
  const a = await call("GET", "/auth/me", undefined, { Authorization: "Bearer " + forged });
  const b = await call("GET", "/auth/me", undefined, { Authorization: "Bearer " + expiredBody + "." + expiredSig });
  rec("WB-44", ok.s === 200 && a.s === 401 && b.s === 401, `valid -> ${ok.s}; forged sub -> ${a.s}; expired (signed) -> ${b.s}`);
}
// WB-45 revision conflict + force
{
  const g0 = await call("GET", "/save", undefined, auth);
  const p1 = await call("PUT", "/save", { data: { player: "{}" }, baseRevision: 0 }, auth);
  const p2 = await call("PUT", "/save", { data: { player: "{}" }, baseRevision: 0 }, auth);
  const p3 = await call("PUT", "/save", { data: { player: "{}" }, baseRevision: 0, force: true }, auth);
  rec("WB-45", g0.s === 404 && p1.s === 200 && p1.j?.revision === 1 && p2.s === 409 && p2.j?.revision === 1 && p3.s === 200 && p3.j?.revision === 2,
    `no save -> ${g0.s}; PUT base 0 -> ${p1.s} rev ${p1.j?.revision}; PUT base 0 again -> ${p2.s} ${p2.j?.error}; force -> ${p3.s} rev ${p3.j?.revision}`);
}
// WB-46 too large
{
  const big = JSON.stringify({ data: { player: "x".repeat(1024 * 1024) }, baseRevision: 2 });
  const r = await call("PUT", "/save", big, auth);
  const g = await call("GET", "/save", undefined, auth);
  rec("WB-46", r.s === 413 && g.j?.revision === 2, `1 MB+ body -> ${r.s} ${r.j?.error}; cloud still rev ${g.j?.revision}`);
}
const failed = out.filter((r) => !r.pass).length;
console.log(`\n${out.length - failed}/${out.length} passed`);
process.exitCode = failed ? 1 : 0;
