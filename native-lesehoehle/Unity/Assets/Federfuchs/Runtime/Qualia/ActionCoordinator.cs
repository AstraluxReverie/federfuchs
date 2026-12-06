using System;
using System.Collections.Generic;
using System.Linq;
namespace Federfuchs.Qualia.Experimental {
    // Trusted local host boundary, not a network authentication mechanism.
    public sealed class ActionIntent {
        public string Id, ActionId, ContextId, BodyId;
        public double CreatedAt;
        public long Generation;
        public ActionIntent Copy()=>(ActionIntent)MemberwiseClone();
    }
    public sealed class ActionReceipt {
        public string IntentId, ActionId, ContextId, BodyId;
        public bool Success;
        public double ObservedAt;
    }
    public sealed class ActionCoordinator {
        readonly ResearchSession session;
        readonly Func<string,string,string,bool> permitted;
        ActionIntent pending;
        string trial;
        readonly double timeout;
        public ActionCoordinator(ResearchSession session,Func<string,string,string,bool> permitted,double timeout=30){
            this.session=session??throw new ArgumentNullException(nameof(session));
            this.permitted=permitted??throw new ArgumentNullException(nameof(permitted));
            if(!ValidTime(timeout)||timeout<=0)throw new ArgumentException("timeout");
            this.timeout=timeout;
        }
        static bool ValidTime(double n)=>!double.IsNaN(n)&&!double.IsInfinity(n)&&n>=0;
        bool StillValid(double now){
            if(pending==null)return false;
            var body=session.Core.Body.Snapshot;
            return ValidTime(now)&&now>=pending.CreatedAt&&now-pending.CreatedAt<=timeout&&
                session.Generation==pending.Generation&&session.CurrentContext==pending.ContextId&&body!=null&&
                body.BodyId==pending.BodyId&&permitted(pending.ActionId,pending.ContextId,pending.BodyId);
        }
        public ActionIntent Propose(IEnumerable<Candidate> options,double now){
            if(!ValidTime(now))return null;
            if(pending!=null&&!StillValid(now))Cancel();
            if(pending!=null)return null;
            var body=session.Core.Body.Snapshot;
            var ctx=session.CurrentContext;
            if(body==null||string.IsNullOrWhiteSpace(ctx)||body.ObservedAt>now||now-body.ObservedAt>timeout)return null;
            var candidates=(options??Enumerable.Empty<Candidate>()).Where(x=>x.Available&&!string.IsNullOrWhiteSpace(x.Id)&&permitted(x.Id,ctx,body.BodyId)).ToArray();
            var action=session.Core.Suggest(candidates);
            if(action==null)return null;
            var prediction=session.BeginTrial(action,now);
            if(prediction==null)return null;
            trial=prediction.TrialId;
            pending=new ActionIntent{Id=Guid.NewGuid().ToString("N"),ActionId=action,ContextId=ctx,BodyId=body.BodyId,CreatedAt=now,Generation=session.Generation};
            return pending.Copy();
        }
        public PredictionResult AcceptReceipt(ActionReceipt receipt,double now){
            if(!ValidTime(now)||!StillValid(now)){Cancel();return null;}
            if(receipt==null||receipt.IntentId!=pending.Id||receipt.ActionId!=pending.ActionId||
               receipt.ContextId!=pending.ContextId||receipt.BodyId!=pending.BodyId||
               !ValidTime(receipt.ObservedAt)||receipt.ObservedAt<pending.CreatedAt||receipt.ObservedAt>now)return null;
            var action=pending.ActionId;var id=trial;pending=null;trial=null;
            var result=session.ConfirmTrial(id,receipt.Success,receipt.ObservedAt);
            if(result!=null)session.Core.ObserveOutcome(action,receipt.Success?"confirmed-success":"confirmed-failure");
            return result;
        }
        public void Cancel(){if(trial!=null)session.Prediction.Cancel(trial);trial=null;pending=null;}
    }
}