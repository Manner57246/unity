using System.Collections.Generic;
using UnityEngine;

namespace SuperDodgeball
{
    public sealed partial class DodgeCrowd
    {
        enum Duty { Off, Dispatch, Technician, Visitor }
        sealed class CrewDeck
        {
            internal GameObject floor;
            internal Duty[] roster;
            internal LineRenderer[] lamps;
            internal int litPort = -1;
            internal readonly List<GameObject> uniforms = new();
            internal readonly List<int> visitors = new();
        }

        static readonly DodgeItem[] DispatchItems = { DodgeItem.AirHorn, DodgeItem.Decoy };
        static readonly DodgeItem[] TestArticles = { DodgeItem.SpringShoes, DodgeItem.Decoy };
        const int Navy = 0x344b59, Ink = 0x293d48, Canvas = 0xd1b993, Paper = 0xeee8d4;
        const int Orange = 0xe28241, Ochre = 0xe5b949, Sea = 0x468a91, Tape = 0xe0e8bb;
        readonly Dictionary<DodgeVenue, CrewDeck> decks = new();
        readonly List<GameObject> stadiumChairs = new(), campusWardrobe = new();
        readonly List<(Renderer renderer, MaterialPropertyBlock original, bool stripe)> platforms = new();
        readonly List<(TextMesh label, string original, int section, bool title)> sectionSigns = new();
        readonly List<Mesh> crewMeshes = new();
        Material crewPaint;
        DodgeVenue requestedAudience = DodgeVenue.Gym;
        CrewDeck currentDeck;
        bool crewReady;

        public void SetAudienceVenue(DodgeVenue venue)
        {
            requestedAudience = venue;
            if (!crewReady || (DodgeApp.Active && !DodgeApp.Instance.Clubhouse)) return;
            bool field = venue == DodgeVenue.Warehouse || venue == DodgeVenue.Flume;
            if (!field && currentDeck == null) return;
            if (field && decks.TryGetValue(venue, out var existing) && existing == currentDeck) return;

            if (Pending && !DodgeGame.IsReplica)
            {
                Pending = false;
                if (prop) Destroy(prop.gameObject);
                if (ring) ring.enabled = false;
            }
            if (currentDeck != null) ShowDeck(currentDeck, false);
            if (!field) currentDeck = null;
            else
            {
                if (!crewPaint) PrepareCrewDecks();
                if (!decks.TryGetValue(venue, out currentDeck)) decks[venue] = currentDeck = MakeDeck(venue);
            }
            for (int i = 0; i < SpectatorCount; i++)
            {
                bool present = !field || currentDeck.roster[i] != Duty.Off;
                if (!present && spectators[i].Reacting) spectators[i].ResetPose(false);
                seats[i].body.parent.gameObject.SetActive(present);
                if (present && !spectators[i].Reacting)
                {
                    seats[i].body.localRotation = Quaternion.identity;
                    seats[i].head.localRotation = Quaternion.identity;
                    seats[i].arm.localRotation = Quaternion.Euler(field ? 142 : -15, 0, -25);
                }
            }
            foreach (var chair in stadiumChairs) chair.SetActive(!field);
            foreach (var garment in campusWardrobe) garment.SetActive(!field);
            foreach (var p in platforms)
            {
                if (field) DodgeWardrobe.Tint(p.renderer, p.stripe
                    ? (venue == DodgeVenue.Flume ? new Color32(112,181,177,255) : new Color32(216,161,74,255))
                    : new Color32(100,113,115,255));
                else p.renderer.SetPropertyBlock(p.original);
            }
            foreach (var s in sectionSigns)
                s.label.text = field ? DeckSign(venue, s.section, s.title) : s.original;
            if (field) ShowDeck(currentDeck, true);
        }

        static void ShowDeck(CrewDeck deck, bool visible)
        {
            if (deck.litPort >= 0)
            {
                deck.lamps[deck.litPort].enabled = false;
                deck.litPort = -1;
            }
            deck.floor.SetActive(visible);
            foreach (var item in deck.uniforms) item.SetActive(visible);
        }

