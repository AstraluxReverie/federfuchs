using System;
using System.Linq;
using Federfuchs.Qualia.Experimental;
static class Program {
    static int checks;
    static void Check(bool b,string name){if(!b)throw new Exception(name);checks++;}
    static void Main(){
        bool permitted=true;
        var s=new ResearchSession(null,id=>permitted,(a,c)=>permitted,()=>true,(id,cat)=>true);
        s.Observe(10,Array.Empty<Observation>(),"room",.8);
        Check(s.Regulation.Load>0,"load");
        var p=s.BeginTrial("read",1);
        Check(p!=null&&p.Probability==.5,"prior");
        Check(s.ConfirmTrial(p.TrialId,true,2)!=null,"confirm");
        Check(s.ConfirmTrial(p.TrialId,true,2)==null,"duplicate");
        Check(Math.Abs(s.Prediction.Estimate("read","room").Value-2d/3)<1e-8,"learn");
        Check(s.Preferences.ObserveEvaluation("read","room",1),"evaluation");
        Check(s.Preferences.Estimate("read","room")>0,"preference");
        var candidates=new[]{new Candidate{Id="read",Available=true,Relevance=1}};
        Check(s.Core.Suggest(candidates)=="read","suggest");
        var before=s.Prediction.Estimate("read","room");
        Check(s.Counterfactuals.Compare(candidates,"room").Length==1,"counterfactual");
        Check(s.Prediction.Estimate("read","room")==before,"no dream learning");
        Check(s.Memory.Register("a","old",new[]{"book"},0),"register a");
        Check(s.Memory.Register("b","old",new[]{"book"},0),"register b");
        Check(s.Idle(1).Length==1,"dream");
        Check(s.Evidence.Register(new EvidenceReference{Id="a",Topic="room",ClaimKey="lamp",ValueKey="on",Origin=EvidenceOrigin.Observation}),"evidence a");
        Check(s.Evidence.Register(new EvidenceReference{Id="b",Topic="room",ClaimKey="lamp",ValueKey="off",Origin=EvidenceOrigin.Observation}),"evidence b");
        Check(s.Evidence.PotentialDisagreements().Length==1,"disagreement");
        var checkpoint=s.CaptureCheckpoint();
        s.Observe(10,Array.Empty<Observation>(),"room",0);
        s.RestoreCheckpoint(checkpoint);
        Check(s.Core.Snapshot.Time==10,"restore");
        Check(s.BeginTrial("read",4)==null,"fresh context required");
        permitted=false;s.Idle(2);
        Check(s.Evidence.PotentialDisagreements().Length==0,"revocation evidence");
        Check(s.Memory.Recall(null,2).Length==0,"revocation memory");
        Check(s.Preferences.Estimate("read","room")==null,"revocation preference");
        permitted=true;
        var life=new ResearchLifecycle(s,()=>true,5);
        Check(life.Tick(20,false,true).Length==0&&life.Phase==ResearchPhase.Resting,"rest");
        life.Tick(25,false,true);Check(life.Phase==ResearchPhase.Resting,"consolidation return");
        life.Tick(26,true,true);Check(life.Phase==ResearchPhase.Awake,"wake");
        life.Tick(27,false,false);Check(life.Phase==ResearchPhase.Suspended,"suspend");
        var media=new AudiobookObservationAdapter(id=>id=="demo");
        var evt=new AudiobookStatus{type="audiobook.status",bookId="demo",position=12,playing=true,revision=3};
        Check(media.Accept(evt).Length==2,"media");
        evt.revision=2;Check(media.Accept(evt).Length==0,"stale media");
        evt.revision=3;evt.playing=false;Check(media.Accept(evt)[0].Kind=="inactive","same revision pause");
        evt.bookId="denied";Check(media.Accept(evt).Length==0,"media permission");
        Console.WriteLine("Passed "+checks+" checks");
    }
}