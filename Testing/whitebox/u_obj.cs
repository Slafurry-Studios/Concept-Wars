var BF = System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var os = ObjectiveSystem.Instance;
var data = (ObjectiveSaveData)typeof(ObjectiveSystem).GetField("data", BF).GetValue(os);
var getEntry = typeof(ObjectiveSystem).GetMethod("GetEntry", BF);
var roll = typeof(ObjectiveSystem).GetMethod("CheckRollover", BF);
var ws = typeof(ObjectiveSystem).GetMethod("WeekStart", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
System.Func<ObjectiveDefinition, ObjectiveProgressSaveData> E = d => (ObjectiveProgressSaveData)getEntry.Invoke(os, new object[]{ d });
ObjectiveDefinition Pick(ObjectivePeriod p) { foreach (var d in os.Database.Objectives) if (d!=null && d.period==p && !d.IsStateBased && d.type!=ObjectiveType.Login && d.type!=ObjectiveType.CompleteObjectives) return d; return null; }
var sb = new System.Text.StringBuilder();
// WB-19
System.Func<System.DateTime,System.DateTime> W = d => (System.DateTime)ws.Invoke(null, new object[]{ d });
var sun = new System.DateTime(2026,11,29,23,59,0); var mon = new System.DateTime(2026,11,30,0,0,0); var wed = new System.DateTime(2026,12,2,12,0,0); var y = new System.DateTime(2027,1,1);
bool p19 = W(sun)==new System.DateTime(2026,11,23) && W(mon)==mon && W(wed)==mon && W(y)==new System.DateTime(2026,12,28);
sb.AppendLine($"WB-19\t{(p19?"PASS":"FAIL")}\tSun 29-11 23:59 -> {W(sun):dd-MM}; Mon 30-11 00:00 -> {W(mon):dd-MM}; Wed 02-12 -> {W(wed):dd-MM}; Fri 01-01-2027 -> {W(y):dd-MM-yyyy}");
// Set progress on one objective per period
var d = Pick(ObjectivePeriod.Daily); var w = Pick(ObjectivePeriod.Weekly); var m = Pick(ObjectivePeriod.Monthly);
roll.Invoke(os, null);
foreach (var x in new[]{d,w,m}) { var e = E(x); e.progress = 1; e.claimed = true; }
// WB-20 daily rollover only
string today = data.dayKey;
data.dayKey = "2000-01-01"; roll.Invoke(os, null);
bool p20 = E(d).progress==0 && !E(d).claimed && E(w).progress==1 && E(w).claimed && E(m).progress==1 && data.dayKey==today;
sb.AppendLine($"WB-20\t{(p20?"PASS":"FAIL")}\tday key changed: daily '{d.id}' -> progress {E(d).progress} claimed {E(d).claimed}; weekly '{w.id}' kept {E(w).progress}/{E(w).claimed}; monthly '{m.id}' kept {E(m).progress}");
// WB-21 weekly then monthly
foreach (var x in new[]{d,w,m}) { var e = E(x); e.progress = 1; e.claimed = true; }
data.weekKey = "2000-01-03"; roll.Invoke(os, null);
bool wk = E(w).progress==0 && !E(w).claimed && E(m).progress==1 && E(d).progress==1;
data.monthKey = "2000-01"; roll.Invoke(os, null);
bool mo = E(m).progress==0 && !E(m).claimed;
sb.AppendLine($"WB-21\t{(wk&&mo?"PASS":"FAIL")}\tweek key changed: weekly reset={wk}, monthly and daily untouched; month key changed: monthly reset={mo}");
// WB-22 login once per day
ObjectiveDefinition login = null; foreach (var x in os.Database.Objectives) if (x!=null && x.type==ObjectiveType.Login && x.target>1) { login = x; break; }
if (login == null) foreach (var x in os.Database.Objectives) if (x!=null && x.type==ObjectiveType.Login) { login = x; break; }
var le = E(login); le.progress = 0; le.claimed = false;
data.lastLoginDay = "2000-01-01"; roll.Invoke(os, null); int l1 = le.progress; roll.Invoke(os, null); roll.Invoke(os, null); int l2 = E(login).progress;
sb.AppendLine($"WB-22\t{(l1==1&&l2==1?"PASS":"FAIL")}\t'{login.id}' ({login.period}, target {login.target}): new day -> {l1}; 2 more checks same day -> {l2}");
// WB-23 report caps / ignores claimed / state-based
var c = Pick(ObjectivePeriod.Daily); var ce = E(c); ce.progress = 0; ce.claimed = false;
os.Report(c.type, c.target + 50); int capped = E(c).progress;
E(c).claimed = true; E(c).progress = 0; os.Report(c.type, 1); int claimedP = E(c).progress;
ObjectiveDefinition st = null; foreach (var x in os.Database.Objectives) if (x!=null && x.IsStateBased) { st = x; break; }
int stBefore = E(st).progress; os.Report(st.type, 5); int stAfter = E(st).progress;
os.Report(c.type, 0);
sb.AppendLine($"WB-23\t{(capped==c.target && claimedP==0 && stAfter==stBefore?"PASS":"FAIL")}\t'{c.id}' report target+50 -> {capped}/{c.target}; claimed one ignores report -> {claimedP}; state-based '{st.id}' unchanged by Report ({stBefore}->{stAfter})");
// WB-24 claim twice
var ce2 = E(c); ce2.claimed = false; ce2.progress = c.target;
bool first = os.Claim(c, false); bool second = os.Claim(c, false);
var notDone = Pick(ObjectivePeriod.Weekly); E(notDone).progress = 0; E(notDone).claimed = false; bool early = os.Claim(notDone, false);
sb.AppendLine($"WB-24\t{(first && !second && !early?"PASS":"FAIL")}\tclaim complete '{c.id}' -> {first}; claim again -> {second}; claim incomplete '{notDone.id}' -> {early}");
return sb.ToString();
