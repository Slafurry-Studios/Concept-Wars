UnityEditor.EditorPrefs.SetString(AccountSystem.EditorServerOverrideKey, "http://localhost:1");
CurrencySystem.Instance.AddCoins(3);
AccountSystem.Instance.SyncNow((ok, e) => System.AppDomain.CurrentDomain.SetData("wb", "offlineSync=" + ok + " " + e));
return "offline sync";
