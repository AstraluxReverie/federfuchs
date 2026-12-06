using System;
using System.Collections.Generic;
using System.Linq;
namespace Federfuchs.Qualia.Experimental {
    // Host-provided observations; unknown fields remain unknown, not invented.
    public sealed class BodyObservation {
        public string BodyId, RoomId, Posture;
        public double? X,Y,Z;
        public double ObservedAt;
        public BodyObservation Copy() => (BodyObservation)MemberwiseClone();
    }
    public sealed class BodyModel {
        BodyObservation last;
        public BodyObservation Snapshot => last?.Copy();
        static bool Valid(double? v)=>!v.HasValue||(!double.IsNaN(v.Value)&&!double.IsInfinity(v.Value));
        public bool Accept(BodyObservation observation) {
            if(observation==null||string.IsNullOrWhiteSpace(observation.BodyId)||!Valid(observation.ObservedAt)||observation.ObservedAt<0||!Valid(observation.X)||!Valid(observation.Y)||!Valid(observation.Z)) return false;
            if(last!=null&&(!StringComparer.Ordinal.Equals(last.BodyId,observation.BodyId)||observation.ObservedAt<=last.ObservedAt)) return false;
            last=observation.Copy();return true;
        }
        public void Clear()=>last=null;
    }
    public sealed class DecisionScore {
        public string Id; public double Relevance, InformationGain, Cost, Score; public bool Available;
    }
    public interface IDecisionPolicy {
        DecisionScore[] Evaluate(IEnumerable<Candidate> candidates,State snapshot);
    }
    public sealed class BaselineDecisionPolicy : IDecisionPolicy {
        static double Unit(double x)=>double.IsNaN(x)||double.IsInfinity(x)?0:Math.Max(0,Math.Min(1,x));
        public DecisionScore[] Evaluate(IEnumerable<Candidate> candidates,State snapshot) {
            return (candidates??Enumerable.Empty<Candidate>()).Where(x=>!string.IsNullOrWhiteSpace(x.Id)).Select(x=>new DecisionScore {
                Id=x.Id, Available=x.Available, Relevance=Unit(x.Relevance), InformationGain=Unit(snapshot.Uncertainty)*Unit(x.InformationGain), Cost=Unit(x.Cost),
                Score=Unit(x.Relevance)+Unit(snapshot.Uncertainty)*Unit(x.InformationGain)-Unit(x.Cost)
            }).OrderByDescending(x=>x.Available).ThenByDescending(x=>x.Score).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
        }
    }
}