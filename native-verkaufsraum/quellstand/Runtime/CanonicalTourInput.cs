using UnityEngine;
namespace Federfuchs.Native
{
    [DefaultExecutionOrder(-50), RequireComponent(typeof(CharacterController)), DisallowMultipleComponent]
    public sealed class CanonicalTourInput : MonoBehaviour
    {
        public Camera View;
        public CanonicalKitchenCup KitchenCup;
        public CanonicalNookShelfBook ShelfBook;
        public CanonicalDollhouseView Dollhouse;
        public float ReturnBelowY=-6.1f;
        Vector3 spawn;
        Quaternion originalHeading;
        CharacterController body;
        TouchWalk walk;
        CanonicalHints hints;
        CanonicalHearthTouchMenu hearthMenu;
        CanonicalNookRecordTouchMenu recordMenu;
        CanonicalSalonSeat OwnSeat
        {
            get { var seat=CanonicalSalonSeat.Active; return seat&&seat.IsOccupiedBy(walk)?seat:null; }
        }
        CanonicalNookSofaSeat OwnSofa
        {
            get { var seat=CanonicalNookSofaSeat.Active; return seat&&seat.IsOccupiedBy(walk)?seat:null; }
        }
        CanonicalNookWindowVisitorSeat OwnWindow
        {
            get { var seat=CanonicalNookWindowVisitorSeat.Active; return seat&&seat.IsOccupiedBy(walk)?seat:null; }
        }
        int tap=-1;
        Rect lastSafeArea;
        Vector2Int lastDimensions;
        bool mouseArmed;
        float began;
        Vector2 start;
        string notice="Zum Eingang gehen und die Tür antippen.";
        float until;

