var BF = System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var es = EnergySystem.Instance;
var fE = typeof(EnergySystem).GetField("energy", BF); var fT = typeof(EnergySystem).GetField("lastRegenUtcTicks", BF);
var refresh = typeof(EnergySystem).GetMethod("RefreshEnergy", BF);
long iv = System.TimeSpan.FromMinutes(es.RecoveryIntervalMinutes).Ticks;
long now = System.DateTime.UtcNow.Ticks;
var sb = new System.Text.StringBuilder();
// WB-14
fE.SetValue(es, 120); fT.SetValue(es, now - 10*iv);
bool over = es.SpendEnergy(121); int afterOver = (int)fE.GetValue(es);
bool zero = es.SpendEnergy(0);
long t0 = System.DateTime.UtcNow.Ticks; bool ok = es.SpendEnergy(10); long tAfter = (long)fT.GetValue(es);
sb.AppendLine($"WB-14\t{(!over && afterOver==120 && !zero && ok && (int)fE.GetValue(es)==110 && tAfter>=t0?"PASS":"FAIL")}\tspend 121 of 120 -> {over} (energy {afterOver}); spend 0 -> {zero}; spend 10 at full -> {ok}, energy {(int)fE.GetValue(es)}, regen clock restarted={tAfter>=t0}");
// WB-15
now = System.DateTime.UtcNow.Ticks;
long start = now - 3*iv - iv/2;
fE.SetValue(es, 50); fT.SetValue(es, start); refresh.Invoke(es, null);
int e15 = (int)fE.GetValue(es); long t15 = (long)fT.GetValue(es);
sb.AppendLine($"WB-15\t{(e15==53 && t15==start+3*iv?"PASS":"FAIL")}\t50 energy, 3.5 intervals elapsed -> {e15}; clock advanced by exactly 3 intervals={t15==start+3*iv} (half interval kept)");
// WB-16
now = System.DateTime.UtcNow.Ticks;
fE.SetValue(es, 115); fT.SetValue(es, now - 100*iv); refresh.Invoke(es, null);
int e16 = (int)fE.GetValue(es);
sb.AppendLine($"WB-16\t{(e16==120?"PASS":"FAIL")}\t115 energy, 100 intervals elapsed -> {e16} (max {es.MaxEnergy})");
// WB-17
now = System.DateTime.UtcNow.Ticks;
fE.SetValue(es, 40); fT.SetValue(es, now + 10*iv); refresh.Invoke(es, null);
int e17 = (int)fE.GetValue(es); long t17 = (long)fT.GetValue(es);
sb.AppendLine($"WB-17\t{(e17==40 && t17<=System.DateTime.UtcNow.Ticks?"PASS":"FAIL")}\tlast regen 50 min in the future (clock moved back) -> energy {e17}, clock reset to now={t17<=System.DateTime.UtcNow.Ticks}");
// WB-18
fE.SetValue(es, 120); fT.SetValue(es, System.DateTime.UtcNow.Ticks); es.AddEnergy(30); int full = (int)fE.GetValue(es);
fE.SetValue(es, 100); es.AddEnergy(50); int clamp = (int)fE.GetValue(es);
fE.SetValue(es, 100); es.AddEnergy(-5); int neg = (int)fE.GetValue(es);
sb.AppendLine($"WB-18\t{(full==120&&clamp==120&&neg==100?"PASS":"FAIL")}\tadd 30 at 120 -> {full}; add 50 at 100 -> {clamp}; add -5 at 100 -> {neg}");
fE.SetValue(es, 120); fT.SetValue(es, System.DateTime.UtcNow.Ticks);
return sb.ToString();
