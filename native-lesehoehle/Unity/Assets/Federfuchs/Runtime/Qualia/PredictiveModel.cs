using System;
using System.Collections.Generic;
namespace Federfuchs.Qualia.Experimental {
    // Beta-Bernoulli baseline: predictions are hypotheses, only authenticated host outcomes update them.
    public sealed class Prediction {
        public string TrialId {get;internal set;}
        public string ActionId {get;internal set;}
        public string ContextId {get;internal set;}
        public double Probability {get;internal set;}
        public double CreatedAt {get;internal set;}
        internal Prediction Copy()=>(Prediction)MemberwiseClone();
    }
    public sealed class PredictionResult {
        public double PredictedProbability, Actual, SignedError, BrierScore;
        public string TrialId;
    }
    public sealed class PredictiveModel {
        sealed class Counts { public double Success=1, Failure=1; }
        readonly Dictionary<(string,string),Counts> learned=new Dictionary<(string,string),Counts>();
        readonly Dictionary<string,Prediction> pending=new Dictionary<string,Prediction>(StringComparer.Ordinal);
        readonly Func<string,string,bool> allowed;
        readonly int capacity;
        public PredictiveModel(Func<string,string,bool> allowed,int capacity=128){
            this.allowed=allowed??throw new ArgumentNullException(nameof(allowed));
            if(capacity<1)throw new ArgumentOutOfRangeException(nameof(capacity));this.capacity=capacity;
        }
        static bool Valid(string s)=>!string.IsNullOrWhiteSpace(s);
        static bool TimeValid(double t)=>!double.IsNaN(t)&&!double.IsInfinity(t)&&t>=0;
        public double? Estimate(string action,string context){
            if(!Valid(action)||!Valid(context)||!allowed(action,context))return null;
            return learned.TryGetValue((action,context),out var n)?n.Success/(n.Success+n.Failure):.5;
        }
        public Prediction Begin(string action,string context,double now){
            if(!TimeValid(now)||pending.Count>=capacity)return null;
            var probability=Estimate(action,context);if(!probability.HasValue)return null;
            var p=new Prediction{TrialId=Guid.NewGuid().ToString("N"),ActionId=action,ContextId=context,Probability=probability.Value,CreatedAt=now};
            pending.Add(p.TrialId,p);return p.Copy();
        }
        public PredictionResult Confirm(string trialId,bool success,double now){
            if(!Valid(trialId)||!TimeValid(now)||!pending.TryGetValue(trialId,out var p)||now<p.CreatedAt)return null;
            pending.Remove(trialId);
            if(!allowed(p.ActionId,p.ContextId))return null;
            var key=(p.ActionId,p.ContextId);
            if(!learned.TryGetValue(key,out var n)){
                if(learned.Count>=capacity)return null;
                n=new Counts();learned.Add(key,n);
            }
            // Bound accumulated evidence to retain adaptability; no subjective reward.
            if(n.Success+n.Failure>=1000){n.Success*=.5;n.Failure*=.5;}
            if(success)n.Success++;else n.Failure++;
            double actual=success?1:0,error=actual-p.Probability;
            return new PredictionResult{TrialId=trialId,Actual=actual,PredictedProbability=p.Probability,SignedError=error,BrierScore=error*error};
        }
        public bool Cancel(string trialId)=>Valid(trialId)&&pending.Remove(trialId);
        public void Reconcile(){
            foreach(var k in new List<(string,string)>(learned.Keys))if(!allowed(k.Item1,k.Item2))learned.Remove(k);
            foreach(var k in new List<string>(pending.Keys)){var p=pending[k];if(!allowed(p.ActionId,p.ContextId))pending.Remove(k);}
        }
        public PredictionStat[] ExportStats(){
            Reconcile();var result=new List<PredictionStat>();
            foreach(var pair in learned)result.Add(new PredictionStat{Action=pair.Key.Item1,Context=pair.Key.Item2,Success=pair.Value.Success,Failure=pair.Value.Failure});
            return result.ToArray();
        }
        public void ImportStats(PredictionStat[] stats){
            if(stats==null||stats.Length>capacity)throw new ArgumentException("prediction stats");
            var next=new Dictionary<(string,string),Counts>();
            foreach(var s in stats){
                if(s==null||!Valid(s.Action)||!Valid(s.Context)||!TimeValid(s.Success)||!TimeValid(s.Failure)||s.Success<=0||s.Failure<=0||s.Success+s.Failure>1001)throw new ArgumentException("prediction stat");
                if(!allowed(s.Action,s.Context))continue;
                next.Add((s.Action,s.Context),new Counts{Success=s.Success,Failure=s.Failure});
            }
            learned.Clear();pending.Clear();foreach(var pair in next)learned.Add(pair.Key,pair.Value);
        }
        public void Reset(){pending.Clear();learned.Clear();}
    }
}