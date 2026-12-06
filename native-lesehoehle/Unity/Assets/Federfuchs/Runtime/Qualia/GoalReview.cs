using System;
using System.Collections.Generic;
using System.Linq;
namespace Federfuchs.Qualia.Experimental {
    [Serializable] public sealed class PredictionStat { public string Action,Context;public double Success,Failure; }
    [Serializable] public sealed class PreferenceStat { public string Action,Context;public double Value;public long Count; }
    public sealed class GoalProposal {
        public string Action,Reason;
        public double Score,ExpectedSuccess;
        public string Origin=>"functional-proposal";
    }
    // Generates suggestions from the host's available candidates; never invents or executes actions.
    public sealed class GoalReview {
        readonly ResearchSession session;
        public GoalReview(ResearchSession session){this.session=session??throw new ArgumentNullException(nameof(session));}
        public GoalProposal[] Propose(IEnumerable<Candidate> options,string context,int limit=5){
            if(string.IsNullOrWhiteSpace(context)||limit<0)throw new ArgumentException("goal review");
            if(!StringComparer.Ordinal.Equals(context,session.CurrentContext))return Array.Empty<GoalProposal>();
            var candidates=(options??Enumerable.Empty<Candidate>()).Where(c=>c.Available&&!string.IsNullOrWhiteSpace(c.Id)).ToArray();
            var allowed=new HashSet<string>(candidates.Select(c=>c.Id),StringComparer.Ordinal);
            return session.Core.Explain(candidates).Where(s=>s!=null&&s.Available&&allowed.Contains(s.Id)&&s.Score>0&&!double.IsInfinity(s.Score))
                .Select(s=>new{Score=s,Probability=session.Prediction.Estimate(s.Id,context)})
                .Where(x=>x.Probability.HasValue)
                .OrderByDescending(x=>x.Score.Score).ThenBy(x=>x.Score.Id,StringComparer.Ordinal).Take(limit)
                .Select(x=>new GoalProposal{Action=x.Score.Id,Score=x.Score.Score,ExpectedSuccess=x.Probability.Value,Reason="Adaptive score; host confirmation required"}).ToArray();
        }
    }
}