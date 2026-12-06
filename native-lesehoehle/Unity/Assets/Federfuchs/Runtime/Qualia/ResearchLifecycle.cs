using System;
using System.Collections.Generic;
namespace Federfuchs.Qualia.Experimental {
    public enum ResearchPhase { Awake, Resting, Consolidating, Suspended }
    // Host-driven lifecycle. No background thread, automatic actuator or network.
    public sealed class ResearchLifecycle {
        readonly ResearchSession session;
        readonly Func<bool> allowRest;
        readonly double interval;
        double lastTime=-1, nextCycle;
        public ResearchPhase Phase {get;private set;}=ResearchPhase.Awake;
        public ResearchLifecycle(ResearchSession session,Func<bool> allowRest,double intervalSeconds=60){
            this.session=session??throw new ArgumentNullException(nameof(session));
            this.allowRest=allowRest??throw new ArgumentNullException(nameof(allowRest));
            if(!Valid(intervalSeconds)||intervalSeconds<=0)throw new ArgumentException("interval");interval=intervalSeconds;
        }
        static bool Valid(double n)=>!double.IsNaN(n)&&!double.IsInfinity(n)&&n>=0;
        public ReflectionProposal[] Tick(double now,bool active,bool enabled,int budget=8){
            if(!Valid(now)||now<lastTime||budget<0)throw new ArgumentException("tick");
            lastTime=now;
            session.Reconcile(now);
            if(!enabled){Phase=ResearchPhase.Suspended;return Array.Empty<ReflectionProposal>();}
            if(active||!allowRest()){Phase=ResearchPhase.Awake;nextCycle=now+interval;return Array.Empty<ReflectionProposal>();}
            if(Phase==ResearchPhase.Awake||Phase==ResearchPhase.Suspended){Phase=ResearchPhase.Resting;nextCycle=now+interval;return Array.Empty<ReflectionProposal>();}
            if(now<nextCycle)return Array.Empty<ReflectionProposal>();
            Phase=ResearchPhase.Consolidating;
            try{return session.Idle(now,budget);}
            finally{Phase=ResearchPhase.Resting;nextCycle=now+interval;}
        }
        public void Wake(){Phase=ResearchPhase.Awake;}
    }
}