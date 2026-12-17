using NUnit.Framework;
using MomNext.Core;
public class HeroTests {
 [Test] public void ThreeRoutes() {
  for(int i=0;i<16;i++){
   int t=i%8;
   var free=new HeroSave();
   if(t<2){Assert.IsTrue(free.Has(i));continue;}
   free.Record(Heroes.Metres[t]-1); Assert.IsFalse(free.Has(i));free.Record(1);Assert.IsTrue(free.Has(i));
   var coin=new HeroSave();int cash=Heroes.Cost[t]-1;Assert.IsFalse(coin.Buy(i,ref cash));cash++;
   Assert.IsTrue(coin.Buy(i,ref cash));Assert.AreEqual(0,cash);Assert.IsFalse(coin.Buy(i,ref cash));
   var watch=new HeroSave();for(int j=0;j<Heroes.Ads[t];j++){Assert.IsFalse(watch.Has(i));watch.CreditRewardedView(i);}
   Assert.IsTrue(watch.Has(i));watch.CreditRewardedView(i);Assert.AreEqual(Heroes.Ads[t],watch.views[i]);
  }
 }
 [Test] public void Bonus(){int total=0;for(int i=1;i<=100;i++)total+=Heroes.CoinYield(Hero.Yazan,i);Assert.AreEqual(115,total);}
 [Test] public void Speed(){var d=new EndlessDirector(37,false,Hero.Zaid);Assert.AreEqual(11.77f,d.Speed,.001f);}
 [Test] public void Jump(){var r=new RunnerSim{HeroId=Hero.Laith};r.Do(Act.Jump);r.Step(.33f);Assert.AreEqual(1.35f*1.18f,r.Y,.001f);}
 [Test] public void Twice(){var r=new RunnerSim{HeroId=Hero.Tala};r.Do(Act.Jump);r.Step(.33f);r.Do(Act.Jump);r.Step(.1f);Assert.Greater(r.Y,1.35f);Assert.IsFalse(r.CanDo(Act.Jump));r.Do(Act.Slide);r.Step(.2f);Assert.AreEqual(0,r.Y);r.Step(15);Assert.AreEqual(0,r.Cooldown);}
 [Test] public void Replay(){
  for(int i=0;i<16;i++){
   var hero=(Hero)i;var d=new EndlessDirector(193,false,hero){Recording=new GhostRecord{Seed=193,Powers=true}};
   for(int j=0;j<3600&&!d.Finished;j++){if(j%72==0)d.Input(Act.Jump);d.Step();}
   var g=new GhostRunner(d.Recording,hero);g.StepTo(d.Ticks);
   Assert.AreEqual(d.Score,g.Director.Score);Assert.AreEqual(d.Gap,g.Director.Gap);Assert.AreEqual(d.Distance,g.Director.Distance);
  }
 }
}
public class AbilityTests {
 static EndlessDirector Run(Hero h, HazType type, int lane=1, float gap=50, bool rain=false){
  var d=new EndlessDirector(11,false,h){Gap=gap,Rain=rain};
  d.Hazards.Add(new Hazard{Type=type,Lane=lane,T=0,Tag=type==HazType.Power?"Carpet":""});d.Step();return d;
 }
 [Test] public void MagnetRange(){
  Assert.AreEqual(1, Run(Hero.Sami,HazType.Pickup,0).Coins);
  Assert.AreEqual(0, Run(Hero.Boy,HazType.Pickup,0).Coins);
 }
 [Test] public void ShieldOnlyOnce(){
  var d=Run(Hero.Omar,HazType.Box);
  Assert.IsTrue(d.GuardUsed);Assert.AreEqual(0,d.Hits);
  d.Hazards.Add(new Hazard{Type=HazType.Box,Lane=1,T=0});d.Step();Assert.AreEqual(1,d.Hits);
  Assert.IsFalse(Run(Hero.Omar,HazType.Throw).GuardUsed);
 }
 [Test] public void RainOnly(){
  Assert.AreEqual(0,Run(Hero.Dana,HazType.Box,rain:true).Hits);
  Assert.AreEqual(1,Run(Hero.Dana,HazType.Box).Hits);
 }
 [Test] public void LastChance(){
  var d=Run(Hero.Mira,HazType.Box,gap:1);Assert.IsTrue(d.ExcuseUsed);Assert.IsFalse(d.Caught);
  d.Gap=1;d.Hazards.Add(new Hazard{Type=HazType.Box,Lane=1});d.Step();Assert.IsTrue(d.Caught);
 }
 [Test] public void ReducedPenalty(){
  Assert.AreEqual(RunRules.HitGapLoss*.3f,Run(Hero.Salma,HazType.Box).Gap-Run(Hero.Girl,HazType.Box).Gap,.001f);
 }
 [Test] public void CarpetTime(){
  Assert.AreEqual(Run(Hero.Boy,HazType.Power).PowerLeft*1.25f,Run(Hero.Rami,HazType.Power).PowerLeft,.001f);
 }
 [Test] public void Dash(){
  var a=new RunnerSim();var b=new RunnerSim{HeroId=Hero.Karam};
  a.Do(Act.Right);b.Do(Act.Right);a.Step(.01f);b.Step(.01f);Assert.Greater(b.X,a.X);
 }
 [Test] public void Dodge(){
  Assert.AreEqual(2*Run(Hero.Girl,HazType.Throw,0).Score,Run(Hero.Jana,HazType.Throw,0).Score);
 }
 [Test] public void LongerActions(){
  var a=new RunnerSim{HeroId=Hero.Lulu};a.Do(Act.Jump);a.Step(RunRules.JumpTime*1.1f);
  Assert.IsTrue(a.Airborne);a.Step(.5f);Assert.IsFalse(a.Airborne);
  a.Do(Act.Slide);a.Step(RunRules.SlideTime*1.1f);Assert.IsTrue(a.Sliding);
 }
}

