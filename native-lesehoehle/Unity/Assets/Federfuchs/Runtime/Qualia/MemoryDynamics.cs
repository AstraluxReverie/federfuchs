using System;
using System.Collections.Generic;
using System.Linq;
namespace Federfuchs.Qualia.Experimental {
    // Metadata only: the host remains the sole owner of episode contents and access.
    [Serializable] public sealed class RecallTrace {
        public string Id, Category;
        public string[] Cues;
        public double Strength, LastUpdate;
        public RecallTrace Copy()=>new RecallTrace{Id=Id,Category=Category,Cues=Cues==null?Array.Empty<string>():(string[])Cues.Clone(),Strength=Strength,LastUpdate=LastUpdate};
    }
    public sealed class DreamHypothesis {
        public string[] SourceIds;
        public string SuggestedCategory;
        public string Origin=>"synthetic-hypothesis";
    }
    public sealed class MemoryDynamics {
        readonly Dictionary<string,RecallTrace> traces=new Dictionary<string,RecallTrace>(StringComparer.Ordinal);
        readonly Func<string,bool> authorized;
        readonly double halfLife, threshold;
        public MemoryDynamics(Func<string,bool> authorized,double halfLifeSeconds=86400,double threshold=.15) {
            this.authorized=authorized??throw new ArgumentNullException(nameof(authorized));
            if(!Finite(halfLifeSeconds)||halfLifeSeconds<=0||!Finite(threshold)||threshold<0||threshold>1)throw new ArgumentException("Invalid dynamics parameters");
            halfLife=halfLifeSeconds;this.threshold=threshold;
        }
        static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        static void ValidateTime(double now){if(!Finite(now)||now<0)throw new ArgumentOutOfRangeException(nameof(now));}
        double Strength(RecallTrace t,double now)=>t.Strength*Math.Pow(.5,Math.Max(0,now-t.LastUpdate)/halfLife);
        public bool Register(string id,string category,IEnumerable<string> cues,double now){
            ValidateTime(now);
            if(string.IsNullOrWhiteSpace(id)||!authorized(id)||traces.ContainsKey(id)||traces.Count>=1024)return false;
            traces.Add(id,new RecallTrace{Id=id,Category=category,Cues=(cues??Enumerable.Empty<string>()).Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal).Take(32).ToArray(),Strength=1,LastUpdate=now});return true;
        }
        public bool Reinforce(string id,double amount,double now){
            ValidateTime(now);if(!Finite(amount)||amount<0||!authorized(id)||!traces.TryGetValue(id,out var t)||now<t.LastUpdate)return false;
            t.Strength=Math.Min(1,Strength(t,now)+amount);t.LastUpdate=now;return true;
        }
        public RecallTrace[] Recall(string cue,double now){
            ValidateTime(now);
            return traces.Values.Where(t=>authorized(t.Id)).Select(t=>{var s=t.Copy();s.Strength=Strength(t,now);return s;})
                .Where(t=>t.Strength>=threshold||(cue!=null&&t.Cues.Contains(cue,StringComparer.Ordinal)))
                .Where(t=>cue==null||t.Cues.Contains(cue,StringComparer.Ordinal)).OrderByDescending(t=>t.Strength).ThenBy(t=>t.Id,StringComparer.Ordinal).ToArray();
        }
        // Explicit idle tick: no actual sleep or autonomous background execution.
        public void Consolidate(double now){
            ValidateTime(now);
            foreach(var id in traces.Keys.ToArray()){
                if(!authorized(id)){traces.Remove(id);continue;}
                var t=traces[id];if(now<t.LastUpdate)continue;t.Strength=Strength(t,now);t.LastUpdate=now;
            }
        }
        public DreamHypothesis[] Dream(double now,int max=8){
            ValidateTime(now);if(max<0)throw new ArgumentOutOfRangeException(nameof(max));
            var selected=Recall(null,now);
            var results=new List<DreamHypothesis>();
            for(int i=0;i<selected.Length&&results.Count<max;i++)
                for(int j=i+1;j<selected.Length&&results.Count<max;j++){
                    var shared=selected[i].Cues.Intersect(selected[j].Cues,StringComparer.Ordinal).OrderBy(x=>x,StringComparer.Ordinal).FirstOrDefault();
                    if(shared!=null)results.Add(new DreamHypothesis{SourceIds=new[]{selected[i].Id,selected[j].Id},SuggestedCategory=shared});
                }
            return results.ToArray();
        }
        public RecallTrace Inspect(string id,double now){
            ValidateTime(now);
            if(string.IsNullOrWhiteSpace(id)||!authorized(id)||!traces.TryGetValue(id,out var t)||now<t.LastUpdate)return null;
            var copy=t.Copy();copy.Strength=Strength(t,now);return copy;
        }
        public bool Recategorize(string id,string category){
            if(!authorized(id)||!traces.TryGetValue(id,out var t)||string.IsNullOrWhiteSpace(category))return false;
            t.Category=category;return true;
        }
        // Host must also revoke and erase original records, derivatives and backups according to its policy.
        public void PurgeMetadata(string id){traces.Remove(id);}
        public bool ContainsAuthorized(string id)=>!string.IsNullOrWhiteSpace(id)&&authorized(id)&&traces.ContainsKey(id);
        public RecallTrace[] ExportMetadata()=>traces.Values.Where(t=>authorized(t.Id)).OrderBy(t=>t.Id,StringComparer.Ordinal).Select(t=>t.Copy()).ToArray();
        public void ImportMetadata(RecallTrace[] records){
            if(records==null||records.Length>1024)throw new ArgumentException("memory metadata");
            var next=new Dictionary<string,RecallTrace>(StringComparer.Ordinal);
            foreach(var t in records){
                if(t==null||string.IsNullOrWhiteSpace(t.Id)||!SessionCheckpoint.Unit(t.Strength)||!Finite(t.LastUpdate)||t.LastUpdate<0||t.Cues==null||t.Cues.Length>32||t.Cues.Any(string.IsNullOrWhiteSpace))throw new ArgumentException("memory trace");
                if(authorized(t.Id))next.Add(t.Id,t.Copy());
            }
            traces.Clear();foreach(var pair in next)traces.Add(pair.Key,pair.Value);
        }
        public string[] Associated(string id,double now,int limit=16){
            if(limit<0)throw new ArgumentException("limit");
            var source=Inspect(id,now);if(source==null)return Array.Empty<string>();
            return Recall(null,now).Where(t=>t.Id!=id&&t.LastUpdate<=now&&t.Cues.Intersect(source.Cues,StringComparer.Ordinal).Any())
                .OrderByDescending(t=>t.Cues.Intersect(source.Cues,StringComparer.Ordinal).Count()*t.Strength).ThenBy(t=>t.Id,StringComparer.Ordinal).Take(limit).Select(t=>t.Id).ToArray();
        }
        public void ResetMetadata()=>traces.Clear();
    }
}