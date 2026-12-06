using System;
using System.Collections.Generic;
using System.Linq;
namespace Federfuchs.Qualia.Experimental {
    // Functional regulation, not subjective feelings or a social engagement objective.
    public sealed class TemporalSelf {
        public double ActiveSeconds {get;private set;}
        public double RestSeconds {get;private set;}
        public double ContextSeconds {get;private set;}
        public double DemandTrend {get;private set;}
        public string Context {get;private set;}
        public void Advance(double elapsed,string context,double demand,bool resting){
            if(!Finite(elapsed)||elapsed<0||!SessionCheckpoint.Unit(demand)||string.IsNullOrWhiteSpace(context)||!Finite(ActiveSeconds+RestSeconds+elapsed))throw new ArgumentException("temporal input");
            if(Context!=context){Context=context;ContextSeconds=0;}
            ContextSeconds+=elapsed;
            if(resting)RestSeconds+=elapsed;else ActiveSeconds+=elapsed;
            DemandTrend+=(1-Math.Exp(-elapsed/60))*(demand-DemandTrend);
        }
        static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        public double EffortBudget(Regulation regulation)=>Math.Max(0,Math.Min(1,1-.6*regulation.Load-.4*DemandTrend));
        public void Clear(){ActiveSeconds=RestSeconds=ContextSeconds=DemandTrend=0;Context=null;}
    }
    public sealed class PlanStep {
        public string ActionId,ContextId;
        public double Relevance,Cost;
        public PlanStep Copy()=>(PlanStep)MemberwiseClone();
    }
    public enum PlanStatus { Ready, Waiting, Completed, Failed, Cancelled }
    // Host supplies a bounded proposed sequence. Existing coordinator alone validates receipts.
    public sealed class SequentialPlan {
        readonly ResearchSession session;
        readonly ActionCoordinator coordinator;
        readonly PlanStep[] steps;
        readonly long generation;
        ActionIntent awaiting;
        public int Index {get;private set;}
        public PlanStatus Status {get;private set;}=PlanStatus.Ready;
        public SequentialPlan(ResearchSession session,ActionCoordinator coordinator,IEnumerable<PlanStep> steps){
            this.session=session??throw new ArgumentNullException(nameof(session));
            this.coordinator=coordinator??throw new ArgumentNullException(nameof(coordinator));
            this.steps=(steps??throw new ArgumentNullException(nameof(steps))).Take(17).Select(x=>x?.Copy()).ToArray();
            if(this.steps.Length<1||this.steps.Length>16||this.steps.Any(x=>x==null||string.IsNullOrWhiteSpace(x.ActionId)||string.IsNullOrWhiteSpace(x.ContextId)||!SessionCheckpoint.Unit(x.Relevance)||!SessionCheckpoint.Unit(x.Cost)))throw new ArgumentException("plan steps");
            generation=session.Generation;
        }
        public ActionIntent Next(IEnumerable<Candidate> available,double now){
            if(session.Generation!=generation){Cancel();return null;}
            if(Status!=PlanStatus.Ready)return null;
            var step=steps[Index];
            if(session.CurrentContext!=step.ContextId)return null;
            var candidates=(available??Enumerable.Empty<Candidate>()).Where(c=>c.Available&&c.Id==step.ActionId).ToArray();
            if(candidates.Length==0)return null;
            awaiting=coordinator.Propose(candidates,now);
            if(awaiting==null)return null;
            Status=PlanStatus.Waiting;return awaiting.Copy();
        }
        public bool Confirm(ActionReceipt receipt,double now){
            if(session.Generation!=generation){Cancel();return false;}
            if(Status!=PlanStatus.Waiting||receipt==null||receipt.IntentId!=awaiting.Id)return false;
            var result=coordinator.AcceptReceipt(receipt,now);
            if(result==null)return false;
            awaiting=null;
            if(!receipt.Success){Status=PlanStatus.Failed;return true;}
            Index++;Status=Index==steps.Length?PlanStatus.Completed:PlanStatus.Ready;return true;
        }
        public void Cancel(){if(Status==PlanStatus.Completed||Status==PlanStatus.Failed||Status==PlanStatus.Cancelled)return;if(awaiting!=null)coordinator.Cancel();awaiting=null;Status=PlanStatus.Cancelled;}
    }
}