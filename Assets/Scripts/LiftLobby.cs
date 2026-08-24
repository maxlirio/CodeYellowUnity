using UnityEngine;

// The lift lobby on one deck: walk-in cab, physical sliding doors, ticker.
// Local frame: +z into the cab, doors at z=-0.2, cab center at z=1.5.
public class LiftLobby : MonoBehaviour
{
    public Transform doorL, doorR;
    public TextMesh ticker;
    public int floor;
    public float outYawDeg;   // player yaw facing OUT through the doors
    public float doorK;       // 0 sealed .. 1 parted

    public Vector3 CabWorld { get { return transform.TransformPoint(new Vector3(0, 0, 1.5f)); } }
    public Vector3 CallPoint { get { return transform.TransformPoint(new Vector3(0, 0, -2.0f)); } }

    public void SetDoors(float k)
    {
        doorK = k;
        doorL.localPosition = new Vector3(-(0.66f + k * 1.18f), 1.6f, -0.2f);
        doorR.localPosition = new Vector3(0.66f + k * 1.18f, 1.6f, -0.2f);
    }

    public void SetTicker(string s) { if (ticker) ticker.text = s; }

    public bool PlayerInCab(Vector3 playerPos)
    {
        var cab = CabWorld;
        float dx = playerPos.x - cab.x, dz = playerPos.z - cab.z;
        return dx * dx + dz * dz < 1.15f * 1.15f;
    }
}
