using System;
using System.Collections.Generic;
using System.Linq;
namespace Federfuchs.Qualia.Experimental {
    // All outputs remain hypotheses or metadata decisions, never observations.
    public enum ReflectionVerdict { Pending, Accepted, Rejected, Revoked }
    public sealed class ReflectionProposal {
        public string Id {get;internal set;}
        public string[] SourceIds {get;internal set;}
        public string Category {get;internal set;}
        public double CreatedAt {get;internal set;}
        public ReflectionVerdict Verdict {get;internal set;}
        public string Origin => "synthetic-hypothesis";
        internal ReflectionProposal Copy()=>new ReflectionProposal{Id=Id,SourceIds=(string[])SourceIds.Clone(),Category=Category,CreatedAt=CreatedAt,Verdict=Verdict};
    }
    public sealed class ReflectionEngine {
        readonly MemoryDynamics memory;
        readonly Func<bool> idleAllowed;
        readonly Func<string,string,bool> categoryAllowed;
        readonly Dictionary<string,ReflectionProposal> pending=new Dictionary<string,ReflectionProposal>(StringComparer.Ordinal);
        readonly int capacity;
        long sequence;
        public ReflectionEngine(MemoryDynamics memory,Func<bool> idleAllowed,Func<string,string,bool> categoryAllowed,int capacity=128){
            this.memory=memory??throw new ArgumentNullException(nameof(memory));
            this.idleAllowed=idleAllowed??throw new ArgumentNullException(nameof(idleAllowed));
            this.categoryAllowed=categoryAllowed??throw new ArgumentNullException(nameof(categoryAllowed));
            if(capacity<1)throw new ArgumentOutOfRangeException(nameof(capacity));this.capacity=capacity;
        }
        static void Validate(double now){if(double.IsNaN(now)||double.IsInfinity(now)||now<0)throw new ArgumentOutOfRangeException(nameof(now));}
        bool SourcesAvailable(ReflectionProposal p,double now)=>p.SourceIds.All(id=>memory.Inspect(id,now)!=null);
        public void Reconcile(double now){
            Validate(now);
            foreach(var key in pending.Keys.ToArray())if(!SourcesAvailable(pending[key],now))pending.Remove(key);
        }
        public ReflectionProposal[] RunIdle(double now,int budget=8){
            Validate(now);if(budget<0)throw new ArgumentOutOfRangeException(nameof(budget));
            Reconcile(now);
            if(!idleAllowed())return Array.Empty<ReflectionProposal>();
            memory.Consolidate(now);
            var results=new List<ReflectionProposal>();
            foreach(var h in memory.Dream(now,Math.Min(budget,capacity-pending.Count))){
                if(pending.Values.Any(p=>p.Category==h.SuggestedCategory&&p.SourceIds.SequenceEqual(h.SourceIds)))continue;
                var p=new ReflectionProposal{Id="reflection-"+(++sequence),SourceIds=(string[])h.SourceIds.Clone(),Category=h.SuggestedCategory,CreatedAt=now,Verdict=ReflectionVerdict.Pending};
                pending.Add(p.Id,p);results.Add(p.Copy());
            }
            return results.ToArray();
        }
        public ReflectionProposal[] Review(double now){
            Reconcile(now);return pending.Values.OrderBy(p=>p.CreatedAt).ThenBy(p=>p.Id,StringComparer.Ordinal).Select(p=>p.Copy()).ToArray();
        }
        // Host controls approval. Accepting a proposal changes only ONE authorized trace category.
        public bool Decide(string proposalId,string targetId,bool accept,double now){
            Validate(now);Reconcile(now);
            if(!pending.TryGetValue(proposalId,out var p)||p.Verdict!=ReflectionVerdict.Pending||now<p.CreatedAt)return false;
            if(!accept){p.Verdict=ReflectionVerdict.Rejected;return true;}
            if(!p.SourceIds.Contains(targetId,StringComparer.Ordinal)||!categoryAllowed(targetId,p.Category))return false;
            if(!memory.Recategorize(targetId,p.Category))return false;
            p.Verdict=ReflectionVerdict.Accepted;return true;
        }
        public void ClearProposals()=>pending.Clear();
    }
}