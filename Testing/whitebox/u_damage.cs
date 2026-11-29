var A = CharacterType.ABSTRACT; var Si = CharacterType.SIMPLE; var Sp = CharacterType.SPECIAL; var P = CharacterType.PRIMORDIAL; var N = CharacterType.ANOMALY;
var types = new[] { A, Si, Sp, P, N };
var sb = new System.Text.StringBuilder();
System.Func<CharacterType, CharacterType, float> m = CounterMechanics.GetMultiplier;
bool w1 = m(A,Si)==2f && m(Si,Sp)==2f && m(Sp,A)==2f;
sb.AppendLine($"WB-01\t{(w1?"PASS":"FAIL")}\tABS>SIM={m(A,Si)}, SIM>SPE={m(Si,Sp)}, SPE>ABS={m(Sp,A)}");
bool w2 = m(Si,A)==0.4f && m(Sp,Si)==0.4f && m(A,Sp)==0.4f;
sb.AppendLine($"WB-02\t{(w2?"PASS":"FAIL")}\tSIM>ABS={m(Si,A)}, SPE>SIM={m(Sp,Si)}, ABS>SPE={m(A,Sp)}");
bool w3 = m(P,N)==0.4f && m(N,P)==0.4f;
sb.AppendLine($"WB-03\t{(w3?"PASS":"FAIL")}\tPRI>ANO={m(P,N)}, ANO>PRI={m(N,P)}");
int neutral = 0, bad = 0; var badList = new System.Collections.Generic.List<string>();
foreach (var a in types) foreach (var t in types) {
  bool special = (a==A&&t==Si)||(a==Si&&t==Sp)||(a==Sp&&t==A)||(a==Si&&t==A)||(a==Sp&&t==Si)||(a==A&&t==Sp)||(a==P&&t==N)||(a==N&&t==P);
  if (special) continue;
  if (m(a,t)==1f) neutral++; else { bad++; badList.Add(a+">"+t+"="+m(a,t)); }
}
sb.AppendLine($"WB-04\t{(bad==0&&neutral==17?"PASS":"FAIL")}\t{neutral}/17 remaining pairs of the 5x5 matrix = 1.0 {string.Join(",", badList)}");
float n1 = CounterMechanics.GetMultiplier((CharacterType?)null, (CharacterType?)Si), n2 = CounterMechanics.GetMultiplier((CharacterType?)A, (CharacterType?)null), n3 = CounterMechanics.GetMultiplier((CharacterType?)A, (CharacterType?)Si);
sb.AppendLine($"WB-05\t{(n1==1f&&n2==1f&&n3==2f?"PASS":"FAIL")}\tnull attacker={n1}, null target={n2}, both set ABS>SIM={n3}");
// WB-06 EnemyStatMultiplier
var mi = typeof(EnemyDataBinder).GetMethod("ResolveEnemyStatMultiplier", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
float none = (float)mi.Invoke(null, null);
var lv = LevelSystem.Instance;
var prop = typeof(LevelSystem).GetProperty("CurrentLevel");
var level = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelData>(UnityEditor.AssetDatabase.GUIDToAssetPath(UnityEditor.AssetDatabase.FindAssets("t:LevelData", new[]{"Assets/_Game/01_Objects/Data/06_Level/Stages"})[0]));
var f = typeof(LevelData).GetField("enemyStatMultiplier", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
float orig = (float)f.GetValue(level);
System.Reflection.FieldInfo backing = null;
foreach (var fi in typeof(LevelSystem).GetFields(System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)) if (fi.FieldType == typeof(LevelData)) { backing = fi; break; }
string r6;
if (backing == null) r6 = "no LevelData field on LevelSystem";
else {
  var prev = backing.GetValue(lv);
  backing.SetValue(lv, level);
  float withLevel = (float)mi.Invoke(null, null);
  f.SetValue(level, 0f);
  float clamped = (float)mi.Invoke(null, null);
  f.SetValue(level, orig);
  backing.SetValue(lv, prev);
  r6 = $"{((none==1f && withLevel==orig && clamped==0.01f)?"PASS":"FAIL")}\tno level={none}; {level.name} ({backing.Name})={withLevel} (asset {orig}); multiplier 0 -> {clamped}";
}
sb.AppendLine("WB-06\t" + r6);
return sb.ToString();
