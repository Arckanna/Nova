// Poule Nova — Entrées clavier/souris et manette.
// Utilise le "Input System" d'Unity (recommandé). Si le projet est resté sur l'ancien
// système d'entrées, une version de secours plus simple est utilisée automatiquement.
//
// Les touches sont définies par POSITION physique (norme QWERTY) : sur un clavier AZERTY,
// "W A S D" devient automatiquement "Z Q S D", et la touche de gloussement "Q" devient "A".

using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PouleNova
{
    [DefaultExecutionOrder(-100)] // lit les entrées avant que Nova et la caméra ne bougent
    public class NovaInput : MonoBehaviour
    {
        // ---- Valeurs lues chaque image par les autres scripts ----
        public Vector2 Move { get; private set; }          // -1..1 sur chaque axe
        public Vector2 LookMouse { get; private set; }     // déplacement souris en pixels pour cette image
        public Vector2 LookStick { get; private set; }     // stick droit -1..1
        public bool RunHeld { get; private set; }
        public bool JumpPressed { get; private set; }      // vrai seulement l'image de l'appui
        public bool JumpHeld { get; private set; }
        public bool InteractPressed { get; private set; }  // pour les futurs scripts d'interaction
        public bool CluckPressed { get; private set; }     // gloussement (futur)
        public bool PausePressed { get; private set; }
        public bool RespawnPressed { get; private set; }   // "Nova est coincée" : retour au dernier point sûr

        /// <summary>Vrai si le dernier périphérique utilisé est une manette (utile pour adapter l'affichage).</summary>
        public bool UsingGamepad { get; private set; }

#if ENABLE_INPUT_SYSTEM
        // Actions publiques : un futur écran de réglages pourra les remapper
        // (InputActionRebindingExtensions.PerformInteractiveRebinding).
        public InputAction MoveAction { get; private set; }
        public InputAction LookMouseAction { get; private set; }
        public InputAction LookStickAction { get; private set; }
        public InputAction RunAction { get; private set; }
        public InputAction JumpAction { get; private set; }
        public InputAction InteractAction { get; private set; }
        public InputAction CluckAction { get; private set; }
        public InputAction PauseAction { get; private set; }
        public InputAction RespawnAction { get; private set; }

        void Awake()
        {
            MoveAction = new InputAction("Deplacer", InputActionType.Value, expectedControlType: "Vector2");
            MoveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            MoveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            MoveAction.AddBinding("<Gamepad>/leftStick");

            LookMouseAction = new InputAction("RegarderSouris", InputActionType.Value, "<Mouse>/delta", expectedControlType: "Vector2");
            LookStickAction = new InputAction("RegarderStick", InputActionType.Value, "<Gamepad>/rightStick", expectedControlType: "Vector2");

            RunAction = new InputAction("Courir", InputActionType.Button, "<Keyboard>/leftShift");
            RunAction.AddBinding("<Gamepad>/leftStickPress");
            RunAction.AddBinding("<Gamepad>/rightTrigger");

            JumpAction = new InputAction("Sauter", InputActionType.Button, "<Keyboard>/space");
            JumpAction.AddBinding("<Gamepad>/buttonSouth");

            InteractAction = new InputAction("Interagir", InputActionType.Button, "<Keyboard>/e");
            InteractAction.AddBinding("<Gamepad>/buttonWest");

            CluckAction = new InputAction("Glousser", InputActionType.Button, "<Keyboard>/q"); // = A sur AZERTY
            CluckAction.AddBinding("<Gamepad>/buttonNorth");

            PauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            PauseAction.AddBinding("<Gamepad>/start");

            RespawnAction = new InputAction("RetourPointSur", InputActionType.Button, "<Keyboard>/r");
            RespawnAction.AddBinding("<Gamepad>/select");
        }

        InputAction[] All => new[] { MoveAction, LookMouseAction, LookStickAction, RunAction, JumpAction,
                                     InteractAction, CluckAction, PauseAction, RespawnAction };

        void OnEnable()  { foreach (var a in All) a.Enable(); }
        void OnDisable() { foreach (var a in All) a.Disable(); }
        void OnDestroy() { foreach (var a in All) a.Dispose(); }

        void Update()
        {
            Move = Vector2.ClampMagnitude(MoveAction.ReadValue<Vector2>(), 1f);
            LookMouse = LookMouseAction.ReadValue<Vector2>();
            LookStick = LookStickAction.ReadValue<Vector2>();
            RunHeld = RunAction.IsPressed();
            JumpPressed = JumpAction.WasPressedThisFrame();
            JumpHeld = JumpAction.IsPressed();
            InteractPressed = InteractAction.WasPressedThisFrame();
            CluckPressed = CluckAction.WasPressedThisFrame();
            PausePressed = PauseAction.WasPressedThisFrame();
            RespawnPressed = RespawnAction.WasPressedThisFrame();

            var moveCtrl = MoveAction.activeControl;
            if (moveCtrl != null) UsingGamepad = moveCtrl.device is Gamepad;
            else if (LookMouse.sqrMagnitude > 0.01f) UsingGamepad = false;
            else if (LookStick.sqrMagnitude > 0.01f) UsingGamepad = true;
        }
#else
        // ---- Secours : ancien système d'entrées (Input Manager) ----
        void Update()
        {
            float x = Input.GetAxisRaw("Horizontal"), y = Input.GetAxisRaw("Vertical");
            if (Input.GetKey(KeyCode.Z)) y = 1f;   // AZERTY
            if (Input.GetKey(KeyCode.Q)) x = -1f;  // AZERTY
            Move = Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            LookMouse = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
            LookStick = Vector2.zero;
            RunHeld = Input.GetKey(KeyCode.LeftShift);
            JumpPressed = Input.GetKeyDown(KeyCode.Space);
            JumpHeld = Input.GetKey(KeyCode.Space);
            InteractPressed = Input.GetKeyDown(KeyCode.E);
            CluckPressed = Input.GetKeyDown(KeyCode.A);
            PausePressed = Input.GetKeyDown(KeyCode.Escape);
            RespawnPressed = Input.GetKeyDown(KeyCode.R);
            UsingGamepad = false;
        }
#endif
    }
}