        void Awake()
        {
            body=GetComponent<CharacterController>();walk=GetComponent<TouchWalk>();hints=GetComponent<CanonicalHints>();spawn=transform.position;originalHeading=transform.rotation;
            hearthMenu=GetComponent<CanonicalHearthTouchMenu>();
            recordMenu=GetComponent<CanonicalNookRecordTouchMenu>();
            lastDimensions=new Vector2Int(Screen.width,Screen.height);lastSafeArea=Screen.safeArea;until=Time.unscaledTime+8f;
        }
        void ClearTap(){tap=-1;mouseArmed=false;}
        void OnDisable(){ClearTap();CanonicalShopBookUse.CloseFor(walk);}
        void OnApplicationFocus(bool focused){if(!focused)ClearTap();}
        void OnApplicationPause(bool paused){if(paused)ClearTap();}
        void Update()
        {
            if(transform.position.y<ReturnBelowY){
                var seat=OwnSeat;
                if(seat)seat.TryStand();
                var sofa=OwnSofa;
                if(sofa)sofa.ReleaseForReturn(walk);
                if(ShelfBook)ShelfBook.Close(walk);
                CanonicalShopBookUse.CloseFor(walk);
                var window=OwnWindow;
                if(window)window.ReleaseForReturn(walk);
                if(hearthMenu)hearthMenu.Dismiss();
                if(recordMenu)recordMenu.Dismiss();
                if(KitchenCup)KitchenCup.ReturnToHome(transform);
                body.enabled=false; transform.SetPositionAndRotation(spawn,originalHeading);
                if(walk)walk.ResetAfterReturn(); Physics.SyncTransforms(); body.enabled=true;
                ClearTap(); Notice("Du bist wieder am Straßenstart.");return;
            }
            var safe=Screen.safeArea;
            var dims=new Vector2Int(Screen.width,Screen.height);
            if(safe!=lastSafeArea||dims!=lastDimensions)
            {ClearTap();if(ShelfBook)ShelfBook.Close(walk);CanonicalShopBookUse.CloseFor(walk);lastSafeArea=safe;lastDimensions=dims;return;}
#if ENABLE_LEGACY_INPUT_MANAGER
            if(Input.touchCount>1){ClearTap();return;}
            float maxDist=Mathf.Max(11f,Mathf.Min(safe.width,safe.height)*.018f);
            if(Input.touchCount==1)
            {
                mouseArmed=false;
                var t=Input.GetTouch(0);
                if(t.phase==TouchPhase.Began&&safe.Contains(t.position)){tap=t.fingerId;start=t.position;began=Time.unscaledTime;}
                if(t.fingerId!=tap)return;
                if(Vector2.Distance(start,t.position)>maxDist||t.phase==TouchPhase.Canceled){tap=-1;return;}
                if(t.phase==TouchPhase.Ended){tap=-1;if(Time.unscaledTime-began<=.35f&&safe.Contains(t.position))TryAt(t.position);}
            }
            else
            {
                tap=-1;
                // Editor validation fallback only; iPhone uses touch.
                if(!Application.isMobilePlatform&&Input.GetMouseButtonDown(0))
                {
                    start=Input.mousePosition;began=Time.unscaledTime;mouseArmed=safe.Contains(start);
                }
                if(!Application.isMobilePlatform&&Input.GetMouseButtonUp(0))
                {
                    bool accepted=mouseArmed;mouseArmed=false;
                    if(accepted&&Time.unscaledTime-began<=.35f&&safe.Contains(Input.mousePosition)&&
                       Vector2.Distance(start,Input.mousePosition)<=maxDist)TryAt(Input.mousePosition);
                }
            }
#endif
        }
        void TryAt(Vector2 p)
        {
            if(Dollhouse)
            {
                bool startedOnMode=Dollhouse.Consumes(start), endedOnMode=Dollhouse.Consumes(p);
                if(startedOnMode||endedOnMode||Dollhouse.Active)
                {
                    if(startedOnMode&&endedOnMode)Dollhouse.TryToggle(walk);
                    return; // observation mode never dispatches interior object/door input
                }
            }
            if(CanonicalShopBookUse.HandleOverlay(walk,start,p))return;
            if(ShelfBook&&ShelfBook.TryHandle(walk,start,p))return;
            if(hearthMenu&&hearthMenu.TryHandle(start,p))return;
            if(recordMenu&&recordMenu.TryHandle(start,p))return;
            if(hints)
            {
                bool startedOnHint=hints.Consumes(start), endedOnHint=hints.Consumes(p);
                if(startedOnHint!=endedOnHint)return;
                if(endedOnHint){hints.TryToggle(p);return;}
            }
            var activeSeat=OwnSeat;
            if(activeSeat){if(activeSeat.TryStand())Notice(activeSeat.Status);return;}
            var activeSofa=OwnSofa;
            if(activeSofa){activeSofa.TryStand(walk);Notice(activeSofa.Status);return;}
            var activeWindow=OwnWindow;
            if(activeWindow){activeWindow.TryStand(walk);Notice(activeWindow.Status);return;}
            if(CanonicalShopLightingMode.HandleTap(walk,start,p))return;
            if(!View||!Physics.SphereCast(View.ScreenPointToRay(p),.035f,out var hit,2.4f,~0,QueryTriggerInteraction.Collide))return;
            if(hit.collider==body)return;
            if(ShelfBook&&ShelfBook.TryOpen(walk,hit))
            {if(hearthMenu)hearthMenu.Dismiss();if(recordMenu)recordMenu.Dismiss();return;}
            if(hearthMenu&&hearthMenu.TryOpen(hit.collider,p))
            {if(recordMenu)recordMenu.Dismiss();return;}
            if(recordMenu&&recordMenu.TryOpen(hit.collider,p))
            {if(hearthMenu)hearthMenu.Dismiss();return;}
            if(TryAuthoredRoomObject(hit))return;
            var seat=hit.collider.GetComponentInParent<CanonicalSalonSeat>();
            if(seat)
            {
                if(seat.TrySit(walk))Notice("Sitzansicht. Antippen zum Aufstehen.");
                else if(!string.IsNullOrEmpty(seat.Status))Notice(seat.Status);
                return;
            }
            var sofa=hit.collider.GetComponentInParent<CanonicalNookSofaSeat>();
            if(sofa)
            {
                sofa.TrySit(walk);
                if(!string.IsNullOrEmpty(sofa.Status))Notice(sofa.Status);
                return;
            }
            var window=hit.collider.GetComponentInParent<CanonicalNookWindowVisitorSeat>();
            if(window)
            {
                window.TrySit(walk);
                if(!string.IsNullOrEmpty(window.Status))Notice(window.Status);
                return;
            }
            var cup=hit.collider.GetComponentInParent<CanonicalKitchenCup>();
            if(!cup&&KitchenCup&&KitchenCup.OwnsReturnSurface(hit.collider,transform))cup=KitchenCup;
            if(cup)
            {
                cup.TryToggle(transform);
                Notice(cup.Status);
                return;
            }
            var pair=hit.collider.GetComponentInParent<CanonicalPortalPair>();
            if(pair)
            {
                if(!pair.IsMoving)
                    Notice(pair.IsOpen
                        ?(pair.TryClose(transform)?"Eingang schließt.":"Geh näher heran oder aus dem Schwenkbereich.")
                        :(pair.TryOpen(transform)?"Eingang öffnet.":"Geh näher heran oder aus dem Schwenkbereich."));
                return;
            }
            var lamp=hit.collider.GetComponentInParent<CanonicalLamp>();
            if(lamp)
            {
                lamp.TryToggle(transform);
                Notice(lamp.Status);
                return;
            }
            var lio=hit.collider.GetComponentInParent<LioResident>();
            if(lio)
            {
                if(!lio.TrySetPose(LioResident.Pose.Wave))Notice(lio.Status);
                return;
            }
            var door=hit.collider.GetComponentInParent<CanonicalPortal>();
            if(!door)return; // A wall or another solid has priority.
            if(door.Sealed){Notice("Dieser Durchgang bleibt geschlossen.");return;}
            if(door.IsMoving)return;
            Notice(door.IsOpen
                ?(door.TryClose(transform)?"Tür schließt.":"Geh näher heran oder aus dem Schwenkbereich.")
                :(door.TryOpen(transform)?"Tür öffnet.":door.PortalId=="salon"&&door.Leaf&&
                    transform.position.x<door.Leaf.position.x-.12f&&
                    (transform.position-door.Leaf.position).sqrMagnitude<2.4f*2.4f
                    ?"Zum Öffnen einen Schritt zurück ins Antiquariat gehen."
                    :"Geh näher heran oder aus dem Schwenkbereich."));
        }
        // A single already-resolved, nearest hit: never search through a wall
        // or fall through to a seat/door after an object accepts the gesture.
        bool TryAuthoredRoomObject(RaycastHit hit)
        {
            if(!walk||!walk.isActiveAndEnabled||!hit.collider||
                hit.collider.gameObject.scene!=gameObject.scene)return false;
            var target=hit.collider;
            var catalogue=target.GetComponentInParent<CanonicalShopShelfCatalogue>();
            if(catalogue&&catalogue.TrySelect(walk,target,out var title)){Notice(title);return true;}
            var book=target.GetComponentInParent<CanonicalShopBookUse>();
            if(book&&book.TryUse(walk,target)){Notice(book.Status);return true;}
            var drawers=target.GetComponentInParent<CanonicalShopDrawersUse>();
            if(drawers&&drawers.TryUse(walk,target)){Notice(drawers.Status);return true;}
            var cupboards=target.GetComponentInParent<CanonicalShopCupboardsUse>();
            if(cupboards&&cupboards.TryUse(walk,target)){Notice(cupboards.Status);return true;}
            var ladder=target.GetComponentInParent<CanonicalShopLadderUse>();
            if(ladder&&ladder.TryUse(walk,target)){Notice(ladder.Status);return true;}
            var vitrine=target.GetComponentInParent<CanonicalShopVitrineUse>();
            if(vitrine&&vitrine.TryUse(walk,target)){Notice(vitrine.Status);return true;}
            var register=target.GetComponent<CanonicalShopRegisterUse>();
            if(register&&register.TryUse(walk,target)){Notice(register.Status);return true;}
            var recoveredBell=target.GetComponent<CanonicalShopBellRecoveryUse>();
            if(recoveredBell&&recoveredBell.TryUse(walk,target))return true;
            var shopLamp=target.GetComponent<CanonicalShopLampRecoveryUse>();
            if(shopLamp&&shopLamp.TryUse(walk,target)){Notice(shopLamp.Status);return true;}
            var window=target.GetComponent<CanonicalNookWindowLookUse>();
            if(window&&window.TryUse(walk,target,hit.point)){Notice(window.Status);return true;}
            var drawer=target.GetComponentInParent<CanonicalWritingDeskDrawerUse>();
            if(drawer&&drawer.TryUse(walk,target)){if(!string.IsNullOrEmpty(drawer.Status))Notice(drawer.Status);return true;}
            var curtain=target.GetComponentInParent<CanonicalSalonLecternUse>();
            if(curtain&&curtain.TryUse(walk,target))return true;
            var tapFixture=target.GetComponentInParent<CanonicalKitchenTapUse>();
            if(tapFixture&&tapFixture.TryUse(walk,target))return true;
            var brass=target.GetComponent<CanonicalNookShelfLampTouchUse>();
            if(brass&&brass.TryUse(walk,target))return true;
            return false;
        }
        void Notice(string text){notice=text;until=Time.unscaledTime+3f;}
        void OnGUI()
        {
            if(hints&&!hints.Visible)return;
            if(ShelfBook&&ShelfBook.IsOpenFor(walk))return;
            var sofa=OwnSofa;
            var window=OwnWindow;
            bool seated=OwnSeat!=null||sofa!=null||window!=null;
            if(!seated&&Time.unscaledTime>until)return;
            Rect s=Screen.safeArea;
            float width=Mathf.Min(440,s.width-20f);
            if(width<100)return;
            float top=hints?Screen.height-CanonicalHints.TapRect.yMin+6f:Screen.height-s.yMax+12f;
            string text=seated?"Sitzansicht. Antippen zum Aufstehen.":notice;
            if(sofa&&Time.unscaledTime<=until&&notice==sofa.Status&&notice.StartsWith("Der Blickweg"))text=notice;
            if(window&&Time.unscaledTime<=until&&notice==window.Status&&notice.StartsWith("Der Blickweg"))text=notice;
            GUI.Box(new Rect(s.center.x-width*.5f,top,width,38),text);
        }
    }
}
