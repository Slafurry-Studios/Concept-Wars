// Logs in __EMAIL__ through the game's own AccountSystem (local server returns the code).
var a = AccountSystem.Instance;
string email = "__EMAIL__";
System.AppDomain.CurrentDomain.SetData("wb", "requesting");
a.RequestCode(email, (ok, err, code) => {
  if (!ok) { System.AppDomain.CurrentDomain.SetData("wb", "request failed " + err); return; }
  a.VerifyCode(email, code, (o, e2) => System.AppDomain.CurrentDomain.SetData("wb", "login=" + o + " " + e2));
});
return "login " + email;
