// WB-27 guest save is ignored
var BF = System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var a = AccountSystem.Instance;
typeof(AccountSystem).GetMethod("HandleSaved", BF).Invoke(a, new object[]{ "player" });
CurrencySystem.Instance.AddCoins(1);
float up = (float)typeof(AccountSystem).GetField("uploadAt", BF).GetValue(a);
var d = (AccountSaveData)typeof(AccountSystem).GetField("data", BF).GetValue(a);
string r = $"WB-27\t{(up<0 && !d.localDirty && !a.IsLoggedIn ? "PASS":"FAIL")}\tguest: player and currency saved -> uploadAt {(up<0?"not scheduled":up.ToString())}, localDirty {d.localDirty}";
// Start login for WB-28
string email = "__EMAIL__";
System.AppDomain.CurrentDomain.SetData("wb", "requesting");
a.RequestCode(email, (ok, err, code) => {
  if (!ok) { System.AppDomain.CurrentDomain.SetData("wb", "request failed " + err); return; }
  a.VerifyCode(email, code, (outcome, e2) => System.AppDomain.CurrentDomain.SetData("wb", "login1=" + outcome + " " + e2));
});
return r;
