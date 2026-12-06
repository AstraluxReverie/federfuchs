using System;
using System.Collections.Generic;
namespace Federfuchs.Qualia.Experimental {
    // Explicit, host-validated evaluations, not social attachment or subjective pleasure.
    public sealed class PreferenceModel {
        sealed class Entry {public double Value;public long Count;}
        readonly Dictionary<(string,string),Entry> entries=new Dictionary<(string,string),Entry>();
        readonly Func<string,string,bool> allowed;
        readonly int capacity;
        public PreferenceModel(Func<string,string,bool> allowed,int capacity=128){
            this.allowed=allowed??throw new ArgumentNullException(nameof(allowed));
            if(capacity<1)throw new ArgumentOutOfRangeException(nameof(capacity));this.capacity=capacity;
        }
        bool Valid(string a,string c)=>!string.IsNullOrWhiteSpace(a)&&!string.IsNullOrWhiteSpace(c)&&allowed(a,c);
        public double? Estimate(string a,string c)=>!Valid(a,c)?(double?)null:entries.TryGetValue((a,c),out var e)?e.Value:0;
        public bool ObserveEvaluation(string a,string c,double evaluation){
            if(!Valid(a,c)||double.IsNaN(evaluation)||double.IsInfinity(evaluation)||evaluation< -1||evaluation>1)return false;
            if(!entries.TryGetValue((a,c),out var e)){if(entries.Count>=capacity)return false;e=new Entry();entries.Add((a,c),e);}
            if(e.Count<long.MaxValue)e.Count++;
            e.Value+=.2*(evaluation-e.Value);return true;
        }
        public void Reconcile(){foreach(var k in new List<(string,string)>(entries.Keys))if(!allowed(k.Item1,k.Item2))entries.Remove(k);}
        public void Reset()=>entries.Clear();
    }
}