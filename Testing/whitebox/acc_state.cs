var BF = System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var a = AccountSystem.Instance;
var d = (AccountSaveData)typeof(AccountSystem).GetField("data", BF).GetValue(a);
float up = (float)typeof(AccountSystem).GetField("uploadAt", BF).GetValue(a);
var dir = UnityEngine.Application.persistentDataPath;
var files = string.Join(",", System.Linq.Enumerable.Select(System.IO.Directory.GetFiles(dir, "*.json"), System.IO.Path.GetFileNameWithoutExtension));
return $"STATE loggedIn={a.IsLoggedIn} acct={d.accountId} owner={d.ownerAccountId} rev={d.syncedRevision} dirty={d.localDirty} uploadIn={(up<0?-1:up-UnityEngine.Time.unscaledTime):0.0} uploading={a.IsUploading} conflict={(a.PendingConflict!=null)} out={System.AppDomain.CurrentDomain.GetData("wb")} files=[{files}]";
