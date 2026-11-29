// WB-26 second save: prints the upload countdown before and after it.
var BF = System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var a = AccountSystem.Instance; var fu = typeof(AccountSystem).GetField("uploadAt", BF);
float before = (float)fu.GetValue(a) - UnityEngine.Time.unscaledTime;
CurrencySystem.Instance.AddCoins(5);
float after = (float)fu.GetValue(a) - UnityEngine.Time.unscaledTime;
return "T2 before=" + before.ToString("0.00") + " after=" + after.ToString("0.00");
