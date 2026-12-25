using Mono.Cecil;
var r=new DefaultAssemblyResolver();
foreach(var p in args)r.AddSearchDirectory(p);
var opts=new ReaderParameters{AssemblyResolver=r};
foreach(var path in Directory.GetFiles(args[0],"*.dll")){
 var mod=ModuleDefinition.ReadModule(path,opts);
 var plugins=mod.Types.SelectMany(t=>t.CustomAttributes).Where(a=>a.AttributeType.Name=="BepInPlugin").ToList();
 if(new[]{"CandlelitEntryCard.dll","CardFaceFix.dll","ModCardTheme.dll","RunTable.dll","PvpRuleRework.dll","InscryptionRunPvP.dll"}.Contains(mod.Name)&&plugins.Single().ConstructorArguments[2].Value.ToString()!="1.2")throw new Exception(mod.Name);
 if(mod.Name=="StoatEgg.dll" && mod.Assembly.Name.Version.ToString()!="0.3.5.0")throw new Exception(mod.Name);
 if(mod.Name=="Fix11.dll"||mod.Name=="CandlelitEntryCard.dll"||mod.Name=="NativeInk.dll"||mod.Name=="ModCardTheme.dll"||mod.Name=="CardFaceFix.dll"||mod.Name=="StoatEgg.dll"||mod.Name=="Trail.dll"||mod.Name=="RoomMotion.dll"||mod.Name=="Dual.dll"||mod.Name=="RunTable.dll"||mod.Name=="InscryptionRunPvP.dll"||mod.Name=="PvpRuleRework.dll"){
 foreach(var m in mod.GetMemberReferences().Where(x=>new[]{"Fix11","Trail","StoatEgg","RoomMotion","Dual","InscryptionRunPvP","RunTable","PvpRuleRework","NativeInk","Assembly-CSharp","com.rlabrecque.steamworks.net"}.Contains(x.DeclaringType.Scope.Name))){
 if(m.Resolve()==null)throw new Exception(m.FullName);
 }
 }
 Console.WriteLine(mod.Name+" "+string.Join(",",plugins.Select(a=>a.ConstructorArguments[2].Value)));
}
MethodDefinition Method(string dll,string type,string method) =>
 ModuleDefinition.ReadModule(Path.Combine(args[0],dll+".dll"),opts).GetType(type).Methods.Single(m=>m.Name==method);
void CheckHook(MethodDefinition method,string name){
 var calls=method.Body.Instructions.Select(i=>i.Operand).OfType<MethodReference>().ToList();
 if(calls.Count(m=>m.DeclaringType.Name=="Trail"&&m.Name==name)!=1||
    calls.Any(m=>m.DeclaringType.Name=="GUI"&&(m.Name=="DrawTexture"||m.Name=="Label")))
    throw new Exception("Duplicate overlay or missing hook "+method.FullName);
}
var hud=Method("Dual","Dual","Hud");
CheckHook(hud,"Status");
foreach(var n in new[]{"round","first","status"})
 if(!hud.Body.Instructions.Any(i=>i.Operand is FieldReference f&&f.Name==n))throw new Exception(n);
var bar=Method("InscryptionRunPvP","InscryptionMP.MpMenu","DrawScoreBar");
CheckHook(bar,"Bar");
foreach(var n in new[]{"CanEndTurn","OnCombatBellRang"})
 if(!bar.Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name==n))throw new Exception(n);
CheckHook(Method("RunTable","RunTable","OnGUI"),"MapTip");
Console.WriteLine("PASS single HUD, initiative, native bell and map");
var fontNames=Method("Trail","Trail","SelectFace").Body.Instructions
 .Where(i=>i.OpCode==Mono.Cecil.Cil.OpCodes.Ldstr).Select(i=>(string)i.Operand).ToArray();
bool windows=args[0].Split(Path.DirectorySeparatorChar).Contains("Windows");
if(!fontNames.Contains("notoserif_sc")||!fontNames.Contains("notosans_sc")||
   fontNames.Contains("Microsoft YaHei")!=windows||fontNames.Contains("PingFang SC")==windows)
 throw new Exception("Font fallback mismatch");
Console.WriteLine("PASS platform-specific CJK fallback "+(windows?"Windows":"macOS"));
foreach(var name in new[]{"Load","Checkpoint","ReadSlot","Lookup"})
 if(Method("RunTable","RunTable",name).Body.Instructions.Count>2)throw new Exception(name);
foreach(var m in new[]{Method("RunTable","RunTable","HostPanel"),Method("Dual","Dual","Room"),Method("RunTable","RunTable","NetworkTick"),Method("RunTable","RunTable","StartRun")})
 foreach(var i in m.Body.Instructions)
 if(i.Operand is string s && (s.Contains("存档")||s.Contains("续局")||s.Contains("继续远征")||s.Contains("P4 SLOT"))||i.Operand is MethodReference f&&(f.Name=="Load"||f.Name=="get_Common"))throw new Exception(m.Name);
