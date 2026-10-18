using HollowLaws.Game.Presentation;
using HollowLaws.Sim.World;
using UnityEngine;

namespace HollowLaws.Game.Harrow
{
    /// <summary>
    /// Presents Harrow Court's cage lift from the sim's LiftCar (HarrowRuntime.Links): the car rides at the sim's height,
    /// the landing gates and the car gate slide with its gate state and block the shaft while shut, a rider standing in
    /// the car moves with it. Standing at a landing gate calls the car (the landing button); the car's button sends it on
    /// to the next floor (the prompt says which). Tomorrow the sim holds it jammed between floors 1 and 2: nothing moves.
    /// Presentation only: the sim decides where the car is and when the gates open.
    /// </summary>
    public sealed class LiftView : MonoBehaviour
    {
        public string linkId = "link.lift";
        public Transform car;
        [Tooltip("The car's floor plate (the rider stands on it).")]
        public BoxCollider carFloor;
        [Tooltip("Blocks the car's open side while the gate is shut.")]
        public Collider carGateBlock;
        public Transform carGate;
        [Tooltip("Per stop, bottom to top: the landing gate leaf and its blocking collider.")]
        public Transform[] landingGates;
        [Tooltip("Per stop: the steel landing doors' slow and fast leaves (two-speed: the fast one travels twice as far).")]
        public Transform[] landingSlow, landingFast;
        public float leafWidth = 0.565f;
        private Vector3[] _slowRest, _fastRest;
        public Collider[] landingBlocks;
        [Tooltip("Per stop: the point in front of the landing gate (outside the shaft).")]
        public Vector3[] callSpots;
        public DoorView carButton;
        [Tooltip("Per stop: the landing's CALL LIFT button beside the gate.")]
        public DoorView[] callButtons;
        public Transform player;
        [Tooltip("How far the gates slide open (m).")]
        public float slide = 0.9f;

        private LiftCar _car;
        private float _lastY;
        private CharacterController _body;
        private int _shownTarget = -2;
        private static readonly string[] Names = { "G", "1", "2", "3", "4", "5" };
        private readonly string[] _labels = new string[8];

        public LiftCar Car => _car;

        private int _shudderStop = -1;
        private float _shudderUntil;

        /// <summary>Presentation only (Tomorrow's unease, the bell on an empty landing): this stop's landing doors shudder in
        /// their track a few centimetres, as if the car tried to level there. The sim's car does not move.</summary>
        public void Shudder(int stop, float seconds)
        {
            _shudderStop = stop;
            _shudderUntil = Time.time + seconds;
        }

        private float ShudderOpen(int stop)
        {
            if (stop != _shudderStop || Time.time >= _shudderUntil) return 0f;
            float left = _shudderUntil - Time.time;
            return Mathf.Max(0f, Mathf.Sin(left * 31f)) * 0.035f * Mathf.Clamp01(left);   // up to 3.5 % (2 cm), dying away
        }

        private void Start()
        {
            var rt = HarrowRuntime.Instance;
            if (rt == null) { enabled = false; return; }
            _car = rt.Links.LiftOf(rt.Map.Link(linkId));
            if (player != null) _body = player.GetComponent<CharacterController>();
            for (int i = 0; i < _labels.Length; i++) _labels[i] = "LIFT  " + (i < Names.Length ? Names[i] : i.ToString());
            if (carButton != null) carButton.onUse = PressInCar;
            if (callButtons != null)
                for (int i = 0; i < callButtons.Length; i++)
                {
                    int stop = i;
                    if (callButtons[i] != null) callButtons[i].onUse = () => CallTo(stop);
                }
            _lastY = _car.HeightM;
            if (landingSlow != null) { _slowRest = new Vector3[landingSlow.Length]; for (int i = 0; i < landingSlow.Length; i++) if (landingSlow[i] != null) _slowRest[i] = landingSlow[i].localPosition; }
            if (landingFast != null) { _fastRest = new Vector3[landingFast.Length]; for (int i = 0; i < landingFast.Length; i++) if (landingFast[i] != null) _fastRest[i] = landingFast[i].localPosition; }
            Place();
        }

        /// <summary>The next floor up (from the top: back to the ground).</summary>
        private int NextStop() => (_car.StopIndex + 1) % _car.StopCount;

        private bool PressInCar()
        {
            if (_car.Stuck) return false;
            _car.Call(NextStop());
            return true;
        }

        private bool CallTo(int stop)
        {
            if (_car.Stuck || _car.OpenAt(stop)) return false;
            if (!_car.Called(stop)) _car.Call(stop);
            return true;
        }

        private void Place()
        {
            if (car != null) car.position = new Vector3(car.position.x, _car.HeightM, car.position.z);
        }

        private void LateUpdate()
        {
            if (_car == null) return;
            float y = _car.HeightM, dy = y - _lastY;
            _lastY = y;
            Place();
            // the rider goes with the car (standing on its plate, inside the cage)
            if (dy != 0f && player != null && carFloor != null)
            {
                var b = carFloor.bounds;
                var p = player.position;
                float before = y - dy;                                   // the plate's top (the car's pivot) before this move
                if (p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z && p.y > before - 0.35f && p.y < before + 0.6f)
                {
                    bool was = _body != null && _body.enabled;
                    if (_body != null) _body.enabled = false;
                    player.position = new Vector3(p.x, y + 0.02f, p.z);
                    if (_body != null) _body.enabled = was;
                }
            }
            // gates: the car's slides with its state; a landing's only while the car stands there
            float open = _car.GateOpen01;
            if (carGate != null) carGate.localPosition = new Vector3(-slide * open, carGate.localPosition.y, carGate.localPosition.z);
            if (carGateBlock != null) carGateBlock.enabled = open < 0.95f;
            int at = _car.Phase == LiftPhase.Stuck || _car.Phase == LiftPhase.Moving ? -1 : _car.StopIndex;
            for (int i = 0; i < landingGates.Length; i++)
            {
                float o = i == at ? open : ShudderOpen(i);
                if (landingGates[i] != null) landingGates[i].localPosition = new Vector3(-slide * o, landingGates[i].localPosition.y, landingGates[i].localPosition.z);
                if (_slowRest != null && i < landingSlow.Length && landingSlow[i] != null) landingSlow[i].localPosition = _slowRest[i] + Vector3.left * (leafWidth * o);
                if (_fastRest != null && i < landingFast.Length && landingFast[i] != null) landingFast[i].localPosition = _fastRest[i] + Vector3.left * (2f * leafWidth * o);
                if (landingBlocks[i] != null) landingBlocks[i].enabled = o < 0.95f;
            }
            // the landing button: standing at a gate calls the car there
            if (player != null && callSpots != null && !_car.Stuck)
                for (int i = 0; i < callSpots.Length; i++)
                {
                    var d = player.position - callSpots[i];
                    if (Mathf.Abs(d.y) < 1.2f && d.x * d.x + d.z * d.z < 1.0f && !_car.OpenAt(i) && !_car.Called(i)) _car.Call(i);
                }
            if (callButtons != null)
                for (int i = 0; i < callButtons.Length; i++)
                    if (callButtons[i] != null)
                        callButtons[i].useLabel = _car.Stuck ? "LIFT STUCK" : _car.OpenAt(i) ? "LIFT IS HERE" : _car.Called(i) ? "LIFT COMING" : "CALL LIFT";
            if (carButton != null)
            {
                int target = _car.Stuck ? -1 : NextStop();
                if (target != _shownTarget)
                {
                    _shownTarget = target;
                    carButton.useLabel = target < 0 ? "STUCK" : _labels[target];
                }
            }
        }
    }
}
