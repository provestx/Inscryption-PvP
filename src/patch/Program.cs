using Mono.Cecil;
using Mono.Cecil.Cil;
using static Mono.Cecil.Cil.OpCodes;
using I=Mono.Cecil.Cil.Instruction;
var src=args[0];var dst=args[1];Directory.CreateDirectory(dst);
var mods=Directory.GetFiles(src,"*.dll").Select(p=>ModuleDefinition.ReadModule(p)).ToDictionary(m=>m.Assembly.Name.Name);
var core=mods["InscryptionRunPvP"];var dual=mods["Dual"];var table=mods["RunTable"];var egg=mods["StoatEgg"];
TypeDefinition T(string name)=>mods.Values.SelectMany(m=>m.Types).Single(t=>t.Name==name);
MethodDefinition M(string t,string name)=>T(t).Methods.Single(m=>m.Name==name);
I At(MethodDefinition m,int offset)=>m.Body.Instructions.Single(i=>i.Offset==offset);
void Before(MethodDefinition m,I anchor,params I[] seq){foreach(var i in seq)m.Body.GetILProcessor().InsertBefore(anchor,i);}
void Entry(MethodDefinition m,params I[] seq)=>Before(m,m.Body.Instructions.First(),seq);
M("Dual","Action").IsPublic=true;
T("Dual").Fields.Single(f=>f.Name=="expedition").IsPublic=true;
if(args.Length==2){dual.Write(Path.Combine(dst,"Dual.dll"));return;}
var fix=ModuleDefinition.ReadModule(args[2]).GetType("Fix11");
I Hook(MethodDefinition m,string name)=>I.Create(Call,m.Module.ImportReference(fix.Methods.Single(x=>x.Name==name)));
void First(string t,string method,string hook){var m=M(t,method);Entry(m,Hook(m,hook));}
foreach(var mod in mods.Values){
 foreach(var a in mod.Types.SelectMany(t=>t.CustomAttributes).Where(a=>a.AttributeType.Name=="BepInPlugin" && (string)a.ConstructorArguments[2].Value=="1.0"))
   a.ConstructorArguments[2]=new CustomAttributeArgument(mod.TypeSystem.String,"1.2");
 foreach(var m in mod.GetTypes().SelectMany(t=>t.Methods).Where(m=>m.HasBody))
 foreach(var i in m.Body.Instructions){
   if(i.OpCode==Ldstr && i.Operand is string s && s.Contains("1.0"))i.Operand=s.Replace("1.0","1.2").Replace("协议 11","协议 13");
   if(i.OpCode==Ldc_I4_S && (sbyte)i.Operand==11 && (m.DeclaringType.Name=="Net"||m==M("Dual","Room")||m==M("Protocol","get_Hello")))i.Operand=(sbyte)13;
 }
}
foreach(var f in T("Protocol").Fields.Where(f=>f.Name=="Version"||f.Name=="MinCompatible"))f.Constant=13;
var add=M("StoatEgg","AddDial");add.Body=new MethodBody(add);add.Body.Instructions.Add(I.Create(Ldarg_0));add.Body.Instructions.Add(I.Create(Ret));
Entry(M("StoatEgg",".cctor"),I.Create(Ldc_I4_1),I.Create(Stsfld,T("StoatEgg").Fields.Single(f=>f.Name=="enabled")));
At(M("StoatEgg","Reset"),0).OpCode=Ldc_I4_1;
First("RunTable","Install","Install");
First("Dual","ResetRoom","Reset");
var control=M("Dual","Control");Entry(control,I.Create(Ldarg_0),Hook(control,"Preview"));
var select=M("Dual","Select");Before(select,At(select,0x3d),Hook(select,"Publish"));
var room=M("Dual","Room");
// Route both seats to the existing lobby rules page.
Before(room,At(room,0xe4),I.Create(Ldloc_1),Hook(room,"RulesButton"),I.Create(Brfalse,At(room,0xe4)),
 I.Create(Ldc_I4_4),I.Create(Stsfld,(FieldReference)At(room,0x16d).Operand),I.Create(Ret));