public class RosterLanguageTests {
 [Test] public void BilingualNamesCoverAllRunners(){
  int n=System.Enum.GetValues(typeof(Hero)).Length;
  Assert.AreEqual(n,Heroes.En.Length);Assert.AreEqual(n,Heroes.Ar.Length);
  var names=new System.Collections.Generic.HashSet<string>();
  for(int i=0;i<n;i++){
   var hero=(Hero)i;string en=Heroes.DisplayName(hero,false);
   Assert.IsTrue(names.Add(en));
   Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(en, "^[A-Z][a-z]+$"));
   Assert.AreNotEqual(hero.ToString(),en);
   Assert.AreEqual(Heroes.Ar[i],Heroes.DisplayName(hero,true));
  }
 }
 [Test] public void ArabicAndEnglishShareTheSameUnlock(){
  var s=new HeroSave();int wallet=800;
  Assert.IsTrue(s.Buy((int)Hero.Zaid,ref wallet));s.selected=(int)Hero.Zaid;
  Assert.AreEqual("Leo",Heroes.DisplayName((Hero)s.selected,false));
  Assert.AreEqual("زيد",Heroes.DisplayName((Hero)s.selected,true));
  Assert.IsTrue(s.Has(s.selected));Assert.AreEqual(0,wallet);
  Assert.AreEqual(1.07f,Heroes.SpeedFactor((Hero)s.selected),.001f);
 }
}
public class FiveLanguageTests {
 [Test] public void EveryLanguageFormatsEveryMessage(){
  Assert.AreEqual(5,UiText.NativeNames.Length);
  int count=0;
  foreach(string key in UiText.Keys){
   count++;
   for(int i=0;i<5;i++){
    Lang lang=UiText.Language(i);Assert.AreEqual(i,(int)lang);
    string text=UiText.Get(key,lang);
    Assert.AreNotEqual(key,text);Assert.IsFalse(string.IsNullOrWhiteSpace(text));
    string formatted=string.Format(text,12,34);
    Assert.AreEqual(i==0,System.Linq.Enumerable.Any(formatted,ArabicText.IsRtl),key);
    if(i!=0)Assert.AreEqual(formatted,ArabicText.Display(formatted),key);
   }
  }
  Assert.GreaterOrEqual(count,170);
 }
 [Test] public void ForeignLanguagesUseTheSameNames(){
  for(int i=0;i<16;i++)for(int j=0;j<5;j++){
   var lang=UiText.Language(j);
   Assert.AreEqual(j==0?Heroes.Ar[i]:Heroes.En[i],Heroes.DisplayName((Hero)i,lang==Lang.Ar));
   Assert.AreNotEqual("perk_"+i,UiText.Get("perk_"+i,lang));
  }
  Assert.AreEqual(Lang.Ar,UiText.Language(-1));
  Assert.AreEqual(Lang.Ar,UiText.Language(5));
 }
}
