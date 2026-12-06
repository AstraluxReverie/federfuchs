using System;
using System.Collections.Generic;
using UnityEngine;
using Federfuchs.Native;
namespace Federfuchs.Qualia.Experimental {
    // Opt-in, read-only adapter. Does not control the player, room, audio, or avatar.
    [DisallowMultipleComponent]
    public sealed class QualiaRoomObserver : MonoBehaviour {
        public ReferenceRoomControls Room;
        [Min(.1f)] public float SampleInterval= .5f;
        ResearchSession session;
        readonly Core standalone=new Core();
        Core core=>session?.Core??standalone;
        public void Bind(ResearchSession value){session=value??throw new ArgumentNullException(nameof(value));previous.Clear();elapsed=0;}
        public void Unbind(){session=null;previous.Clear();elapsed=0;}
        readonly List<Observation> observations=new List<Observation>();
        readonly Dictionary<string,bool> previous=new Dictionary<string,bool>();
        float elapsed;
        public State Snapshot=>core.Snapshot;
        public event Action<State> Sampled;
        void OnEnable(){elapsed=0;previous.Clear();}
        void Update(){
            if(!Room){elapsed=0;return;}
            elapsed+=Time.deltaTime;
            if(elapsed<Mathf.Max(.1f,SampleInterval))return;
            observations.Clear();
            if(Room.Ceiling) Add("room.light.ceiling",Room.Ceiling.isActiveAndEnabled,.3);
            if(Room.Sofa) Add("room.light.sofa",Room.Sofa.isActiveAndEnabled,.3);
            if(Room.Window) Add("room.light.window",Room.Window.isActiveAndEnabled,.3);
            if(Room.Hearth) Add("room.light.hearth",Room.Hearth.isActiveAndEnabled,.6);
            if(Room.Music) Add("room.audio.playing",Room.Music.isPlaying,.5);
            if(session==null)core.Advance(elapsed,observations);else session.Observe(elapsed,observations,"room",0);elapsed=0;Sampled?.Invoke(core.Snapshot);
        }
        void Add(string id,bool active,double weight){
            bool old; bool known=previous.TryGetValue(id,out old);
            previous[id]=active;
            observations.Add(new Observation{Id=id,Kind=active?"active":"inactive",Salience=active?weight:0,Novelty=known&&old!=active?1:0,Uncertainty=0});
        }
        public void Restore(State snapshot){core.Restore(snapshot);previous.Clear();elapsed=0;}
    }
}