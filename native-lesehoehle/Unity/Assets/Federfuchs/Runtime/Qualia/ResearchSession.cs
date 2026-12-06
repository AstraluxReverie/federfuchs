using System;
using System.Collections.Generic;
namespace Federfuchs.Qualia.Experimental {
    // Single composition root, called by authorized host on one thread. Never executes world actions.
    public sealed class ResearchSession {
        public Core Core {get;}
        public TemporalSelf Temporal {get;}=new TemporalSelf();
        public AssessmentReview Assessments {get;}
        public SensoryFusion Senses {get;}
        public SpatialMemory Space {get;}
        public PreferenceModel Preferences {get;}
        public EvidenceReview Evidence {get;}
        public SessionCheckpoint CaptureCheckpoint()=>new SessionCheckpoint{Version=4,Reflections=Reflection.ExportHistory(),Assessments=Assessments.Export(),MemoryTraces=Memory.ExportMetadata(),Locations=Space.ExportLocations(),Evidence=Evidence.ExportReferences(),State=Core.Snapshot,Load=Regulation.Load,Recovery=Regulation.Recovery,Predictions=Prediction.ExportStats(),Preferences=Preferences.ExportStats()};
        public void RestoreCheckpoint(SessionCheckpoint checkpoint){
            if(checkpoint==null||(checkpoint.Version!=1&&checkpoint.Version!=2&&checkpoint.Version!=3&&checkpoint.Version!=4)||checkpoint.State==null||!SessionCheckpoint.Unit(checkpoint.Load)||!SessionCheckpoint.Unit(checkpoint.Recovery))throw new ArgumentException("checkpoint");
            // Validate both statistics arrays using temporary models before mutating live state.
            var p=new PredictiveModel((a,c)=>true);var q=new PreferenceModel((a,c)=>true);
            if(checkpoint.Version>=2){p.ImportStats(checkpoint.Predictions);q.ImportStats(checkpoint.Preferences);}
            if(checkpoint.Version>=3){
                var m=new MemoryDynamics(id=>true);m.ImportMetadata(checkpoint.MemoryTraces);
                if(checkpoint.Version>=4){new ReflectionEngine(m,()=>true,(id,cat)=>true).ImportHistory(checkpoint.Reflections);new AssessmentReview(id=>true).Import(checkpoint.Assessments);}
                new SpatialMemory(id=>true).ImportLocations(checkpoint.Locations);
                new EvidenceReview(id=>true).ImportReferences(checkpoint.Evidence);
            }
            Core.Restore(checkpoint.State);
            if(checkpoint.Version>=2){Prediction.ImportStats(checkpoint.Predictions);Preferences.ImportStats(checkpoint.Preferences);}
            else{Prediction.Reset();Preferences.Reset();}
            Regulation.Restore(checkpoint.Load,checkpoint.Recovery);context=null;Core.Body.Clear();Senses.Clear();Reflection.ClearProposals();
            if(checkpoint.Version>=3){Memory.ImportMetadata(checkpoint.MemoryTraces);Space.ImportLocations(checkpoint.Locations);Evidence.ImportReferences(checkpoint.Evidence);}
            else{Memory.ResetMetadata();Space.Clear();Evidence.Reset();}
            if(checkpoint.Version>=4){Reflection.ImportHistory(checkpoint.Reflections);Assessments.Import(checkpoint.Assessments);}else Assessments.Clear();
            Temporal.Clear();Generation++;
        }
        public PredictiveModel Prediction {get;}
        public Regulation Regulation {get;}
        public MemoryDynamics Memory {get;}
        public ReflectionEngine Reflection {get;}
        public CounterfactualEngine Counterfactuals {get;}
        string context;
        public string CurrentContext=>context;
        public long Generation {get;private set;}
        public bool AcceptBody(BodyObservation observation)=>Core.Body.Accept(observation);
        public ResearchSession(IEpisodeSink sink,Func<string,bool> memoryAllowed,Func<string,string,bool> actionAllowed,Func<bool> idleAllowed,Func<string,string,bool> categoryAllowed){
            Assessments=new AssessmentReview(memoryAllowed);
            Senses=new SensoryFusion(memoryAllowed);Space=new SpatialMemory(memoryAllowed);
            Prediction=new PredictiveModel(actionAllowed);
            Regulation=new Regulation();
            Preferences=new PreferenceModel(actionAllowed);
            Evidence=new EvidenceReview(memoryAllowed);
            Memory=new MemoryDynamics(memoryAllowed);
            Reflection=new ReflectionEngine(Memory,idleAllowed,categoryAllowed);
            Counterfactuals=new CounterfactualEngine(Prediction);
            Core=new Core(sink,new AdaptivePolicy(Prediction,()=>context,Regulation,preferences:Preferences,temporal:Temporal));
        }
        public void Observe(double elapsed,IEnumerable<Observation> observations,string contextId,double demand,bool resting=false){
            if(string.IsNullOrWhiteSpace(contextId))throw new ArgumentException("context");
            Regulation.Advance(elapsed,demand);
            Core.Advance(elapsed,observations);
            context=contextId;Temporal.Advance(elapsed,contextId,demand,resting);
        }
        public Prediction BeginTrial(string action,double now)=>Prediction.Begin(action,context,now);
        public PredictionResult ConfirmTrial(string trialId,bool success,double now)=>Prediction.Confirm(trialId,success,now);
        public void PurgeMemorySource(string id){
            if(string.IsNullOrWhiteSpace(id))return;
            Memory.PurgeMetadata(id);Reflection.PurgeSource(id);Assessments.PurgeSource(id);Evidence.Purge(id);Space.PurgeSource(id);Senses.PurgeSource(id);
        }
        public void Reconcile(double now){
            Assessments.Reconcile();Senses.Reconcile();Space.Reconcile();Prediction.Reconcile();Preferences.Reconcile();Evidence.Reconcile();Memory.Consolidate(now);Reflection.Reconcile(now);
        }
        public ReflectionProposal[] Idle(double now,int budget=8){
            Assessments.Reconcile();Senses.Reconcile();Space.Reconcile();Prediction.Reconcile();Preferences.Reconcile();Evidence.Reconcile();return Reflection.RunIdle(now,budget);
        }
    }
}