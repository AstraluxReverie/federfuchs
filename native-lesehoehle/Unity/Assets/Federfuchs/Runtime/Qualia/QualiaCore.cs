using System;
using System.Collections.Generic;
using System.Linq;
namespace Federfuchs.Qualia.Experimental {
    // Functional variables only; not evidence of subjective experience.
    public struct Observation { public string Id, Kind; public double Salience, Novelty, Uncertainty; }
    public struct Candidate { public string Id; public double Relevance, InformationGain, Cost; public bool Available; }
    [Serializable] public sealed class State {
        public double Time, Activation, Uncertainty;
        public string Focus, LastAction, LastOutcome;
        public State Copy() => (State)MemberwiseClone();
    }
    public sealed class Core {
        State state = new State();
        readonly IEpisodeSink episodes;
        readonly IDecisionPolicy policy;
        public BodyModel Body { get; } = new BodyModel();
        public Core(IEpisodeSink episodes=null, IDecisionPolicy policy=null) { this.episodes=episodes; this.policy=policy??new BaselineDecisionPolicy(); }
        public State Snapshot => state.Copy();
        static double Unit(double x) => double.IsNaN(x)||double.IsInfinity(x)?0:Math.Max(0,Math.Min(1,x));
        public void Restore(State saved) {
            if(saved==null||double.IsNaN(saved.Time)||double.IsInfinity(saved.Time)||saved.Time<0) throw new ArgumentException("Invalid snapshot");
            state=saved.Copy(); state.Activation=Unit(state.Activation); state.Uncertainty=Unit(state.Uncertainty);
        }
        public void Advance(double elapsed,IEnumerable<Observation> observations) {
            if(double.IsNaN(elapsed)||double.IsInfinity(elapsed)||elapsed<0||double.IsInfinity(state.Time+elapsed)) throw new ArgumentOutOfRangeException(nameof(elapsed));
            var items=(observations??Enumerable.Empty<Observation>()).Where(x=>!string.IsNullOrEmpty(x.Id)).OrderByDescending(x=>Unit(x.Salience)*.6+Unit(x.Novelty)*.4).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
            var a=1-Math.Exp(-elapsed/4); var u=1-Math.Exp(-elapsed/8);
            double targetA=items.Length==0?0:Unit(items[0].Salience)*.6+Unit(items[0].Novelty)*.4;
            double targetU=items.Length==0?state.Uncertainty:items.Average(x=>Unit(x.Uncertainty));
            state.Activation+=a*(targetA-state.Activation); state.Uncertainty+=u*(targetU-state.Uncertainty);
            var oldFocus=state.Focus;
            state.Focus=items.Length==0?null:items[0].Id; state.Time+=elapsed;
            if(state.Focus!=null && !StringComparer.Ordinal.Equals(oldFocus,state.Focus)) episodes?.Append(new Episode{Time=state.Time,Kind="focus",Subject=state.Focus});
        }
        public DecisionScore[] Explain(IEnumerable<Candidate> candidates) {
            return policy.Evaluate(candidates,Snapshot);
        }
        public string Suggest(IEnumerable<Candidate> candidates) {
            var allowed=(candidates??Enumerable.Empty<Candidate>()).Where(x=>x.Available&&!string.IsNullOrWhiteSpace(x.Id)).ToArray();
            var ids=new HashSet<string>(allowed.Select(x=>x.Id),StringComparer.Ordinal);
            return (Explain(allowed)??Array.Empty<DecisionScore>()).Where(x=>x!=null&&x.Available&&ids.Contains(x.Id)&&x.Score>0&&!double.IsInfinity(x.Score)).OrderByDescending(x=>x.Score).ThenBy(x=>x.Id,StringComparer.Ordinal).FirstOrDefault()?.Id;
        }
        public void ObserveOutcome(string actionId,string outcome) {
            if(string.IsNullOrWhiteSpace(actionId)||string.IsNullOrWhiteSpace(outcome)) throw new ArgumentException("Acknowledged action and outcome required");
            state.LastAction=actionId; state.LastOutcome=outcome;
            episodes?.Append(new Episode{Time=state.Time,Kind="outcome",Subject=actionId,Value=outcome});
        }
    }
}