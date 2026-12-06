using System;
using System.Collections.Generic;
namespace Federfuchs.Qualia.Experimental {
    // Single composition root, called by authorized host on one thread. Never executes world actions.
    public sealed class ResearchSession {
        public Core Core {get;}
        public PredictiveModel Prediction {get;}
        public Regulation Regulation {get;}
        public MemoryDynamics Memory {get;}
        public ReflectionEngine Reflection {get;}
        public CounterfactualEngine Counterfactuals {get;}
        string context;
        public ResearchSession(IEpisodeSink sink,Func<string,bool> memoryAllowed,Func<string,string,bool> actionAllowed,Func<bool> idleAllowed,Func<string,string,bool> categoryAllowed){
            Prediction=new PredictiveModel(actionAllowed);
            Regulation=new Regulation();
            Memory=new MemoryDynamics(memoryAllowed);
            Reflection=new ReflectionEngine(Memory,idleAllowed,categoryAllowed);
            Counterfactuals=new CounterfactualEngine(Prediction);
            Core=new Core(sink,new AdaptivePolicy(Prediction,()=>context,Regulation));
        }
        public void Observe(double elapsed,IEnumerable<Observation> observations,string contextId,double demand){
            if(string.IsNullOrWhiteSpace(contextId))throw new ArgumentException("context");
            Regulation.Advance(elapsed,demand);
            Core.Advance(elapsed,observations);
            context=contextId;
        }
        public Prediction BeginTrial(string action,double now)=>Prediction.Begin(action,context,now);
        public PredictionResult ConfirmTrial(string trialId,bool success,double now)=>Prediction.Confirm(trialId,success,now);
        public ReflectionProposal[] Idle(double now,int budget=8){
            Prediction.Reconcile();return Reflection.RunIdle(now,budget);
        }
    }
}