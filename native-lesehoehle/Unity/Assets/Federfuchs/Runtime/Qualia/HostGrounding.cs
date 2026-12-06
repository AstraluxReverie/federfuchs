using System;
using System.Collections.Generic;
using System.Linq;
namespace Federfuchs.Qualia.Experimental {
    // Features of explicitly supplied virtual-scene PCM only. No microphone or recording.
    public sealed class AudioFeatures {
        public double Rms,Peak,ZeroCrossingRate,Duration;
    }
    public static class SceneAudioAnalysis {
        public static AudioFeatures Analyze(float[] samples,int sampleRate){
            if(samples==null||sampleRate<8000||sampleRate>192000||samples.Length<2||samples.Length>sampleRate*2)throw new ArgumentException("audio window");
            double sum=0,peak=0;int crossings=0;
            for(int i=0;i<samples.Length;i++){
                double v=samples[i];if(double.IsNaN(v)||double.IsInfinity(v)||Math.Abs(v)>1)throw new ArgumentException("audio sample");
                sum+=v*v;peak=Math.Max(peak,Math.Abs(v));
                if(i>0&&((samples[i-1]<0)!=(v<0)))crossings++;
            }
            return new AudioFeatures{Rms=Math.Sqrt(sum/samples.Length),Peak=peak,ZeroCrossingRate=(double)crossings/(samples.Length-1),Duration=(double)samples.Length/sampleRate};
        }
    }
    public sealed class GroundedLanguageContext {
        public string ContextId;
        public SensorySummary[] CurrentEvidence;
        public RecallTrace[] RelatedMemories;
        public SpatialObservation[] LastKnownLocations;
    }
    // Explicit, trusted host cue selection. No automatic transcription or language-model request.
    public sealed class LanguageGrounding {
        readonly ResearchSession session;
        public LanguageGrounding(ResearchSession session){this.session=session??throw new ArgumentNullException(nameof(session));}
        public GroundedLanguageContext Build(string context,string[] cues,string[] objects,double now){
            if(string.IsNullOrWhiteSpace(context)||context!=session.CurrentContext||double.IsNaN(now)||double.IsInfinity(now)||now<0)return null;
            if(cues==null||objects==null||cues.Length>16||objects.Length>16||cues.Any(string.IsNullOrWhiteSpace)||objects.Any(string.IsNullOrWhiteSpace))throw new ArgumentException("grounding inputs");
            return new GroundedLanguageContext{ContextId=context,CurrentEvidence=session.Senses.Review(context,now),
                RelatedMemories=cues.SelectMany(c=>session.Memory.Recall(c,now)).GroupBy(t=>t.Id).Select(g=>g.First()).OrderByDescending(t=>t.Strength).ThenBy(t=>t.Id,StringComparer.Ordinal).Take(16).ToArray(),
                LastKnownLocations=objects.Distinct(StringComparer.Ordinal).Select(session.Space.LastKnown).Where(x=>x!=null&&x.RoomId==context).ToArray()};
        }
    }
    // Existing host must implement authenticated, encrypted compare-and-swap storage.
    public sealed class CheckpointEnvelope {
        public string Owner,Epoch;
        public long Revision;
        public SessionCheckpoint Checkpoint;
    }
    public interface IVersionedCheckpointStore {
        CheckpointEnvelope Load(string owner);
        bool CompareAndSwap(string owner,string epoch,long expectedRevision,SessionCheckpoint next);
    }
    public sealed class VersionedCheckpointPort : ICheckpointPort {
        readonly IVersionedCheckpointStore store;
        readonly string owner;
        readonly Func<bool> allowed;
        readonly Func<string> epoch;
        long revision=-1;
        string loadedEpoch;
        public VersionedCheckpointPort(IVersionedCheckpointStore store,string owner,Func<bool> allowed,Func<string> epoch){
            this.store=store??throw new ArgumentNullException(nameof(store));
            if(string.IsNullOrWhiteSpace(owner))throw new ArgumentException("owner");
            this.owner=owner;this.allowed=allowed??throw new ArgumentNullException(nameof(allowed));this.epoch=epoch??throw new ArgumentNullException(nameof(epoch));
        }
        public SessionCheckpoint Load(){
            revision=-1;loadedEpoch=null;
            if(!allowed())return null;
            var expected=epoch();if(string.IsNullOrWhiteSpace(expected))return null;
            var record=store.Load(owner);
            if(!allowed()||epoch()!=expected||record==null||record.Owner!=owner||record.Epoch!=expected||record.Revision<0)return null;
            revision=record.Revision;loadedEpoch=expected;return record.Checkpoint;
        }
        public bool TrySave(SessionCheckpoint checkpoint){
            if(checkpoint==null||revision<0||revision==long.MaxValue||!allowed()||epoch()!=loadedEpoch)return false;
            if(!store.CompareAndSwap(owner,loadedEpoch,revision,checkpoint)){revision=-1;return false;}
            revision++;return true;
        }
    }
}