Before(room,At(room,0x2ef),Hook(room,"Summary"));
At(room,0x300).Operand=830f;At(room,0x30a).Operand=474f;
var rules=M("RunTable","DrawLobbyRules");
foreach(var i in rules.Body.Instructions){
 string hook=i.Operand switch{
  FieldReference f when f.DeclaringType.Name=="RuleBook" && f.Name=="Dials"=>"RoomDials",
  MethodReference m when m.DeclaringType.Name=="MatchRules"=>m.Name switch{
   "Cycle"=>"Cycle","ResetToDefaults"=>"Defaults","get_WeDecide"=>"Editable",_=>null},
  _=>null};
 if(hook!=null){i.OpCode=Call;i.Operand=Hook(rules,hook).Operand;}
}
var tick=M("RunTable","NetworkTick");
var sendSettings=tick.Body.Instructions.SkipWhile(i=>i.Operand as string!="P4 SET ").First(i=>i.Operand is MethodReference m && m.Name=="Send");
Before(tick,sendSettings.Next,Hook(tick,"Publish"));
var routes=M("RunTable","Routes");
var buy=At(routes,0x210);
if(buy.Operand is not MethodReference ctor || ctor.DeclaringType.Name!="BuyPeltsNodeData")throw new Exception("Unexpected route pool");
Before(routes,buy,I.Create(Ldarg_1),I.Create(Ldloc,routes.Body.Variables[5]),
 I.Create(Ldsfld,T("RunTable").Fields.Single(f=>f.Name=="routeSeed")));
buy.OpCode=Call;buy.Operand=Hook(routes,"PeltSlot").Operand;
First("MatchRules","Lock","LockBattle");
At(room,0x377).OpCode=Call;At(room,0x377).Operand=Hook(room,"Summary").Operand;
Before(room,At(room,0x37c),I.Create(Call,M("Dual","Center")));
foreach(var i in room.Body.Instructions.Where(i=>i.OpCode==Ldstr && (string)i.Operand=="普通模式规则"))i.Operand="房间规则";
var start=M("RunTable","StartRun");Before(start,At(start,0x75),Hook(start,"Encode"));
var init=M("RunTable","Init");
At(init,0x25).OpCode=Ldsfld;At(init,0x25).Operand=At(init,0x35).Operand;
Before(init,At(init,0x26),Hook(init,"Begin"));
var reward=M("RunTable","AfterBattle");At(reward,0x39).OpCode=Ldc_I4_S;At(reward,0x39).Operand=(sbyte)24;At(reward,0x3f).OpCode=Ldc_I4_6;
var effective=M("MatchRules","get_Effective");Before(effective,At(effective,12),Hook(effective,"Expedition"));
At(M("Rules","Decode"),0x22e).Operand=(sbyte)50;
var hand=M("Dealing","OpeningHand3D");Entry(hand,I.Create(Ldarg_0),Hook(hand,"Opening"));
var chat=M("SteamTransport","OnLobbyChatUpdate");
FieldDefinition Steam(string s)=>T("SteamTransport").Fields.Single(f=>f.Name==s);
Entry(chat,I.Create(Ldarg_0),I.Create(Ldsfld,Steam("_lobby")),Hook(chat,"Current"),I.Create(Brtrue,At(chat,0)),I.Create(Ret));
var send=M("SteamTransport","Send");At(send,0x45).Operand=Hook(send,"Send").Operand;
foreach(var n in new[]{"NotePeerLost","Reset","Shutdown"})First("SteamTransport",n,"Clear");
var poll=M("SteamTransport","Poll");
At(poll,0x14).OpCode=Brtrue;At(poll,0x1b).OpCode=Brfalse;
Before(poll,At(poll,15),I.Create(Ldsfld,Steam("_peer")),Hook(poll,"Pump"));
At(poll,12).Operand=At(poll,15).Previous.Previous;
var eq=chat.Body.Instructions.Single(i=>i.Operand is MethodReference r&&r.Name=="op_Equality").Operand;
Before(poll,At(poll,0x6a),I.Create(Ldloc,poll.Body.Variables[5]),I.Create(Ldsfld,Steam("_peer")),I.Create(Call,(MethodReference)eq),I.Create(Brfalse,At(poll,0x83)));
foreach(var mod in mods.Values){
 foreach(var m in mod.GetTypes().SelectMany(t=>t.Methods).Where(m=>m.HasBody)){
  var pos=new Dictionary<I,int>();int x=0;
  foreach(var i in m.Body.Instructions){pos[i]=x;x+=i.GetSize();}
  foreach(var i in m.Body.Instructions.Where(i=>i.OpCode.OperandType==OperandType.ShortInlineBrTarget)){
   int delta=pos[(I)i.Operand]-pos[i]-i.GetSize();if(delta< -128||delta>127)throw new Exception(m.FullName+" "+i);
  }
 }
 var path=Path.Combine(dst,mod.Name);
 if(new[]{"Dual","InscryptionRunPvP","RunTable","StoatEgg","PvpRuleRework","CardFaceFix","CandlelitEntryCard","ModCardTheme"}.Contains(mod.Assembly.Name.Name))mod.Write(path);
 else File.Copy(mod.FileName,path,true);
}
