using System;
using MomNext.Core;

// Follow the marked coin path with each hero. No revive, purchases, powerups or invulnerability.
int failed=0,completed=0,clean=0,stars=0;
Console.WriteLine("hero,hard,stage,won,hits,coins,postcards,seconds");
foreach(Hero hero in Enum.GetValues(typeof(Hero)))
foreach(bool hard in new[]{false,true})
foreach(var stage in Campaign.Stages){
    var run=EndlessDirector.ForStage(stage,hero,hard);
    run.PowersOn=false;
    if(stage.Id%6==0)run.Anger=stage.Id==6?100:55;
    int index=0;bool finale=false;
    while(!run.Finished&&run.Ticks<24000){
        if(!finale&&stage.Id%6==0&&run.Distance>stage.Metres*.53){
            finale=true;run.Anger=100;
        }
        if(index<run.Plan.Rows.Count){
            var row=run.Plan.Rows[index];
            if(row.T-run.Clock<(row.AllLanes?.27:.82)){
                if(row.AllLanes)run.Input(Moves.Jump(row.Row.Lanes[1].Value)?Act.Jump:Act.Slide);
                else{
                    int lane=run.Plan.Pickups[3*index].Lane;
                    if(lane!=run.Runner.Lane)run.Input(lane>run.Runner.Lane?Act.Right:Act.Left);
                }
                index++;
            }
        }
        run.Step();
    }
    completed++;
    bool enough=run.PickedCoins>=stage.Id+4;
    if(run.Won&&run.Hits==0)clean++;
    if(run.Won&&run.Hits==0&&enough)stars++;
    if(!run.Won||run.Hits!=0||!enough||run.Postcards!=1)failed++;
    Console.WriteLine(FormattableString.Invariant($"{hero},{hard},{stage.Id},{run.Won},{run.Hits},{run.PickedCoins},{run.Postcards},{run.Real:F2}"));
}
Console.Error.WriteLine($"Routes {completed}, clean wins {clean}, clean wins meeting coin target {stars}, failed checks {failed}");
return failed==0?0:1;
