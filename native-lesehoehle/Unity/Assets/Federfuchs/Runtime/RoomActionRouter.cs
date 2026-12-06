using System;
using UnityEngine;
namespace Federfuchs.Native
{
    [DisallowMultipleComponent]
    public sealed class RoomActionRouter : MonoBehaviour
    {
        public ReferenceRoomControls Controls;
        public Camera View;
        public RoomSeatInteraction Seat;
        public RoomReadingInteraction Reader;
        public RoomPropInteraction Props;
        public RecordLidInteraction Lid;
        public RoomWindowInteraction WindowAction;
        public Light ConsoleLamp;
        public Light[] ShelfLights;
        public string LastStatus {get; private set;}
        public int Revision {get; private set;}
        string executingAction;
        bool Run(string note) { if(Reader&&Reader.IsOpen&&!executingAction.StartsWith("reading.",StringComparison.Ordinal))Reader.Close();LastStatus=note; Revision++;return true; }
        bool Reject(string note) { LastStatus=note; return false; }
        public bool Execute(string action)
        {
            if(string.IsNullOrEmpty(action))return Reject("Aktion fehlt.");
            if(!isActiveAndEnabled) return Reject("Raum nicht bereit.");
            if (!Controls) return Reject("Raumsteuerung fehlt.");
            executingAction=action;
            switch (action)
            {
                case "seat.sofa": return Sit(0);
                case "seat.window": return Sit(1);
                case "seat.chair": return Sit(2);
                case "seat.pouf": return Sit(3);
                case "reading.shelf": return Read(0);
                case "reading.table": return Read(1);
                case "reading.window": return Read(2);
                case "seat.stand": if(!Seat || Seat.ActiveSeat<0)break;Seat.Stand();return Run("Aufgestanden.");
                case "reading.next": return Reader&&Reader.Turn(1)?Run(Reader.CurrentPage):Reject("Keine weitere Seite.");
                case "reading.previous": return Reader&&Reader.Turn(-1)?Run(Reader.CurrentPage):Reject("Keine vorherige Seite.");
                case "reading.close": if (!Reader) break; Reader.Close();return Run("Buch geschlossen.");
                case "hearth.toggle": return Controls.ToggleFire()?Run("Feuer brennt."):Run("Feuer aus. Glut kühlt ab.");
                case "hearth.embers": Controls.SetFire(false);return Run("Feuer zur Glut heruntergeregelt.");
                case "hearth.wood": return Controls.AddWood()?Run("Holz nachgelegt."):Reject("Der Kamin ist bereits voll.");
                case "lights.pendant": return Lamp(Controls.Ceiling);
                case "lights.sofa": return Lamp(Controls.Sofa);
                case "lights.reader": return Lamp(Controls.Window);
                case "lights.reader.on": if(!Controls.Window)break;Controls.Window.enabled=true;return Run("Leselicht an.");
                case "lights.reader.off": if(!Controls.Window)break;Controls.Window.enabled=false;return Run("Leselicht aus.");
                case "lights.console": return Lamp(ConsoleLamp);
                case "lights.shelves":
                    if (ShelfLights==null || ShelfLights.Length==0 || !ShelfLights[0]) break;
                    bool on=!ShelfLights[0].enabled; foreach(var item in ShelfLights) if(item)item.enabled=on;
                    return Run(on?"Regallicht an.":"Regallicht aus.");
                case "record.play":
                    if (!Controls.IsPlaying && Lid && !Lid.IsOpenForPlayback)return Reject("Erst die Haube öffnen.");
                    return Controls.TogglePlayback()?Run(Controls.IsPlaying?"Platte läuft.":"Platte pausiert."):Reject("Keine Audiodatei verfügbar.");
                case "record.next": return Controls.NextRecord()?Run("Platte: "+Controls.CurrentTitle):Reject("Keine weitere Platte verfügbar.");
                case "record.cabinet": return Run(Controls.ToggleCabinet()?"Plattenschrank öffnet.":"Plattenschrank schließt.");
                case "record.cover":
                    if(!Lid||!Lid.IsReady)break;
                    if(Controls.IsPlaying)return Reject("Erst die Platte pausieren.");
                    Lid.Toggle();return Run("Haube wird bewegt.");
                case "window.view":
                    if(!WindowAction || !WindowAction.IsBound)break;
                    WindowAction.Toggle();return Run(WindowAction.Status);
                case "prop.mug": return Prop(0);
                case "prop.throw": return Prop(1);
                case "prop.candle": return Prop(2);
                default: return Reject("Diese Aktion ist nicht freigegeben.");
            }
            return Reject("Objekt fehlt in dieser Raumversion.");
        }
        public static bool SharedWorldAction(string action)
        {
            if(string.IsNullOrEmpty(action))return false;
            return action.StartsWith("hearth.",StringComparison.Ordinal)||
                   action.StartsWith("lights.",StringComparison.Ordinal)||
                   action.StartsWith("record.",StringComparison.Ordinal)||
                   action=="window.view"||action=="prop.candle"||action=="prop.throw";
        }
        public bool Settled(string action)
        {
            if(action=="record.cover")return Lid&&Lid.IsSettled;
            if(action=="record.cabinet")return Controls&&Controls.CabinetSettled;
            if(action=="record.play")return Controls&&Controls.Music&&Controls.Music.isPlaying==Controls.IsPlaying;
            return isActiveAndEnabled;
        }
        bool Lamp(Light light){ if(!light)return Reject("Diese Lampe fehlt.");light.enabled=!light.enabled;return Run(light.enabled?"Licht an.":"Licht aus."); }
        bool Read(int n){if(!Reader||!Reader.isActiveAndEnabled)return Reject("Buch fehlt.");Reader.Open(n);return Reader.IsOpen?Run(Reader.CurrentPage):Reject("Buch konnte nicht geöffnet werden.");}
        bool Sit(int n){if(!Seat)return Reject("Sitzplatz fehlt.");int former=Seat.ActiveSeat;Seat.Toggle(n);return former!=Seat.ActiveSeat?Run(Seat.Status):Reject(Seat.Status);}
        bool Prop(int n){if(!Props||Props.Targets==null||n>=Props.Targets.Length||!Props.Targets[n])return Reject("Gegenstand fehlt.");return Props.ToggleWithResult(n)?Run(Props.Status):Reject(Props.Status);}
    }
}
