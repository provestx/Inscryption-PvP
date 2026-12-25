using System.Reflection;
using System.Runtime.Loader;
AssemblyLoadContext.Default.Resolving+=(ctx,n)=>{
 foreach(var dir in args){
  var file=Path.Combine(dir,n.Name+".dll");
  if(File.Exists(file))return ctx.LoadFromAssemblyPath(file);
 }
 return null;
};
var t=Assembly.LoadFrom(Path.Combine(args[0],"StoatEgg.dll")).GetType("StoatEgg");
var roll=t.GetMethod("Roll");
string Start(string line){
 object[] a={line};roll.Invoke(null,a);return (string)a[0];
}
void Check(bool ok){if(!ok)throw new Exception("StoatEgg test failed");}

var enabled=t.GetField("enabled",BindingFlags.Static|BindingFlags.NonPublic);
Check((bool)enabled.GetValue(null));
int count=0;int[] counts=new int[3];
for(int i=0;i<100000;i++){
 string s=i%2==0?"START 1 G":"START 1 H";
 string r=Start(s);if(r!=s){
  Check(r==s+" 1"||r==s+" 2"||r==s+" 3");
  counts[r[^1]-'1']++;count++;
 }
}
Check(count>4500&&count<5500&&counts.All(x=>x>1400&&x<1950));
Check(Start("START 2 G")=="START 2 G"&&Start("START 3 H")=="START 3 H");
t.GetMethod("Reset").Invoke(null,null);
Check((bool)enabled.GetValue(null));
Console.WriteLine($"PASS {count}/100000 (Stoat, Stinkbug, Wolf) {string.Join(",",counts)}");
var asm=Assembly.LoadFrom(Path.Combine(args[0],"InscryptionRunPvP.dll"));
var b=asm.GetType("InscryptionMP.RuleBook");
var d=b.GetMethod("Find",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{"stoategg"});
Check(d==null);
Console.WriteLine("PASS no egg dial, always enabled after reset");
var fix=Assembly.LoadFrom(Path.Combine(args[0],"Fix11.dll")).GetType("Fix11");
object Call(string name,params object[] data)=>fix.GetMethod(name).Invoke(null,data);
Call("Dials");
var rt=asm.GetType("InscryptionMP.Rules");
var dial=b.GetMethod("Find").Invoke(null,new object[]{"win"});
var change=(Delegate)dial.GetType().GetField("WithIndex").GetValue(dial);
var choice=fix.GetField("choice",BindingFlags.Static|BindingFlags.NonPublic);
foreach(var i in Enumerable.Range(0,8)){
 choice.SetValue(null,i);
 string token=(string)Call("Encode","T"+Guid.NewGuid().ToString("N"));
 Check(token.Length==33&&Guid.TryParseExact(token.Substring(1),"N",out _));
 Call("Reset");Call("Begin",token);
 Set("RunSession","Active",true);
 for(int j=1;j<=6;j++){
  Set("RunSession","BattleNumber",j);
  object r=asm.GetType("InscryptionMP.MatchRules").GetProperty("Effective").GetValue(null);
  Check((int)rt.GetField("DamageToWin").GetValue(r)==new[]{Math.Min(50,j*10),5,10,15,20,30,40,50}[i]);
 }
}
foreach(int i in Enumerable.Range(0,9)){
 object r=change.DynamicInvoke(Activator.CreateInstance(rt),i);
 var decoded=rt.GetMethod("Decode").Invoke(null,new[]{rt.GetMethod("Encode").Invoke(r,null)});
 Check((int)rt.GetField("DamageToWin").GetValue(decoded)==new[]{3,5,7,10,15,20,30,40,50}[i]);
}
Console.WriteLine("PASS expedition and normal rules roundtrip");
void Set(string type,string field,object value)=>asm.GetType("InscryptionMP."+type).GetField("<"+field+">k__BackingField",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,value);
Set("VersusMode","InMatch",true);
Set("ActInfo","Current",Enum.Parse(asm.GetType("InscryptionMP.MatchAct"),"Act1"));
var slot=t.GetMethod("ReserveSlot");
var opening=t.GetMethod("Opening");
var deal=Array.Empty<int>().GetEnumerator();
for(int id=0;id<=3;id++){
 t.GetField("live",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,id);
 foreach(bool run in new[]{true,false}){
  Set("RunSession","Active",run);Set("RunSession","IsRunBattle",run);
  for(int hand=3;hand<=6;hand++)Check((int)slot.Invoke(null,new object[]{hand})==(run||id==0?hand:hand-1));
  Check(ReferenceEquals(opening.Invoke(null,new object[]{deal}),deal)==(run||id==0));
 }
}
Console.WriteLine("PASS expedition and normal opening, 3-6 cards, all speakers");
var trail=Assembly.LoadFrom(Path.Combine(args[0],"Trail.dll")).GetType("Trail");
var starter=(string[])asm.GetType("InscryptionMP.RunSession").GetField("Starter",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public).GetValue(null);
Check(starter.SequenceEqual(new[]{"Stinkbug_Talking","Wolf_Talking","Stoat","Bullfrog"}));
var bag=(List<string>)trail.GetMethod("Initial").Invoke(null,new object[]{new List<string>()});
Check(bag.SequenceEqual(new[]{"SquirrelBottle","Pliers"}));
int Adjust(int peer,int before,int after)=>(int)trail.GetMethod("Adjust").Invoke(null,new object[]{peer,before,after});
for(int balance=-4;balance<=4;balance++)
for(int host=0;host<=3;host++)
for(int guest=0;guest<=3;guest++){
 int goal=balance+host-guest;
 Check(-Adjust(-balance+guest,3,3-host)==goal);
 Check(-Adjust(balance+host,3,3-guest)==-goal);
}
Console.WriteLine("PASS starter, bag, 144 paired plier balances");
var draw=trail.GetMethod("DrawThree");
foreach(int size in new[]{3,4,5,6,7,90}){
 var pool=Enumerable.Range(0,size).Select(i=>i.ToString()).ToArray();
 var seen=new HashSet<string>();
 for(int seed=0;seed<500;seed++){
  string[] Pick(bool home,string[] input)=>(string[])draw.Invoke(null,new object[]{input,seed,home});
  var hostPick=Pick(true,pool);var guestPick=Pick(false,pool);
  Check(hostPick.Distinct().Count()==3&&guestPick.Distinct().Count()==3);
  Check(hostPick.Union(guestPick).Count()==Math.Min(6,size));
  Check(hostPick.SequenceEqual(Pick(true,pool.Reverse().Concat(pool).ToArray())));
  seen.UnionWith(hostPick);seen.UnionWith(guestPick);
 }
 Check(seen.SetEquals(pool));
}
Console.WriteLine("PASS 3000 paired draws, unique choices, coverage, seat separation");
var encode=trail.GetMethod("EncodeRoom");
var decode=trail.GetMethod("DecodeRoom");
ulong Decode(string input)=>(ulong)decode.Invoke(null,new object[]{input});
for(ulong i=1;i<5001;i++){
 foreach(var prefix in new[]{0x0186000000000000UL,0x0184000000000000UL}){
  ulong id=prefix|(i*741779UL);
  string code=(string)encode.Invoke(null,new object[]{id});
  Check(Decode(code.ToLowerInvariant().Insert(4,"-"))==id);
 }
}
foreach(var bad in new[]{"","00000000","123","GHIJKLMN","123456789","FFFFFFFFFFFFFFFFF"})Check(Decode(bad)==0);
var speak=trail.GetMethod("CanSpeak");
foreach(int who in new[]{2,3})foreach(int live in new[]{0,1,2,3})foreach(bool battle in new[]{true,false}){
 Check((bool)speak.Invoke(null,new object[]{who,live,true,battle})==(battle&&who==live));
 Check((bool)speak.Invoke(null,new object[]{who,live,false,battle}));
}
Console.WriteLine("PASS 10000 room ID round trips and wolf/stinkbug voice matrix");
var current=fix.GetMethod("Current");
var types=current.GetParameters();
var ev=Activator.CreateInstance(types[0].ParameterType);
var lobby=Activator.CreateInstance(types[1].ParameterType);
foreach(ulong id in new ulong[]{0,123,321}){
 types[1].ParameterType.GetField("m_SteamID").SetValue(lobby,id);
 foreach(ulong origin in new ulong[]{0,123,321}){
  types[0].ParameterType.GetField("m_ulSteamIDLobby").SetValue(ev,origin);
  Check((bool)Call("Current",ev,lobby)==(id!=0&&id==origin));
 }
}
foreach(bool active in new[]{false,true}){
 Set("RunSession","Active",active);
 foreach(bool original in new[]{true,false})Check((bool)Call("Camp",original)==(active||original));
}
Check((string)asm.GetType("InscryptionMP.Protocol").GetProperty("Hello").GetValue(null)=="HELLO 13 1.2");
Console.WriteLine("PASS lobby callback filter, camp gate, HELLO 13 1.2");
Set("RunSession","Active",false);
Set("VersusMode","InMatch",false);
// In-memory only. Dual normally resolves Unity hooks through the BepInEx runtime.
using var dualModule=Mono.Cecil.ModuleDefinition.ReadModule(Path.Combine(args[0],"Dual.dll"));
dualModule.GetType("Dual").Methods.Remove(dualModule.GetType("Dual").Methods.Single(m=>m.Name==".cctor"));
using var dualBytes=new MemoryStream();
dualModule.Write(dualBytes);dualBytes.Position=0;
var mode=AssemblyLoadContext.Default.LoadFromStream(dualBytes).GetType("Dual").GetField("expedition");
mode.SetValue(null,true);
var runDials=(Array)Call("RoomDials");
Check(runDials.Length==4);
int Index(int n){
 var item=runDials.GetValue(n);
 return (int)((Delegate)item.GetType().GetField("IndexOf").GetValue(item)).DynamicInvoke(Activator.CreateInstance(rt));
}
Call("Preview","D11 RULES 7 24 5 8");
Call("Preview","D11 RULES 1 25 2 4");
Check(!(bool)Call("Cycle","teeth",1));
Check(Index(0)==4 && Index(1)==5 && Index(2)==24 && Index(3)==7);
Set("Net","TcpIsHost",true);
Call("Defaults");
Check(Index(0)==2 && Index(1)==2 && Index(2)==8 && Index(3)==0);
foreach(int n in Enumerable.Range(0,25)){
 Check((bool)Call("Cycle","teeth",1));
 string token=(string)Call("Encode","T"+Guid.NewGuid().ToString("N"));
 Check((int)Call("Begin",token)==(9+n)%25);
}
Check((bool)Call("Cycle","candles",1) && Index(0)==3);
Check((bool)Call("Cycle","layers",-1) && Index(1)==1);
mode.SetValue(null,false);
Check(((Array)Call("RoomDials")).Length==9);
Console.WriteLine("PASS guest preview, permission, defaults, host changes and all 25 starting balances");
var read=fix.GetMethod("Deaths",BindingFlags.Static|BindingFlags.NonPublic);
var write=fix.GetMethod("SetDeaths",BindingFlags.Static|BindingFlags.NonPublic);
int DeathCount(){
 object[] a={13};
 Check(!(bool)read.Invoke(null,a));
 return (int)a[0];
}
Check((bool)read.Invoke(null,new object[]{13}) && (bool)write.Invoke(null,new object[]{14}));
Set("RunSession","Active",true);
Check(DeathCount()==0 && !(bool)write.Invoke(null,new object[]{1}));
Call("LockBattle");Check(DeathCount()==1);
Call("Begin",(object)null);Check(DeathCount()==0);
Set("RunSession","Active",false);Set("VersusMode","InMatch",true);
Check(!(bool)write.Invoke(null,new object[]{2}) && DeathCount()==2);
Call("LockBattle");Check(DeathCount()==0);
Console.WriteLine("PASS isolated death count, expedition carryover, new run and normal battle reset");
string Node(int battle,int layer,int seed)=>Call("PeltSlot",battle,layer,seed).GetType().Name;
Check(Node(1,1,1)=="CardStatBoostNodeData" && Node(1,1,-3)=="BuyPeltsNodeData");
Check(Node(2,1,1)=="BuyPeltsNodeData" && Node(1,4,1)=="BuyPeltsNodeData");
Console.WriteLine("PASS only first expedition layer reduces pelt purchases");
