var d = (AccountSaveData)typeof(AccountSystem).GetField("data", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(AccountSystem.Instance);
d.token = d.token.Substring(0, d.token.Length - 4) + "AAAA";
CurrencySystem.Instance.AddCoins(2);
AccountSystem.Instance.SyncNow((ok, e) => System.AppDomain.CurrentDomain.SetData("wb", "badTokenSync=" + ok + " " + e));
return "sync with tampered token";