Console.WriteLine("PASS no expedition save, resume, backup or slot advertisement");
var game=ModuleDefinition.ReadModule(Path.Combine(args[1],"Assembly-CSharp.dll"),opts);
var talking=game.GetType("DiskCardGame.TalkingCard");
foreach(var name in Method("Trail","Trail","InstallVoice").Body.Instructions.Where(i=>i.OpCode==Mono.Cecil.Cil.OpCodes.Ldstr).Select(i=>(string)i.Operand).Where(n=>n.StartsWith("On")||n.StartsWith("Play")||n.StartsWith("TryPlay")||n.StartsWith("Trigger"))){
 var method=talking.Methods.Single(m=>m.Name==name);
 if(method.ReturnType.FullName!="System.Void"&&method.ReturnType.FullName!="System.Collections.IEnumerator")throw new Exception(name);
}
foreach(var (plugin,owner,name) in new[]{("CardFaceFix","NativeInk","Versus"),("CardFaceFix","NativeInk","Stamp"),("ModCardTheme","RunTable","BuildHub")}){
 var target=Method(owner,owner,name);
 var aqn=owner+", "+target.Module.Assembly.Name.Name;
 if(!Method(plugin,plugin,"Awake").Body.Instructions.Any(i=>i.OpCode==Mono.Cecil.Cil.OpCodes.Ldstr&&(string)i.Operand==aqn))throw new Exception(aqn);
}
CheckHook(Method("RunTable","RunTable","DrawLobbyRoom"),"RoomTag");
CheckHook(Method("RunTable","RunTable","DrawLobbyList"),"ShowCode");
CheckHook(Method("RunTable","RunTable","DrawLobbyList"),"CodePage");
Console.WriteLine("PASS direct helper targets, dialogue hooks, Steam room code entry points");
if(talking.Methods.Single(m=>m.Name=="RespondsToSacrifice").ReturnType.FullName!="System.Boolean")throw new Exception("Sacrifice response");
foreach(var n in new[]{"OnSacrifice","OnSelectedForCardMergeHost","OnSelectedForCardRemoval"})
 if(talking.Methods.Single(m=>m.Name==n).ReturnType.FullName!="System.Collections.IEnumerator")throw new Exception(n);
if(!Method("RunTable","RunTable","DrawLobbyRoom").Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name=="GuestSeat"))throw new Exception("GuestSeat");
Console.WriteLine("PASS ritual hook signatures and empty seat check");
var fix=ModuleDefinition.ReadModule(Path.Combine(args[0],"Fix11.dll"),opts);
if(fix.Assembly.Name.Version.ToString()!="1.2.0.0")throw new Exception("Fix version");
foreach(var (dll,owner,name,hook) in new[]{
 ("Dual","Dual","Room","RulesButton"),("RunTable","RunTable","Routes","PeltSlot"),
 ("RunTable","RunTable","DrawLobbyRules","RoomDials"),("RunTable","RunTable","DrawLobbyRules","Defaults"),
 ("RunTable","RunTable","NetworkTick","Publish"),("InscryptionRunPvP","InscryptionMP.MatchRules","Lock","LockBattle"),
 ("RunTable","RunTable","Init","Begin"),("RunTable","RunTable","StartRun","Encode"),
 ("InscryptionRunPvP","InscryptionMP.MatchRules","get_Effective","Expedition"),
 ("InscryptionRunPvP","InscryptionMP.SteamTransport","OnLobbyChatUpdate","Current"),
 ("InscryptionRunPvP","InscryptionMP.SteamTransport","Poll","Pump"),
 ("InscryptionRunPvP","InscryptionMP.SteamTransport","Send","Send"),
 ("InscryptionRunPvP","InscryptionMP.Dealing","OpeningHand3D","Opening")}){
 var method=Method(dll,owner,name);
 if(method.Body.Instructions.Count(i=>i.Operand is MethodReference m&&m.DeclaringType.Name=="Fix11"&&m.Name==hook)!=1)throw new Exception(name);
}
var camp=game.GetType("DiskCardGame.CardStatBoostSequencer").NestedTypes.Single(t=>t.Name.StartsWith("<StatBoostSequence>")).Methods.Single(m=>m.Name=="MoveNext");
if(camp.Body.Instructions.Count(i=>i.Operand is MethodReference m&&m.Name=="get_IsAscension")!=3)throw new Exception("Camp");
Console.WriteLine("PASS 1.2 Expedition, room UI, Steam, vessel and camp targets");
