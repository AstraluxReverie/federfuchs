using System;
using System.Collections.Generic;
namespace Federfuchs.Qualia.Experimental {
    // Structured, host-owned memory; no disk, network or personal text collection.
    [Serializable] public sealed class Episode {
        public double Time;
        public string Kind, Subject, Value;
        public Episode Copy() => (Episode)MemberwiseClone();
    }
    public interface IEpisodeSink { void Append(Episode episode); }
    public sealed class EpisodeBuffer : IEpisodeSink {
        readonly Queue<Episode> items = new Queue<Episode>();
        readonly int capacity;
        public EpisodeBuffer(int capacity=256) {
            if(capacity<1) throw new ArgumentOutOfRangeException(nameof(capacity));
            this.capacity=capacity;
        }
        public void Append(Episode episode) {
            if(episode==null || double.IsNaN(episode.Time) || double.IsInfinity(episode.Time) || episode.Time<0 || string.IsNullOrWhiteSpace(episode.Kind) || string.IsNullOrWhiteSpace(episode.Subject)) throw new ArgumentException("Invalid episode");
            if(items.Count==capacity) items.Dequeue();
            items.Enqueue(episode.Copy());
        }
        public Episode[] Recall(string subject=null) {
            var result=new List<Episode>();
            foreach(var e in items) if(subject==null || StringComparer.Ordinal.Equals(subject,e.Subject)) result.Add(e.Copy());
            return result.ToArray();
        }
        public void Clear()=>items.Clear();
    }
}