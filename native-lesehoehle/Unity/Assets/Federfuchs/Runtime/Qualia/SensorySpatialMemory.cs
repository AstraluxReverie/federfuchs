using System;
using System.Collections.Generic;
using System.Linq;
namespace Federfuchs.Qualia.Experimental {
    public enum Sense { SceneState, VisionInterpretation, AudioState, Body }
    public sealed class SensorySample {
        public string SourceId, ContextId, SubjectId, Value;
        public Sense Modality;
        public double ObservedAt, Confidence;
        public SensorySample Copy()=>(SensorySample)MemberwiseClone();
    }
    public sealed class SensorySummary {
        public string SubjectId;
        public SensorySample[] Evidence;
        public bool Disagreement;
    }
    // Latest evidence by subject and modality; never promotes interpretation to a fact.
    public sealed class SensoryFusion {
        readonly Func<string,bool> allowed;
        readonly Dictionary<(string,string,Sense),SensorySample> items=new Dictionary<(string,string,Sense),SensorySample>();
        public SensoryFusion(Func<string,bool> allowed){this.allowed=allowed??throw new ArgumentNullException(nameof(allowed));}
        public bool Accept(SensorySample s){
            if(s==null||string.IsNullOrWhiteSpace(s.SourceId)||string.IsNullOrWhiteSpace(s.ContextId)||string.IsNullOrWhiteSpace(s.SubjectId)||string.IsNullOrWhiteSpace(s.Value)||!Enum.IsDefined(typeof(Sense),s.Modality)||!SessionCheckpoint.Unit(s.Confidence)||double.IsNaN(s.ObservedAt)||double.IsInfinity(s.ObservedAt)||s.ObservedAt<0||!allowed(s.SourceId))return false;
            var k=(s.ContextId,s.SubjectId,s.Modality);
            Reconcile();
            if(items.TryGetValue(k,out var old)){if(s.ObservedAt<=old.ObservedAt)return false;}
            else if(items.Count>=256)return false;
            items[k]=s.Copy();return true;
        }
        public SensorySummary[] Review(string context,double now,double maxAge=30){
            if(double.IsNaN(now)||double.IsInfinity(now)||now<0||double.IsNaN(maxAge)||double.IsInfinity(maxAge)||maxAge<0)throw new ArgumentException("time");
            return items.Values.Where(x=>x.ContextId==context&&allowed(x.SourceId)&&x.ObservedAt<=now&&now-x.ObservedAt<=maxAge)
                .GroupBy(x=>x.SubjectId).OrderBy(g=>g.Key,StringComparer.Ordinal).Select(g=>new SensorySummary{SubjectId=g.Key,Evidence=g.OrderBy(x=>x.Modality).Select(x=>x.Copy()).ToArray(),Disagreement=g.Select(x=>x.Value).Distinct(StringComparer.Ordinal).Count()>1}).ToArray();
        }
        public void Reconcile(){foreach(var k in items.Keys.ToArray())if(!allowed(items[k].SourceId))items.Remove(k);}
        public void PurgeSource(string id){foreach(var k in items.Keys.ToArray())if(items[k].SourceId==id)items.Remove(k);}
        public void Clear()=>items.Clear();
    }
    [Serializable] public sealed class SpatialObservation {
        public string SourceId,ObjectId,RoomId;
        public double X,Y,Z,ObservedAt;
        public SpatialObservation Copy()=>(SpatialObservation)MemberwiseClone();
    }
    // Last known host-confirmed object location, not a navigation graph or current visibility claim.
    public sealed class SpatialMemory {
        readonly Func<string,bool> allowed;
        readonly Dictionary<string,SpatialObservation> locations=new Dictionary<string,SpatialObservation>(StringComparer.Ordinal);
        public SpatialMemory(Func<string,bool> allowed){this.allowed=allowed??throw new ArgumentNullException(nameof(allowed));}
        static bool Finite(double n)=>!double.IsNaN(n)&&!double.IsInfinity(n);
        public bool Observe(SpatialObservation s){
            if(s==null||string.IsNullOrWhiteSpace(s.SourceId)||string.IsNullOrWhiteSpace(s.ObjectId)||string.IsNullOrWhiteSpace(s.RoomId)||!Finite(s.X)||!Finite(s.Y)||!Finite(s.Z)||!Finite(s.ObservedAt)||s.ObservedAt<0||!allowed(s.SourceId))return false;
            Reconcile();
            if(locations.TryGetValue(s.ObjectId,out var old)){if(s.ObservedAt<=old.ObservedAt)return false;}
            else if(locations.Count>=256)return false;
            locations[s.ObjectId]=s.Copy();return true;
        }
        public SpatialObservation LastKnown(string id)=>!string.IsNullOrWhiteSpace(id)&&locations.TryGetValue(id,out var s)&&allowed(s.SourceId)?s.Copy():null;
        public void Reconcile(){foreach(var k in locations.Keys.ToArray())if(!allowed(locations[k].SourceId))locations.Remove(k);}
        public SpatialObservation[] ExportLocations()=>locations.Values.Where(s=>allowed(s.SourceId)).OrderBy(s=>s.ObjectId,StringComparer.Ordinal).Select(s=>s.Copy()).ToArray();
        public void ImportLocations(SpatialObservation[] records){
            if(records==null||records.Length>256)throw new ArgumentException("locations");
            var next=new SpatialMemory(id=>true);
            foreach(var record in records){if(record==null||next.locations.ContainsKey(record.ObjectId??"")||!next.Observe(record))throw new ArgumentException("location");}
            locations.Clear();foreach(var pair in next.locations)if(allowed(pair.Value.SourceId))locations.Add(pair.Key,pair.Value.Copy());
        }
        public void PurgeSource(string id){foreach(var k in locations.Keys.ToArray())if(locations[k].SourceId==id)locations.Remove(k);}
        public void Clear()=>locations.Clear();
    }
}