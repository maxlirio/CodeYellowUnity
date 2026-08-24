using UnityEngine;

// THE GRAV LIFT, played straight — port of lift.js: press the call button,
// the doors part, you walk in on your own feet, they seal behind you, the
// deck numbers tick past, and the doors open somewhere else. The cab is a
// ROOM, not a cutscene: full control the whole ride; the world changes
// outside the sealed doors, and your spot in the cab carries across.
public static class Lift
{
    class Ride
    {
        public LiftLobby lift, lift2;
        public int target, from;
        public string phase;
        public float t, dwell;
        public bool swapped;
    }
    static Ride ride;

    public static bool Busy { get { return ride != null; } }
    public static string State { get { return ride?.phase ?? "closed"; } }
    public static float DoorK { get { return (ride?.lift2 ?? ride?.lift)?.doorK ?? 0; } }

    public static void Summon(int target)
    {
        if (ride != null) return;
        var lift = Game.Lobby;
        if (!lift) { Game.SetFloor(target); return; }
        ride = new Ride { lift = lift, target = target, from = Game.floor, phase = "opening", t = 0 };
        Game.Msg("Lift called — step in.");
    }

    public static void Tick(float dt)
    {
        if (ride == null) return;
        var lift = ride.lift;
        var p = Game.player;
        ride.t += dt;
        switch (ride.phase)
        {
            case "opening":
                lift.SetDoors(Mathf.Min(1, ride.t / 0.8f));
                lift.SetTicker("DECK " + Game.floor + "  BOARD");
                if (ride.t >= 0.8f) { ride.phase = "open"; ride.t = 0; }
                break;
            case "open":
                if (p && lift.PlayerInCab(p.transform.position)) { ride.phase = "boarding"; ride.t = 0; break; }
                if (ride.t > 10) { ride.phase = "cancel"; ride.t = 0; Game.Msg("Lift released."); }
                break;
            case "boarding": // you're in — the doors seal behind you
                lift.SetDoors(Mathf.Max(0, 1 - ride.t / 0.8f));
                if (p && !lift.PlayerInCab(p.transform.position) && ride.t < 0.75f)
                {
                    // stepped back out mid-close — the doors give way again
                    ride.phase = "opening"; ride.t = 0.8f * (1 - lift.doorK);
                    break;
                }
                if (ride.t >= 0.8f)
                {
                    ride.phase = "riding"; ride.t = 0;
                    // NO mode change: walk around, look around — the world
                    // changes outside the sealed doors
                }
                break;
            case "riding":
                {
                    var shown = ride.lift2 ? ride.lift2 : lift;
                    int passing = Mathf.RoundToInt(ride.from + (ride.target - ride.from) * Mathf.Min(1, ride.t / 2.4f));
                    shown.SetTicker("DECK " + passing + (ride.target > ride.from ? "  DESCENDING" : "  ASCENDING"));
                    if (ride.t >= 1.3f && !ride.swapped)
                    {
                        ride.swapped = true;
                        // remember WHERE IN THE CAB you stand and where you look,
                        // relative to the origin lobby's frame
                        float lx = 0, lz = 0, relYaw = 0;
                        if (p)
                        {
                            var cab = lift.CabWorld;
                            var rel = p.transform.position - cab;
                            float yawR = lift.transform.eulerAngles.y * Mathf.Deg2Rad;
                            lx = Mathf.Cos(yawR) * rel.x - Mathf.Sin(yawR) * rel.z;
                            lz = Mathf.Sin(yawR) * rel.x + Mathf.Cos(yawR) * rel.z;
                            relYaw = p.transform.eulerAngles.y - lift.outYawDeg;
                        }
                        Game.SetFloor(ride.target); // the world changes outside the sealed doors
                        var dest = Game.Lobby;
                        if (dest && p)
                        {
                            float yawD = dest.transform.eulerAngles.y * Mathf.Deg2Rad;
                            var cab2 = dest.CabWorld;
                            var world = new Vector3(
                                cab2.x + Mathf.Cos(yawD) * lx + Mathf.Sin(yawD) * lz, 0,
                                cab2.z - Mathf.Sin(yawD) * lx + Mathf.Cos(yawD) * lz);
                            p.Teleport(world, dest.outYawDeg + relYaw);
                            dest.SetDoors(0);
                            ride.lift2 = dest;
                        }
                    }
                    if (ride.t >= 2.6f) { ride.phase = "arrive"; ride.t = 0; }
                    break;
                }
            case "arrive": // doors part on the new deck — walk out
                {
                    var dest = ride.lift2 ? ride.lift2 : lift;
                    dest.SetDoors(Mathf.Min(1, ride.t / 0.8f));
                    dest.SetTicker("DECK " + ride.target + "  ARRIVED");
                    if (ride.t >= 0.8f) { ride.phase = "exit"; ride.t = 0; ride.dwell = 0; }
                    break;
                }
            case "exit":
                {
                    var dest = ride.lift2 ? ride.lift2 : lift;
                    bool gone = !p || !dest.PlayerInCab(p.transform.position);
                    if (gone) ride.dwell += dt; else ride.dwell = 0;
                    if (ride.dwell > 0.5f || ride.t > 15) { ride.phase = "shut"; ride.t = 0; }
                    break;
                }
            case "shut": // and they close behind you
                {
                    var dest = ride.lift2 ? ride.lift2 : lift;
                    dest.SetDoors(Mathf.Max(0, 1 - ride.t / 0.8f));
                    if (ride.t >= 0.8f) ride = null;
                    break;
                }
            case "cancel":
                lift.SetDoors(Mathf.Max(0, 1 - ride.t / 0.8f));
                if (ride.t >= 0.8f) ride = null;
                break;
        }
    }
}
