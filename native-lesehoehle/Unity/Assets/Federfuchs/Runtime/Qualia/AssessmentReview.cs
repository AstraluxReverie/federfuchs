using System;
using System.Collections.Generic;
using System.Linq;
namespace Federfuchs.Qualia.Experimental {
    [Serializable] public sealed class ReflectionRecord {
        public string Id,Category;
        public string[] SourceIds;
        public double CreatedAt;
        public ReflectionVerdict Verdict;
    }
    public enum AssessmentStatus { Unreviewed, Supported, Challenged, Withdrawn }
    [Serializable] public sealed class DerivedAssessment {
        public string Id,ClaimKey,ValueKey;
        public string[] Sources;
        public AssessmentStatus Status;
        public int Revision;
        public double UpdatedAt;
        public string Origin=>"derived-interpretation";
        public DerivedAssessment Copy()=>new DerivedAssessment{Id=Id,ClaimKey=ClaimKey,ValueKey=ValueKey,Sources=(string[])Sources.Clone(),Status=Status,Revision=Revision,UpdatedAt=UpdatedAt};
    }
    // A compact index of derived claims; source content stays with the authorized host.
    public sealed class AssessmentReview {
        readonly Func<string,bool> allowed;
        readonly Dictionary<string,DerivedAssessment> records=new Dictionary<string,DerivedAssessment>(StringComparer.Ordinal);
        public AssessmentReview(Func<string,bool> allowed){this.allowed=allowed??throw new ArgumentNullException(nameof(allowed));}
        static bool Text(string s)=>!string.IsNullOrWhiteSpace(s)&&s.Length<=256;
        static bool Time(double n)=>!double.IsNaN(n)&&!double.IsInfinity(n)&&n>=0;
        static bool Valid(DerivedAssessment r)=>r!=null&&Text(r.Id)&&Text(r.ClaimKey)&&Text(r.ValueKey)&&r.Sources!=null&&r.Sources.Length>=1&&r.Sources.Length<=16&&r.Sources.All(Text)&&r.Sources.Distinct(StringComparer.Ordinal).Count()==r.Sources.Length&&Enum.IsDefined(typeof(AssessmentStatus),r.Status)&&r.Revision>=0&&Time(r.UpdatedAt);
        bool Authorized(DerivedAssessment r)=>r.Sources.All(allowed);
        public bool Register(string id,string claim,string value,string[] sources,double now){
            var r=new DerivedAssessment{Id=id,ClaimKey=claim,ValueKey=value,Sources=sources,UpdatedAt=now,Status=AssessmentStatus.Unreviewed};
            Reconcile();
            if(!Valid(r)||!Authorized(r)||records.Count>=256||records.ContainsKey(id))return false;
            records.Add(id,r.Copy());return true;
        }
        public bool Review(string id,int expectedRevision,AssessmentStatus verdict,string evidenceId,double now){
            Reconcile();
            if(!Text(id)||!Text(evidenceId)||!allowed(evidenceId)||!Time(now)||!Enum.IsDefined(typeof(AssessmentStatus),verdict)||verdict==AssessmentStatus.Unreviewed||!records.TryGetValue(id,out var r)||r.Revision!=expectedRevision||r.Revision==int.MaxValue||now<r.UpdatedAt||r.Status==AssessmentStatus.Withdrawn)return false;
            if(!r.Sources.Contains(evidenceId,StringComparer.Ordinal)){
                if(r.Sources.Length>=16)return false;
                r.Sources=r.Sources.Concat(new[]{evidenceId}).ToArray();
            }
            r.Status=verdict;r.Revision++;r.UpdatedAt=now;return true;
        }
        public DerivedAssessment Find(string id)=>Text(id)&&records.TryGetValue(id,out var r)&&Authorized(r)?r.Copy():null;
        public void Reconcile(){foreach(var k in records.Keys.ToArray())if(!Authorized(records[k]))records.Remove(k);}
        public void PurgeSource(string id){foreach(var k in records.Keys.ToArray())if(records[k].Sources.Contains(id,StringComparer.Ordinal))records.Remove(k);}
        public DerivedAssessment[] Export()=>records.Values.Where(Authorized).OrderBy(r=>r.Id,StringComparer.Ordinal).Select(r=>r.Copy()).ToArray();
        public void Import(DerivedAssessment[] items){
            if(items==null||items.Length>256)throw new ArgumentException("assessments");
            var next=new Dictionary<string,DerivedAssessment>(StringComparer.Ordinal);
            var seen=new HashSet<string>(StringComparer.Ordinal);
            foreach(var r in items){if(!Valid(r)||!seen.Add(r.Id))throw new ArgumentException("assessment");if(Authorized(r))next.Add(r.Id,r.Copy());}
            records.Clear();foreach(var pair in next)records.Add(pair.Key,pair.Value);
        }
        public void Clear()=>records.Clear();
    }
}