        void PrepareCrewDecks()
        {
            crewPaint = new Material(Resources.Load<Shader>("Court/Neighbourhood")) { name = "Industrial crew and equipment paint" };
            foreach (var bone in GetComponentsInChildren<Transform>(true))
            {
                if (bone.name.StartsWith("Stadium seat ")) stadiumChairs.Add(bone.gameObject);
                else if (bone.name == "Marshmallow hat" || bone.name == "Jelly shirt") campusWardrobe.Add(bone.gameObject);
                else if (bone.name == "Tiered seating platform" || bone.name == "Tier colour stripe" || bone.name == "Upper aisle landing")
                {
                    var renderer = bone.GetComponent<Renderer>();
                    var original = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(original);
                    platforms.Add((renderer, original.isEmpty ? null : original, bone.name == "Tier colour stripe"));
                }
                else if ((bone.name == "Section label" || bone.name == "Row label") && bone.parent &&
                         bone.parent.name.StartsWith("Section sign ") && int.TryParse(bone.parent.name.Substring(13), out int section))
                {
                    var label = bone.GetComponent<TextMesh>();
                    if (label) sectionSigns.Add((label, label.text, section, bone.name == "Section label"));
                }
            }
        }

        static string DeckSign(DodgeVenue venue, int section, bool title)
        {
            if (venue == DodgeVenue.Warehouse)
                return title ? (section % 2 == 1 ? "收料月台" : "物料调度") : (section < 200 ? "西区  /  RECEIVING" : "东区  /  DISPATCH");
            return title ? (section < 200 && section % 2 == 0 ? "视察团观察席" : "试验观测区") :
                (section < 200 ? "西廊  /  INSPECTION" : "东廊  /  TELEMETRY");
        }

        static Duty Job(DodgeVenue venue, int index)
        {
            int row = index / DodgeBleachers.Columns % DodgeBleachers.Rows;
            int column = index % DodgeBleachers.Columns;
            bool west = index < DodgeBleachers.Columns * DodgeBleachers.Rows;
            // Four staffed delivery ports stay clear of the centre aisle and service both half courts.
            if (row == 0 && (column == 0 || column == 11)) return Duty.Dispatch;
            if (venue == DodgeVenue.Warehouse)
                return (row == 1 && (column == 2 || column == 3 || column == 8 || column == 9)) ||
                       (row == 2 && column == (west ? 7 : 4)) ? Duty.Technician : Duty.Off;
            if (west && ((row == 1 && column >= 6 && column <= 8) || (row == 2 && (column == 7 || column == 8))))
                return Duty.Visitor;
            return row == 1 && (column == 2 || (!west && column == 9)) ? Duty.Technician : Duty.Off;
        }

        CrewDeck MakeDeck(DodgeVenue venue)
        {
            bool factory = venue == DodgeVenue.Warehouse;
            var deck = new CrewDeck { roster = new Duty[SpectatorCount], lamps = new LineRenderer[SpectatorCount], floor = new GameObject(factory ? "Shift crew dispatch deck" : "Inspection gallery and sample stations") };
            deck.floor.transform.SetParent(transform, false);
            var floor = new CourtSketchMesh();
            for (int i = 0; i < deck.roster.Length; i++)
            {
                Duty duty = deck.roster[i] = Job(venue, i);
                if (duty == Duty.Off) continue;
                if (duty == Duty.Visitor) deck.visitors.Add(i);
                var seat = seats[i];
                MakeUniform(deck, seat, duty, factory, i);
                var socket = seat.body.parent;
                Vector3 p = deck.floor.transform.InverseTransformPoint(socket.position);
                Quaternion q = Quaternion.Inverse(deck.floor.transform.rotation) * socket.rotation;
                floor.Push(p, q);
                // A bolted shop stool supports the physical puppet if it gets knocked down.
                floor.Drum(Ink, new(0,.10f,0), new(.61f,.13f,.61f));
                floor.Drum(Navy, new(0,.35f,0), new(.18f,.48f,.18f));
                floor.Box(duty == Duty.Visitor ? Navy : Ink, new(0,.62f,0), new(.80f,.14f,.60f));
                var pad = deck.floor.AddComponent<BoxCollider>();
                pad.center = p + q * new Vector3(0,.62f,0);
                pad.size = new Vector3(.60f,.14f,.80f); // banks face east/west
                if (duty == Duty.Dispatch) DeliveryStation(floor, deck, p, q, factory, i);
                else if (duty == Duty.Technician && i % 2 == 0)
                {
                    floor.Box(Ink, new(-.62f,.63f,0), new(.52f,1.15f,.54f));
                    floor.Box(factory ? Ochre : Sea, new(-.62f,1.22f,0), new(.56f,.09f,.58f));
                    floor.Box(Paper, new(-.62f,1.28f,.04f), new(.34f,.035f,.29f));
                }
                floor.Pop();
            }
            deck.floor.AddComponent<DodgeSurface>();
            BakeCrew(floor, deck.floor.transform, "Bolted stools, parts trays and sample benches");
            return deck;
        }

