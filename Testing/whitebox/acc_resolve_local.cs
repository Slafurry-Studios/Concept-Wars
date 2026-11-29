AccountSystem.Instance.ResolveConflict(false, (ok, e) => System.AppDomain.CurrentDomain.SetData("wb", "resolveLocal=" + ok + " " + e));
return "resolving";
