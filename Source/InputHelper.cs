using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace Apos.Input {
    /// <summary>
    /// Unorganized helper functions for Apos.Input.
    /// Also holds some important variables for this library to work correctly.
    /// </summary>
    public static class InputHelper {

        /// <value>Pass your game class here.</value>
        public static Game Game { get; set; }
        /// <summary>
        /// Checks the game previous was active state.
        /// </summary>
        public static bool OldIsActive => _oldIsActive;
        /// <summary>
        /// Checks if the game is active. Usually this is when the game window has focus.
        /// </summary>
        public static bool IsActive => _newIsActive;
        /// <summary>
        /// The game window.
        /// </summary>
        public static GameWindow Window => Game.Window;
        /// <summary>
        /// The game window's width.
        /// </summary>
        public static int WindowWidth => Source?.WindowWidth ?? Game.GraphicsDevice.PresentationParameters.BackBufferWidth;
        /// <summary>
        /// The game window's height.
        /// </summary>
        public static int WindowHeight => Source?.WindowHeight ?? Game.GraphicsDevice.PresentationParameters.BackBufferHeight;
        /// <summary>
        /// The mouse's previous state.
        /// </summary>
        public static MouseState OldMouse => _oldMouse;
        /// <summary>
        /// The mouse's current state.
        /// </summary>
        public static MouseState NewMouse => _newMouse;
        /// <summary>
        /// The keyboard's previous state.
        /// </summary>
        public static KeyboardState OldKeyboard => _oldKeyboard;
        /// <summary>
        /// The keyboard's current state.
        /// </summary>
        public static KeyboardState NewKeyboard => _newKeyboard;
        /// <summary>
        /// An array with all gamepads' previous states.
        /// </summary>
        public static GamePadState[] OldGamePad => _oldGamePad;
        /// <summary>
        /// An array with all gamepads' current states.
        /// </summary>
        public static GamePadState[] NewGamePad => _newGamepad;
        /// <summary>
        /// An array with all gamepads' info.
        /// </summary>
        public static GamePadCapabilities[] GamePadCapabilities => _gamePadCapabilities;
        /// <summary>
        /// An array with all gamepads' deadzone settings.
        /// </summary>
        public static GamePadDeadZone[] GamePadDeadZone => _gamePadDeadZone;
        /// <summary>
        /// The touch panel's previous contacts.
        /// </summary>
        public static TouchCollection OldTouch => _oldTouch;
        /// <summary>
        /// The touch panel's current contacts.
        /// </summary>
        public static TouchCollection NewTouch => _newTouch;
        /// <summary>
        /// Contacts that went away without reporting Released, at their last known location.
        /// Usually empty. A gesture the system takes over arrives as a cancel, which MonoGame
        /// turns into a release, and it releases every contact itself on an orientation change.
        /// This is the net for whatever doesn't. Anything holding on to a touch id can let go here.
        /// </summary>
        public static List<TouchLocation> LostTouches => _lostTouches;
        /// <summary>
        /// Gives info about a touch panel.
        /// </summary>
        public static TouchPanelCapabilities TouchPanelCapabilities => _touchPanelCapabilities;
        /// <summary>
        /// Milliseconds since the game started, from GameTime.TotalGameTime. Conditions that
        /// measure durations read this. Settable for replays or a custom clock.
        /// </summary>
        public static double TotalMS { get; set; }
        /// <summary>
        /// Useful for handling text inputs from any keyboard layouts. This is useful when coding textboxes.
        /// </summary>
        public static List<TextInputEventArgs> TextEvents => _textEvents;
        /// <summary>
        /// Maps a MouseButton to a function that can extract a specific ButtonState from a MouseState.
        /// </summary>
        public static Dictionary<MouseButton, Func<MouseState, ButtonState>> MouseButtons => _mouseButtons;
        /// <summary>
        /// Maps a GamePadButton to a function that can extract a specific ButtonState from a GamePadState.
        /// </summary>
        public static Dictionary<GamePadButton, Func<GamePadState[], int, ButtonState>> GamePadButtons => _gamePadButtons;
        /// <summary>
        /// How far a thumbstick has to be pushed, from 0 to 1, for its direction buttons like <see cref="GamePadButton.LeftThumbstickLeft"/> to be held.
        /// Only the axis the stick is pushed along the most counts, so a diagonal holds one direction instead of two.
        /// </summary>
        public static float ThumbstickThreshold { get; set; } = 0.5f;
        /// <summary>
        /// Used by conditions to know if they've been consumed this frame.
        /// </summary>
        public static uint CurrentFrame => _currentFrame;

        /// <summary>
        /// Call Setup in the game's LoadContent.
        /// </summary>
        /// <param name="game">Your game object.</param>
        public static void Setup(Game game) {
            Game = game;
            Source = null;

            _newIsActive = Game.IsActive;
            _newMouse = Mouse.GetState();
            _newKeyboard = Keyboard.GetState();
            _touchPanelCapabilities = TouchPanel.GetCapabilities();

            for (int i = 0; i < GamePad.MaximumGamePadCount; i++) {
                _gamePadDeadZone[i] = Microsoft.Xna.Framework.Input.GamePadDeadZone.None;
                _newGamepad[i] = GamePad.GetState(i, _gamePadDeadZone[i]);
                _gamePadCapabilities[i] = GamePad.GetCapabilities(i);
            }

            SyncTouchDisplaySize();
            _newTouch = TouchPanel.GetState();
            _oldTouch = _newTouch;

            Pointer.Setup();

            try {
                SubscribeTextInput();
            } catch (MissingMethodException) {
                // MonoGame's GameWindow has no TextInput event on Android.
            }
        }

        /// <summary>
        /// Reads the input from a source instead of the real devices. Tests use it with a <see cref="SimulatedInput"/>.
        /// There's no need for a game in that case.
        /// </summary>
        /// <param name="source">Where the input comes from.</param>
        public static void Setup(IInputSource source) {
            Source = source;
            // The frames start over, so what was consumed on the old ones has to go too.
            _currentFrame = 0;
            Track.KeyboardCondition.Reset();
            Track.MouseCondition.Reset();
            Track.GamePadCondition.Reset();
            Track.TouchCondition.Reset();
            _textEvents.Clear();
            _lostTouches.Clear();

            _newIsActive = source.IsActive;
            _newMouse = source.GetMouse();
            _newKeyboard = source.GetKeyboard();
            for (int i = 0; i < GamePad.MaximumGamePadCount; i++) {
                _gamePadDeadZone[i] = Microsoft.Xna.Framework.Input.GamePadDeadZone.None;
                _newGamepad[i] = source.GetGamePad(i);
            }
            _newTouch = source.GetTouch();
            _oldTouch = _newTouch;

            Pointer.Setup();
        }
        /// <summary>Where the input comes from when it isn't the real devices. Set with <see cref="Setup(IInputSource)"/>.</summary>
        public static IInputSource Source { get; private set; }

        /// <summary>
        /// Call this at the beginning of your update loop.
        /// </summary>
        /// <param name="gameTime">Drives TotalMS, which duration based conditions read.</param>
        public static void UpdateSetup(GameTime gameTime) {
            TotalMS = gameTime.TotalGameTime.TotalMilliseconds;

            _oldIsActive = _newIsActive;
            _oldMouse = _newMouse;
            _oldKeyboard = _newKeyboard;
            _newGamepad.CopyTo(_oldGamePad, 0);

            _oldTouch = _newTouch;
            if (Source is IInputSource source) {
                _newIsActive = source.IsActive;
                _newMouse = source.GetMouse();
                _newKeyboard = source.GetKeyboard();
                for (int i = 0; i < GamePad.MaximumGamePadCount; i++) {
                    _newGamepad[i] = source.GetGamePad(i);
                }
                _newTouch = source.GetTouch();
                _textEvents.AddRange(source.TakeTextInput());
            } else {
                _newIsActive = Game.IsActive;
                _newMouse = Mouse.GetState();
                _newKeyboard = Keyboard.GetState();

                for (int i = 0; i < GamePad.MaximumGamePadCount; i++) {
                    _newGamepad[i] = GamePad.GetState(i, GamePadDeadZone[i]);
                    // On DesktopGL, GetCapabilities allocates the name and identifier strings on every call.
                    if (_newGamepad[i].IsConnected != _oldGamePad[i].IsConnected) {
                        _gamePadCapabilities[i] = GamePad.GetCapabilities(i);
                    }
                }

                SyncTouchDisplaySize();
                _newTouch = TouchPanel.GetState();
                _touchPanelCapabilities = TouchPanel.GetCapabilities();
            }
            FindLostTouches();

            Pointer.Update();

            _currentFrame++;
        }
        /// <summary>
        /// Call this at the end of your update loop.
        /// </summary>
        public static void UpdateCleanup() {
            _textEvents.Clear();
        }

        /// <summary>
        /// Kept in its own method so that a missing event throws here, where Setup can catch it.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void SubscribeTextInput() {
            Window.TextInput -= ProcessTextInput;
            Window.TextInput += ProcessTextInput;
        }
        private static void ProcessTextInput(object sender, TextInputEventArgs e) {
            _textEvents.Add(e);
        }

        /// <summary>
        /// A contact that ends normally shows up once with a Released state. One that goes away
        /// without that is only detectable by missing from this frame's collection.
        /// </summary>
        private static void FindLostTouches() {
            _lostTouches.Clear();

            foreach (TouchLocation t in _oldTouch) {
                if (t.State == TouchLocationState.Released || t.State == TouchLocationState.Invalid) {
                    continue;
                }
                if (!_newTouch.FindById(t.Id, out _)) {
                    _lostTouches.Add(t);
                }
            }
        }
        /// <summary>
        /// Touch positions are scaled by the touch panel's display size, so it has to match the
        /// back buffer that WindowWidth and WindowHeight report. GraphicsDeviceManager sets this
        /// in ApplyChanges, but a window resize changes the back buffer without going through it.
        /// Writing resets the touch scale, so only write on a change.
        /// </summary>
        private static void SyncTouchDisplaySize() {
            if (TouchPanel.DisplayWidth != WindowWidth) {
                TouchPanel.DisplayWidth = WindowWidth;
            }
            if (TouchPanel.DisplayHeight != WindowHeight) {
                TouchPanel.DisplayHeight = WindowHeight;
            }
        }

        /// <summary>
        /// The previous active state.
        /// </summary>
        private static bool _oldIsActive;
        /// <summary>
        /// The current active state.
        /// </summary>
        private static bool _newIsActive;
        /// <summary>
        /// The mouse's previous state.
        /// </summary>
        private static MouseState _oldMouse;
        /// <summary>
        /// The mouse's current state.
        /// </summary>
        private static MouseState _newMouse;
        /// <summary>
        /// The keyboard's previous state.
        /// </summary>
        private static KeyboardState _oldKeyboard;
        /// <summary>
        /// The keyboard's current state.
        /// </summary>
        private static KeyboardState _newKeyboard;
        /// <summary>
        /// An array with all gamepads' previous states.
        /// </summary>
        private static GamePadState[] _oldGamePad = new GamePadState[GamePad.MaximumGamePadCount];
        /// <summary>
        /// An array with all gamepads' current states.
        /// </summary>
        private static GamePadState[] _newGamepad = new GamePadState[GamePad.MaximumGamePadCount];
        /// <summary>
        /// An array with all gamepads' info.
        /// </summary>
        private static GamePadCapabilities[] _gamePadCapabilities = new GamePadCapabilities[GamePad.MaximumGamePadCount];
        /// <summary>
        /// An array with all gamepads' deadzone settings.
        /// </summary>
        private static GamePadDeadZone[] _gamePadDeadZone = new GamePadDeadZone[GamePad.MaximumGamePadCount];
        /// <summary>
        /// The touch panel's previous contacts.
        /// </summary>
        private static TouchCollection _oldTouch;
        /// <summary>
        /// The touch panel's current contacts.
        /// </summary>
        private static TouchCollection _newTouch;
        /// <summary>
        /// Contacts that went away without reporting Released.
        /// </summary>
        private static List<TouchLocation> _lostTouches = new List<TouchLocation>();
        /// <summary>
        /// Gives info about a touch panel.
        /// </summary>
        private static TouchPanelCapabilities _touchPanelCapabilities;
        /// <summary>
        /// Useful for handling text inputs from any keyboard layouts. This is useful when coding textboxes.
        /// </summary>
        private static List<TextInputEventArgs> _textEvents = new List<TextInputEventArgs>();
        private static Dictionary<MouseButton, Func<MouseState, ButtonState>> _mouseButtons = new Dictionary<MouseButton, Func<MouseState, ButtonState>> {
            {MouseButton.LeftButton, s => s.LeftButton},
            {MouseButton.MiddleButton, s => s.MiddleButton},
            {MouseButton.RightButton, s => s.RightButton},
            {MouseButton.XButton1, s => s.XButton1},
            {MouseButton.XButton2, s => s.XButton2},
        };
        private static Dictionary<GamePadButton, Func<GamePadState[], int, ButtonState>> _gamePadButtons = new Dictionary<GamePadButton, Func<GamePadState[], int, ButtonState>> {
            {GamePadButton.A, (s, i) => s[i].Buttons.A},
            {GamePadButton.B, (s, i) => s[i].Buttons.B},
            {GamePadButton.Back, (s, i) => s[i].Buttons.Back},
            {GamePadButton.X, (s, i) => s[i].Buttons.X},
            {GamePadButton.Y, (s, i) => s[i].Buttons.Y},
            {GamePadButton.Start, (s, i) => s[i].Buttons.Start},
            {GamePadButton.LeftShoulder, (s, i) => s[i].Buttons.LeftShoulder},
            {GamePadButton.LeftStick, (s, i) => s[i].Buttons.LeftStick},
            {GamePadButton.RightShoulder, (s, i) => s[i].Buttons.RightShoulder},
            {GamePadButton.RightStick, (s, i) => s[i].Buttons.RightStick},
            {GamePadButton.BigButton, (s, i) => s[i].Buttons.BigButton},
            {GamePadButton.Down, (s, i) => s[i].DPad.Down},
            {GamePadButton.Left, (s, i) => s[i].DPad.Left},
            {GamePadButton.Right, (s, i) => s[i].DPad.Right},
            {GamePadButton.Up, (s, i) => s[i].DPad.Up},
            {GamePadButton.LeftThumbstickLeft, (s, i) => Stick(s[i].ThumbSticks.Left, -1, 0)},
            {GamePadButton.LeftThumbstickRight, (s, i) => Stick(s[i].ThumbSticks.Left, 1, 0)},
            {GamePadButton.LeftThumbstickUp, (s, i) => Stick(s[i].ThumbSticks.Left, 0, 1)},
            {GamePadButton.LeftThumbstickDown, (s, i) => Stick(s[i].ThumbSticks.Left, 0, -1)},
            {GamePadButton.RightThumbstickLeft, (s, i) => Stick(s[i].ThumbSticks.Right, -1, 0)},
            {GamePadButton.RightThumbstickRight, (s, i) => Stick(s[i].ThumbSticks.Right, 1, 0)},
            {GamePadButton.RightThumbstickUp, (s, i) => Stick(s[i].ThumbSticks.Right, 0, 1)},
            {GamePadButton.RightThumbstickDown, (s, i) => Stick(s[i].ThumbSticks.Right, 0, -1)},
        };
        // A thumbstick's y goes up. Ties go to the horizontal axis.
        private static ButtonState Stick(Vector2 stick, int x, int y) {
            float along = stick.X * x + stick.Y * y;
            bool dominant = x != 0 ? MathF.Abs(stick.X) >= MathF.Abs(stick.Y) : MathF.Abs(stick.Y) > MathF.Abs(stick.X);
            return dominant && along >= ThumbstickThreshold ? ButtonState.Pressed : ButtonState.Released;
        }
        private static uint _currentFrame = 0;
    }
}
