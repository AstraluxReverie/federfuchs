using System;
using System.Collections.Generic;
using System.Linq;
namespace Federfuchs.Qualia.Experimental {
    // All values are functional measurements, not subjective feelings.
    public sealed class Regulation {
        public double Load {get;private set;}
        public double Recovery {get;private set;}
        internal void Restore(double load,double recovery){Load=load;Recovery=recovery;}
        public void Advance(double seconds,double demand){
            if(double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<0||double.IsNaN(demand)||double.IsInfinity(demand)||demand<0||demand>1)throw new ArgumentException("Invalid regulation input");
            Load+=(1-Math.Exp(-seconds/12))*(demand-Load);
            Recovery+=(1-Math.Exp(-seconds/25))*((1-demand)-Recovery);
        }
    }
    public sealed class AdaptivePolicy : IDecisionPolicy {
        readonly PredictiveModel prediction;
        readonly Func<string> context;
        readonly Regulation regulation;
        readonly double exploration;
        readonly PreferenceModel preferences;
        readonly TemporalSelf temporal;
        public AdaptivePolicy(PredictiveModel prediction,Func<string> context,Regulation regulation,double exploration=.25,PreferenceModel preferences=null,TemporalSelf temporal=null){
            this.prediction=prediction??throw new ArgumentNullException(nameof(prediction));
            this.context=context??throw new ArgumentNullException(nameof(context));
            this.regulation=regulation??throw new ArgumentNullException(nameof(regulation));
            if(double.IsNaN(exploration)||exploration<0||exploration>1)throw new ArgumentOutOfRangeException(nameof(exploration));
            this.exploration=exploration;this.preferences=preferences;this.temporal=temporal;
        }
        public DecisionScore[] Evaluate(IEnumerable<Candidate> candidates,State snapshot){
            var scores=new BaselineDecisionPolicy().Evaluate(candidates,snapshot);
            var ctx=context();
            foreach(var s in scores){
                if(!s.Available)continue;
                var p=prediction.Estimate(s.Id,ctx);
                if(!p.HasValue){s.Available=false;continue;}
                s.Score=s.Relevance*p.Value+s.InformationGain+exploration*4*p.Value*(1-p.Value)-s.Cost*(1+regulation.Load+(temporal==null?0:1-temporal.EffortBudget(regulation)))+(preferences?.Estimate(s.Id,ctx)??0)*.25;
            }
            return scores.OrderByDescending(s=>s.Available).ThenByDescending(s=>s.Score).ThenBy(s=>s.Id,StringComparer.Ordinal).ToArray();
        }
    }
    public sealed class Counterfactual {
        public string ActionId,ContextId;
        public double ExpectedSuccess, ExpectedUtility;
        public string Origin=>"synthetic-counterfactual";
    }
    public sealed class CounterfactualEngine {
        readonly PredictiveModel model;
        public CounterfactualEngine(PredictiveModel model){this.model=model??throw new ArgumentNullException(nameof(model));}
        public Counterfactual[] Compare(IEnumerable<Candidate> candidates,string context){
            var result=new List<Counterfactual>();
            foreach(var c in candidates??Enumerable.Empty<Candidate>()){
                if(!c.Available||double.IsNaN(c.Relevance)||double.IsNaN(c.Cost)||double.IsInfinity(c.Relevance)||double.IsInfinity(c.Cost))continue;
                var p=model.Estimate(c.Id,context);if(!p.HasValue)continue;
                result.Add(new Counterfactual{ActionId=c.Id,ContextId=context,ExpectedSuccess=p.Value,ExpectedUtility=p.Value*Math.Max(0,Math.Min(1,c.Relevance))-Math.Max(0,Math.Min(1,c.Cost))});
            }
            return result.OrderByDescending(x=>x.ExpectedUtility).ThenBy(x=>x.ActionId,StringComparer.Ordinal).ToArray();
        }
    }
}