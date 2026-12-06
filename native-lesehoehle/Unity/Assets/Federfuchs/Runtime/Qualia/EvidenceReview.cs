using System;
using System.Collections.Generic;
using System.Linq;
namespace Federfuchs.Qualia.Experimental {
    public enum EvidenceOrigin { Observation, Interpretation, Hypothesis }
    [Serializable] public sealed class EvidenceReference {
        public string Id,Topic,ClaimKey,ValueKey;
        public EvidenceOrigin Origin;
        public EvidenceReference Copy()=>(EvidenceReference)MemberwiseClone();
    }
    public sealed class EvidenceReview {
        readonly Func<string,bool> allowed;
        readonly Dictionary<string,EvidenceReference> items=new Dictionary<string,EvidenceReference>(StringComparer.Ordinal);
        readonly int capacity;
        public EvidenceReview(Func<string,bool> allowed,int capacity=256){this.allowed=allowed??throw new ArgumentNullException(nameof(allowed));if(capacity<1)throw new ArgumentOutOfRangeException(nameof(capacity));this.capacity=capacity;}
        public bool Register(EvidenceReference e){
            if(e==null||string.IsNullOrWhiteSpace(e.Id)||string.IsNullOrWhiteSpace(e.Topic)||string.IsNullOrWhiteSpace(e.ClaimKey)||string.IsNullOrWhiteSpace(e.ValueKey)||!Enum.IsDefined(typeof(EvidenceOrigin),e.Origin)||!allowed(e.Id)||items.ContainsKey(e.Id)||items.Count>=capacity)return false;
            items.Add(e.Id,e.Copy());return true;
        }
        // Potential disagreement only; different times or contexts can explain it.
        public EvidenceReference[][] PotentialDisagreements(){
            return items.Values.Where(x=>allowed(x.Id)&&x.Origin==EvidenceOrigin.Observation)
                .GroupBy(x=>(x.Topic,x.ClaimKey)).Where(g=>g.Select(x=>x.ValueKey).Distinct(StringComparer.Ordinal).Count()>1)
                .Select(g=>g.OrderBy(x=>x.Id,StringComparer.Ordinal).Select(x=>x.Copy()).ToArray()).ToArray();
        }
        public void Reconcile(){foreach(var id in items.Keys.ToArray())if(!allowed(id))items.Remove(id);}
        public EvidenceReference[] ExportReferences()=>items.Values.Where(e=>allowed(e.Id)).OrderBy(e=>e.Id,StringComparer.Ordinal).Select(e=>e.Copy()).ToArray();
        public void ImportReferences(EvidenceReference[] records){
            if(records==null||records.Length>capacity)throw new ArgumentException("evidence");
            var next=new EvidenceReview(id=>true,capacity);
            foreach(var record in records)if(!next.Register(record))throw new ArgumentException("evidence reference");
            items.Clear();foreach(var pair in next.items)if(allowed(pair.Key))items.Add(pair.Key,pair.Value.Copy());
        }
        public void Purge(string id){if(!string.IsNullOrWhiteSpace(id))items.Remove(id);}
        public void Reset()=>items.Clear();
    }
    [Serializable] public sealed class SessionCheckpoint {
        public int Version;
        public State State;
        public double Load,Recovery;
        public PredictionStat[] Predictions;
        public PreferenceStat[] Preferences;
        public RecallTrace[] MemoryTraces;
        public SpatialObservation[] Locations;
        public EvidenceReference[] Evidence;
        public ReflectionRecord[] Reflections;
        public DerivedAssessment[] Assessments;
        internal static bool Unit(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x)&&x>=0&&x<=1;
    }
}