var BF = System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var gs = GachaSystem.Instance;
var g = UnityEditor.AssetDatabase.LoadAssetAtPath<GachaData>("Assets/_Game/01_Objects/Data/07_Gacha/Gacha_1.asset");
var sb = new System.Text.StringBuilder();
// WB-07
var cost = typeof(GachaSystem).GetMethod("CalculateCost", BF);
var df = typeof(GachaData).GetField("gachaDiscount", BF);
float od = (float)df.GetValue(g);
System.Func<float,int,int> C = (d,n) => { df.SetValue(g, d); return (int)cost.Invoke(gs, new object[]{ g, n }); };
int c0 = C(0,10), c10 = C(10,10), c150 = C(150,10), cneg = C(-20,1), cbig = C(0,int.MaxValue), c33 = C(33.3f,1);
df.SetValue(g, od);
int baseCost = g.GachaCost;
long exp33 = (long)System.Math.Round(baseCost * (1 - 0.333), System.MidpointRounding.AwayFromZero);
bool p7 = c0==baseCost*10 && c10==(int)System.Math.Round(baseCost*10*0.9) && c150==0 && cneg==baseCost && cbig==int.MaxValue;
sb.AppendLine($"WB-07\t{(p7?"PASS":"FAIL")}\tcost {baseCost}: 10x 0%={c0}, 10x 10%={c10}, 10x 150% (clamped 100)={c150}, 1x -20% (clamped 0)={cneg}, int.Max pulls={cbig}, 1x 33.3%={c33} (expect {exp33})");
// WB-08
var roll = typeof(GachaSystem).GetMethod("RollRarity", BF);
var counts = new System.Collections.Generic.Dictionary<RewardRarity,int>();
int R = 200000;
for (int i=0;i<R;i++){ var r=(RewardRarity)roll.Invoke(gs,new object[]{g}); counts[r]=counts.TryGetValue(r,out var c)?c+1:1; }
System.Func<RewardRarity,float> pct = r => counts.TryGetValue(r,out var c)? 100f*c/R : 0f;
float[] want = { g.NRate, g.RRate, g.SRRate, 100f - g.NRate - g.RRate - g.SRRate };
float[] got = { pct(RewardRarity.N), pct(RewardRarity.R), pct(RewardRarity.SR), pct(RewardRarity.UR) };
bool p8 = true; for (int i=0;i<4;i++) if (System.Math.Abs(want[i]-got[i])>0.5f) p8=false;
sb.AppendLine($"WB-08\t{(p8?"PASS":"FAIL")}\t{R} rolls: N {got[0]:0.00}% (rate {want[0]}), R {got[1]:0.00}% ({want[1]}), SR {got[2]:0.00}% ({want[2]}), UR {got[3]:0.00}% ({want[3]}); tolerance 0.5 pp. URRate field={g.URRate}");
// WB-09 hard pity
var rr = typeof(GachaSystem).GetMethod("RollReward", BF);
object[] args = { g, g.PityThreshold - 1 };
var res = (GachaPullResult)rr.Invoke(gs, args);
bool p9 = res.WasPity && res.Rarity == g.PityRarity && (int)args[1] == 0;
sb.AppendLine($"WB-09\t{(p9?"PASS":"FAIL")}\tpity {g.PityThreshold-1} -> pull #{g.PityThreshold}: WasPity={res.WasPity}, rarity={res.Rarity} (pity rarity {g.PityRarity}), counter after={(int)args[1]}");
// WB-10 natural reset
int tries=0; bool found=false; int after=-1;
while (tries<100000 && !found){ object[] a = { g, 1 }; var x=(GachaPullResult)rr.Invoke(gs,a); tries++; if(!x.WasPity && x.Rarity==g.PityRarity){found=true; after=(int)a[1];} }
sb.AppendLine($"WB-10\t{(found&&after==0?"PASS":"FAIL")}\tnatural {g.PityRarity} after {tries} rolls (counter started at 1): counter after={after}");
// WB-11 not enough gems
var cur = CurrencySystem.Instance;
cur.SpendGems(cur.Gems);
int pityBefore = gs.GetPityCount(g.GachaId);
bool ok11 = gs.Pull(g, 1, false, out var r11);
sb.AppendLine($"WB-11\t{(!ok11 && cur.Gems==0 && gs.GetPityCount(g.GachaId)==pityBefore && r11.Length==0?"PASS":"FAIL")}\tgems 0: Pull returned {ok11}, gems {cur.Gems}, pity {pityBefore}->{gs.GetPityCount(g.GachaId)}, results {r11.Length}");
// WB-12 / WB-13
var ps = PlayerSystem.Instance;
int dupChecked=0, dupWrong=0, pityWrong=0, batches=0, dups=0;
for (int b=0;b<15;b++){
  cur.AddGems(1000000);
  var ownedBefore = new System.Collections.Generic.HashSet<string>();
  foreach (var cd in UnityEditor.AssetDatabase.FindAssets("t:CharacterData")) { var c = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterData>(UnityEditor.AssetDatabase.GUIDToAssetPath(cd)); if (c!=null && ps.IsCharacterOwned(c)) ownedBefore.Add(c.CharacterId); }
  int p0 = gs.GetPityCount(g.GachaId);
  if (!gs.Pull(g, g.MultiPullCount, false, out var rs)) continue;
  batches++;
  var seen = new System.Collections.Generic.HashSet<string>();
  int expPity = p0;
  foreach (var x in rs){
    if (x.Reward is CharacterData ch){ bool shouldDup = ownedBefore.Contains(ch.CharacterId) || !seen.Add(ch.CharacterId); dupChecked++; if (shouldDup) dups++; if (shouldDup != x.IsDuplicate) dupWrong++; }
    expPity = (x.WasPity || x.Rarity == g.PityRarity) ? 0 : expPity + 1;
  }
  if (gs.GetPityCount(g.GachaId) != expPity) pityWrong++;
}
sb.AppendLine($"WB-12\t{(dupChecked>0&&dupWrong==0&&dups>0?"PASS":"FAIL")}\t{batches} x{g.MultiPullCount} pulls: {dupChecked} character results, {dups} expected duplicates, {dupWrong} mismatches");
sb.AppendLine($"WB-13\t{(batches>0&&pityWrong==0?"PASS":"FAIL")}\tsaved pity matched the recomputed counter in {batches-pityWrong}/{batches} batches (and stayed unchanged on the failed pull in WB-11)");
return sb.ToString();
