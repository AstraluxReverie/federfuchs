using System;
using System.Collections.Generic;
namespace Federfuchs.Qualia.Experimental {
    // Mirrors the EXISTING audiobook.status envelope, position in seconds (not chapter v1 milliseconds).
    [Serializable] public sealed class AudiobookStatus {
        public string type,bookId;
        public double position;
        public bool playing,dialogue;
        public long revision;
    }
    public sealed class AudiobookObservationAdapter {
        readonly Func<string,bool> allowed;
        readonly Dictionary<string,long> revisions=new Dictionary<string,long>(StringComparer.Ordinal);
        public AudiobookObservationAdapter(Func<string,bool> allowed){this.allowed=allowed??throw new ArgumentNullException(nameof(allowed));}
        public Observation[] Accept(AudiobookStatus e){
            if(e==null||e.type!="audiobook.status"||string.IsNullOrWhiteSpace(e.bookId)||!allowed(e.bookId)||e.revision<0||double.IsNaN(e.position)||double.IsInfinity(e.position)||e.position<0)return Array.Empty<Observation>();
            // Same revision may carry a real playback/dialogue transition. Only reject strictly older revisions.
            if(revisions.TryGetValue(e.bookId,out var previous)&&e.revision<previous)return Array.Empty<Observation>();
            revisions[e.bookId]=e.revision;
            return new[]{new Observation{Id="media.playback",Kind=e.playing?"active":"inactive",Salience=e.playing?.4:0},new Observation{Id="media.dialogue",Kind=e.dialogue?"active":"inactive",Salience=e.dialogue?.7:0}};
        }
        public void Reset()=>revisions.Clear();
    }
}