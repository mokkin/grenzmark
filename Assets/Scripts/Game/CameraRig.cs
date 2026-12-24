using UnityEngine;

namespace Grenzmark.Game
{
    sealed class CameraRig : MonoBehaviour
    {
        public Camera Cam;
        public Vector3 Focus;
        public float Yaw = 45, Distance = 24, Limit = 72;
        float wantDistance = 24;
        Vector3 dragAnchor; bool dragging;

        public void JumpTo(float x, float z) => Focus = new Vector3(x, 0, z);
        public bool Ground(Vector3 screen, out Vector3 p)
        {
            var r = Cam.ScreenPointToRay(screen); p = default;
            if (r.direction.y > -.01f) return false;
            p = r.origin + r.direction * (-r.origin.y / r.direction.y);
            return true;
        }

        public void Tick(bool keys, bool mouseFree)
        {
            float dt = Time.unscaledDeltaTime;
            var move = Vector3.zero;
            if (keys)
            {
                if (Input.GetKey(KeyCode.LeftArrow)) move.x--; if (Input.GetKey(KeyCode.RightArrow)) move.x++;
                if (Input.GetKey(KeyCode.DownArrow)) move.z--; if (Input.GetKey(KeyCode.UpArrow)) move.z++;
                if (Input.GetKey(KeyCode.Comma)) Yaw += 80 * dt; if (Input.GetKey(KeyCode.Period)) Yaw -= 80 * dt;
                if (Input.GetKeyDown(KeyCode.Home)) Yaw = 45;
            }
            var m = Input.mousePosition;
            if (Options.Edge && Application.isFocused && m.x >= -2 && m.y >= -2 && m.x <= Screen.width + 2 && m.y <= Screen.height + 2)
            {
                if (m.x < 4) move.x--; if (m.x > Screen.width - 5) move.x++; if (m.y < 4) move.z--; if (m.y > Screen.height - 5) move.z++;
            }
            if (mouseFree) wantDistance = Mathf.Clamp(wantDistance * (1 - Input.mouseScrollDelta.y * .1f), 9, 60);
            Distance = Mathf.Lerp(Distance, wantDistance, 1 - Mathf.Exp(-12 * dt));
            Focus += Quaternion.Euler(0, Yaw, 0) * Vector3.ClampMagnitude(move, 1) * (Distance * 1.1f * Options.Scroll * dt);

            Place();
            if (Input.GetMouseButtonDown(2) && Ground(m, out dragAnchor)) dragging = true;
            if (!Input.GetMouseButton(2)) dragging = false;
            if (dragging && Ground(m, out var now)) { Focus += dragAnchor - now; Focus.y = 0; }
            Focus.x = Mathf.Clamp(Focus.x, 0, Limit); Focus.z = Mathf.Clamp(Focus.z, 0, Limit);
            Place();
        }
        void Place()
        {
            var rot = Quaternion.Euler(Mathf.Lerp(42, 56, (Distance - 9) / 51), Yaw, 0);
            Cam.transform.SetPositionAndRotation(Focus - rot * Vector3.forward * Distance, rot);
        }
    }
}
