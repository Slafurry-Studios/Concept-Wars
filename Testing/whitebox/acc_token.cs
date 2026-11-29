var d = (AccountSaveData)typeof(AccountSystem).GetField("data", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(AccountSystem.Instance);
return "TOK " + d.token;