        void DeliveryStation(CourtSketchMesh floor, CrewDeck deck, Vector3 p, Quaternion q, bool factory, int index)
        {
            var root = deck.floor.transform;
            // Put the dispatch tray beside the worker on the outer end, away from the throwing arc.
            float side = (index % DodgeBleachers.Columns == 0 ? -1 : 1) * (index < DodgeBleachers.Count / 2 ? -1 : 1);
            floor.Push(new(side * 1.02f,0,0));
            floor.Box(Ink, new(0,.50f,0), new(1.17f,.91f,.78f));
            floor.Box(factory ? Orange : Sea, new(0,.66f,.405f), new(1.12f,.46f,.035f));
            floor.Box(Navy, new(0,1.00f,0), new(1.25f,.11f,.85f));
            floor.Box(Canvas, new(-.17f,1.10f,-.06f), new(.66f,.16f,.60f));
            for (int k = 0; k < 3; k++)
                floor.Plum(factory ? Ochre : Tape, new(-.38f + k * .20f,1.23f,-.06f), new(.23f,.23f,.23f), 8);
            floor.Drum(Ink, new(.43f,1.15f,-.22f), new(.21f,.21f,.21f));
            floor.Drum(factory ? Orange : 0x92dcce, new(.43f,1.34f,-.22f), new(.18f,.19f,.18f));
            floor.Pop();
            var lens = new GameObject("Dispatch signal lamp").transform;
            lens.SetParent(root,false);
            lens.localPosition = p + q * new Vector3(side*1.02f+.43f,1.38f,-.22f);
            var lamp = deck.lamps[index] = DodgeFanGifts.Ring(lens, factory ? new Color(1,.77f,.28f) : new Color(.49f,1,.91f), .16f);
            lamp.enabled = false;
            var club = DodgeApp.Instance ? DodgeApp.Instance.Clubhouse : null;
            if (club)
            {
                var sign = new GameObject(factory ? "Dispatch port" : "Sample port").transform;
                sign.SetParent(root,false);
                sign.localPosition = p + q * new Vector3(side*1.02f,.66f,.435f);
                sign.localRotation = q * Quaternion.Euler(0,180,0);
                club.WorldLabel("Station plate", sign, Vector3.zero, factory ? "物料投送" : "样件投放", .035f, Color.white);
            }
        }

        void MakeUniform(CrewDeck deck, Seat seat, Duty job, bool factory, int index)
        {
            bool visitor = job == Duty.Visitor, dispatch = job == Duty.Dispatch;
            int shell = visitor ? (index % 2 == 0 ? 0x465766 : 0x586576) :
                factory ? (dispatch ? Orange : 0x777e66) : (dispatch ? Sea : 0x697c8a);
            var coat = new CourtSketchMesh();
            coat.Plum(shell, new(0,.015f,0), new(.67f,.67f,.55f), 12);
            if (visitor)
            {
                coat.Box(Paper, new(0,.14f,.244f), new(.16f,.21f,.03f));
                coat.Stick(0x996149, new(0,.21f,.27f), new(.01f,-.03f,.284f), .055f);
                coat.Stick(Navy, new(-.18f,.23f,.22f), new(-.035f,-.06f,.291f), .065f);
                coat.Stick(Navy, new(.18f,.23f,.22f), new(.035f,-.06f,.291f), .065f);
            }
            else
            {
                coat.Plum(Tape, new(0,-.085f,0), new(.67f,.078f,.55f), 12);
                for (int d=-1; d<=1; d+=2)
                    coat.Stick(Tape, new(d*.167f,.24f,.18f), new(d*.145f,-.09f,.25f), .055f,.037f);
            }
            coat.Box(Paper, new(-.12f,.07f,.269f), new(.092f,.096f,.028f));
            deck.uniforms.Add(BakeCrew(coat, seat.body, visitor ? "Visitor tailored jacket and pass" : "Belted workwear"));

            foreach (var arm in new[] { seat.arm, seat.otherArm })
            {
                var sleeve = new CourtSketchMesh();
                float sign = arm == seat.arm ? 1 : -1;
                sleeve.Plum(shell, new(0,sign*.151f,0), new(.235f,.36f,.235f), 10);
                sleeve.Drum(visitor ? Paper : Tape, new(0,sign*.302f,0), new(.195f,.057f,.195f), 10);
                deck.uniforms.Add(BakeCrew(sleeve, arm, "Work sleeve and cuff"));
            }

            int lid = visitor ? Paper : (dispatch ? (factory ? Ochre : 0x9ad2cb) : (factory ? Orange : 0x8ea8b5));
            var helmet = new CourtSketchMesh();
            helmet.Drum(lid, new(0,.174f,.025f), new(.64f,.075f,.69f), 14);
            helmet.Plum(lid, new(0,.245f,0), new(.55f,.31f,.53f), 14);
            helmet.Box(lid, new(0,.389f,-.006f), new(.105f,.055f,.30f));
            if (!factory && !visitor)
                for (int d=-1; d<=1; d+=2)
                    helmet.Box(Ink, new(d*.26f,.033f,.01f), new(.13f,.20f,.19f));
            deck.uniforms.Add(BakeCrew(helmet, seat.head, visitor ? "Visitor white helmet" : "Site helmet"));
            if (visitor || (job == Duty.Technician && index % 2 == 0))
            {
                var pad = new CourtSketchMesh();
                pad.Push(new(-.035f,-.44f,.09f), Quaternion.Euler(-16,0,7));
                pad.Box(Canvas, Vector3.zero, new(.225f,.32f,.043f));
                pad.Box(Paper, new(0,.003f,.025f), new(.192f,.27f,.012f));
                pad.Box(Ink, new(0,.127f,.035f), new(.092f,.04f,.018f));
                pad.Pop();
                deck.uniforms.Add(BakeCrew(pad, seat.otherArm, "Inspection clipboard"));
            }
        }

        GameObject BakeCrew(CourtSketchMesh sketch, Transform parent, string label)
        {
            var model = sketch.Bake(label, parent, crewPaint);
            crewMeshes.Add(model.GetComponent<MeshFilter>().sharedMesh);
            return model;
        }

        int IndustrialThrower(int preferred, float landingZ)
        {
            if (preferred >= 0)
            {
                preferred = Mathf.Clamp(preferred,0,SpectatorCount-1);
                return currentDeck.roster[preferred] == Duty.Dispatch && !spectators[preferred].Reacting ? preferred : -1;
            }
            int chosen = -1, count = 0;
            bool localPort = false;
            for (int i = 0; i < SpectatorCount; i++)
            {
                if (currentDeck.roster[i] != Duty.Dispatch || spectators[i].Reacting) continue;
                bool near = (seats[i].body.parent.position.z < 0) == (landingZ < 0);
                if (localPort && !near) continue;
                if (!localPort && near) { localPort = true; count = 0; }
                if (Random.Range(0, ++count) == 0) chosen = i;
            }
            return chosen;
        }

        void LateUpdate()
        {
            if (currentDeck == null) return;
            if (currentDeck.visitors.Count != 0 && DodgeApp.Active && DodgeApp.Instance.MatchRunning && DodgeApp.Instance.SimulationRunning)
                WatchInspection(DodgeApp.Instance.Referee);
            int port = Pending && currentDeck.lamps[throwingSeat] ? throwingSeat : -1;
            if (currentDeck.litPort != port)
            {
                if (currentDeck.litPort >= 0) currentDeck.lamps[currentDeck.litPort].enabled = false;
                currentDeck.litPort = port;
                if (port >= 0) currentDeck.lamps[port].enabled = true;
            }
            if (port >= 0)
            {
                float pulse = .5f + .5f * Mathf.Sin(clock * 13f);
                currentDeck.lamps[port].transform.localScale = Vector3.one * (1.2f + .75f*pulse);
                currentDeck.lamps[port].widthMultiplier = .045f + .05f*pulse;
            }
        }

        void WatchInspection(DodgeReferee presenter)
        {
            if (!presenter) return;
            // Follow the speaker, then follow his gesture up to the engine on the opposite apron.
            Vector3 subject = presenter.Phase == DodgeRefereePhase.Slacking
                ? presenter.VenueSpeakerPosition : new Vector3(DodgeCourt.HalfWidth+1.9f,9f,0);
            foreach (int i in currentDeck.visitors)
            {
                if (spectators[i].Reacting) continue;
                var seat = seats[i];
                Vector3 look = seat.body.InverseTransformDirection(subject - seat.head.position);
                float yaw = Mathf.Clamp(Mathf.Atan2(look.x, look.z)*Mathf.Rad2Deg,-52,52);
                float pitch = -Mathf.Atan2(look.y, new Vector2(look.x,look.z).magnitude)*Mathf.Rad2Deg;
                float nod = Mathf.Sin(presenter.Clock*1.4f + seat.phase)*2;
                var facing = Quaternion.Euler(Mathf.Clamp(pitch,-23,18)+nod,yaw,0);
                seat.head.localRotation = Quaternion.Slerp(seat.head.localRotation,facing,1-Mathf.Exp(-Time.deltaTime*(2.2f+i%3)));
            }
        }

        void ClearCrewAssets()
        {
            foreach (var mesh in crewMeshes) if (mesh) Destroy(mesh);
            if (crewPaint) Destroy(crewPaint);
        }
    }
}
