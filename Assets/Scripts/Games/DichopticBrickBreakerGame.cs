using System.Collections.Generic;
using UnityEngine;
using VisionQuestVR.Core;
using VisionQuestVR.Themes;
using VisionQuestVR.XR;

namespace VisionQuestVR.Games
{
    /// <summary>
    /// Dichoptic Amblyopia Therapy Game:
    /// - Kids Mode: "Cosmic Bubble Pop"
    /// - Adults Mode: "Prism Arkanoid"
    ///
    /// Clinical mechanism: The paddle & ball are rendered exclusively to the Amblyopic Eye,
    /// targets/bricks are split across Fellow & Amblyopic Eyes, and the arena frame is BinocularShared
    /// to anchor fusion. An adaptive staircase gradually increases Fellow-Eye contrast as accuracy improves.
    /// </summary>
    public class DichopticBrickBreakerGame : BaseTherapyGame
    {
        public override string GameId => "dichoptic_brick_breaker";
        public override string KidsTitle => "Cosmic Bubble Pop";
        public override string AdultsTitle => "Prism Arkanoid";
        public override TherapyCategory Category => TherapyCategory.DichopticAmblyopia;
        public override string ClinicalObjective =>
            "Anti-suppression & binocular integration via dichoptic contrast balancing.";

        [SerializeField] private float boardWidth = 2.0f;
        [SerializeField] private float boardHeight = 1.4f;
        [SerializeField] private float paddleSpeed = 1.8f;
        [SerializeField] private float ballSpeed = 1.25f;

        private GameObject _boardRoot;
        private GameObject _paddle;
        private GameObject _ball;
        private readonly List<GameObject> _bricks = new List<GameObject>();

        private Vector2 _ballPos;
        private Vector2 _ballVel;
        private float _paddleX;
        private EyeSide _amblyopicEye = EyeSide.Left;
        private EyeSide _fellowEye = EyeSide.Right;
        private AdaptiveStaircase _contrastStaircase;

        protected override void OnGameStart()
        {
            if (DichopticRenderController.Instance != null)
            {
                _amblyopicEye = DichopticRenderController.Instance.GetAmblyopicEye();
                if (_amblyopicEye == EyeSide.Both) _amblyopicEye = EyeSide.Left;
                _fellowEye = _amblyopicEye == EyeSide.Left ? EyeSide.Right : EyeSide.Left;
            }

            float startFellowContrast = DichopticRenderController.Instance != null
                ? (_fellowEye == EyeSide.Left
                    ? DichopticRenderController.Instance.LeftProfile.contrast
                    : DichopticRenderController.Instance.RightProfile.contrast)
                : 0.50f;

            _contrastStaircase = new AdaptiveStaircase(
                startValue: startFellowContrast,
                minValue: 0.15f,
                maxValue: 1.0f,
                initialStepSize: 0.05f,
                minStepSize: 0.02f,
                downCount: 3,
                upCount: 1,
                higherIsHarder: true);

            BuildArena();
            ResetBall();
        }

        protected override void OnGameTick(float dt)
        {
            if (_boardRoot == null || XRGazeAndControllerInput.Instance == null) return;

            // Move paddle
            float inputX = XRGazeAndControllerInput.Instance.GetPrimary2DAxis().x;
            float halfW = boardWidth * 0.5f - 0.22f;
            _paddleX = Mathf.Clamp(_paddleX + inputX * paddleSpeed * dt, -halfW, halfW);
            _paddle.transform.localPosition = new Vector3(_paddleX, -boardHeight * 0.42f, 0f);

            // Move ball
            _ballPos += _ballVel * dt;

            // Wall bounces
            float wallX = boardWidth * 0.5f - 0.06f;
            float wallY = boardHeight * 0.5f - 0.06f;
            if (_ballPos.x <= -wallX || _ballPos.x >= wallX)
            {
                _ballPos.x = Mathf.Clamp(_ballPos.x, -wallX, wallX);
                _ballVel.x = -_ballVel.x;
            }
            if (_ballPos.y >= wallY)
            {
                _ballPos.y = wallY;
                _ballVel.y = -Mathf.Abs(_ballVel.y);
            }

            // Paddle collision
            float paddleY = -boardHeight * 0.42f;
            if (_ballVel.y < 0f &&
                Mathf.Abs(_ballPos.y - paddleY) < 0.08f &&
                Mathf.Abs(_ballPos.x - _paddleX) < 0.24f)
            {
                float hitOffset = (_ballPos.x - _paddleX) / 0.24f;
                _ballVel = new Vector2(hitOffset * 0.9f, 1f).normalized * ballSpeed;
            }

            // Missed ball -> lower fellow eye contrast slightly to ease suppression
            if (_ballPos.y < -wallY)
            {
                RecordTrialOutcome(correct: false, scoreDelta: 0);
                float nextContrast = _contrastStaircase.RecordTrial(false);
                DichopticRenderController.Instance?.SetEyeContrast(_fellowEye, nextContrast);
                EmitHudStatus($"Keep tracking! Fellow eye contrast: {Mathf.RoundToInt(nextContrast * 100)}%");
                ResetBall();
            }

            // Brick collisions
            for (int i = _bricks.Count - 1; i >= 0; i--)
            {
                GameObject brick = _bricks[i];
                if (brick == null) continue;
                Vector3 bp = brick.transform.localPosition;
                if (Mathf.Abs(_ballPos.x - bp.x) < 0.16f && Mathf.Abs(_ballPos.y - bp.y) < 0.08f)
                {
                    _ballVel.y = -_ballVel.y;
                    Destroy(brick);
                    _bricks.RemoveAt(i);

                    RecordTrialOutcome(correct: true, scoreDelta: 100);
                    float nextContrast = _contrastStaircase.RecordTrial(true);
                    DichopticRenderController.Instance?.SetEyeContrast(_fellowEye, nextContrast);
                    if (ActiveRecord != null) ActiveRecord.adaptiveLevelReached = Mathf.RoundToInt(nextContrast * 100f);

                    string praise = ThemeManager.Instance != null ? ThemeManager.Instance.GetRandomFeedbackPhrase() : "Hit!";
                    EmitHudStatus($"{praise} Fellow contrast: {Mathf.RoundToInt(nextContrast * 100)}%");
                    break;
                }
            }

            if (_bricks.Count == 0)
            {
                SpawnBricks();
            }

            _ball.transform.localPosition = new Vector3(_ballPos.x, _ballPos.y, 0f);
        }

        private void BuildArena()
        {
            OnGameCleanup();
            _boardRoot = new GameObject("DichopticBrickBreaker_Arena");
            _boardRoot.transform.SetParent(ArenaRoot, true);
            _boardRoot.transform.position = ArenaRoot.position + ArenaRoot.forward * arenaDistanceMeters;
            _boardRoot.transform.rotation = ArenaRoot.rotation;

            // Binocular fusion border (visible to BOTH eyes)
            CreateFrameBar(new Vector3(0f, boardHeight * 0.5f, 0f), new Vector3(boardWidth + 0.06f, 0.04f, 0.04f));
            CreateFrameBar(new Vector3(-boardWidth * 0.5f, 0f, 0f), new Vector3(0.04f, boardHeight, 0.04f));
            CreateFrameBar(new Vector3(boardWidth * 0.5f, 0f, 0f), new Vector3(0.04f, boardHeight, 0.04f));

            // Paddle -> Amblyopic Eye Only
            _paddle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _paddle.name = "Paddle_AmblyopicEye";
            _paddle.transform.SetParent(_boardRoot.transform, false);
            _paddle.transform.localScale = new Vector3(0.42f * GetThemeScaleMultiplier(), 0.07f, 0.06f);
            ApplyColor(_paddle, GetThemePrimaryColor());
            _paddle.AddComponent<DichopticTargetTag>().SetEye(_amblyopicEye);

            // Ball -> Amblyopic Eye Only
            _ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _ball.name = "Ball_AmblyopicEye";
            _ball.transform.SetParent(_boardRoot.transform, false);
            _ball.transform.localScale = Vector3.one * (0.09f * GetThemeScaleMultiplier());
            ApplyColor(_ball, GetThemeAccentColor());
            _ball.AddComponent<DichopticTargetTag>().SetEye(_amblyopicEye);

            SpawnBricks();
        }

        private void SpawnBricks()
        {
            int cols = 6;
            int rows = 3;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    PrimitiveType shape = (ThemeManager.Instance != null && ThemeManager.Instance.CurrentMode == AgeThemeMode.Kids)
                        ? PrimitiveType.Sphere
                        : PrimitiveType.Cube;

                    GameObject brick = GameObject.CreatePrimitive(shape);
                    brick.name = $"Target_{r}_{c}";
                    brick.transform.SetParent(_boardRoot.transform, false);
                    float x = Mathf.Lerp(-boardWidth * 0.38f, boardWidth * 0.38f, c / (float)(cols - 1));
                    float y = boardHeight * 0.34f - r * 0.17f;
                    brick.transform.localPosition = new Vector3(x, y, 0f);
                    brick.transform.localScale = shape == PrimitiveType.Sphere
                        ? Vector3.one * 0.14f
                        : new Vector3(0.24f, 0.09f, 0.06f);

                    // Checkerboard dichoptic split: fellow-eye targets force binocular fusion to aim!
                    EyeSide brickEye = ((r + c) % 2 == 0) ? _fellowEye : _amblyopicEye;
                    ApplyColor(brick, brickEye == _fellowEye ? GetThemeSecondaryColor() : GetThemePrimaryColor());
                    brick.AddComponent<DichopticTargetTag>().SetEye(brickEye);
                    _bricks.Add(brick);
                }
            }
        }

        private void CreateFrameBar(Vector3 localPos, Vector3 scale)
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.transform.SetParent(_boardRoot.transform, false);
            bar.transform.localPosition = localPos;
            bar.transform.localScale = scale;
            ApplyColor(bar, Color.white);
            bar.AddComponent<DichopticTargetTag>().SetEye(EyeSide.Both);
        }

        private void ResetBall()
        {
            _ballPos = new Vector2(0f, -0.15f);
            _ballVel = new Vector2(Random.Range(-0.5f, 0.5f), 1f).normalized * ballSpeed;
        }

        private static void ApplyColor(GameObject obj, Color color)
        {
            var r = obj.GetComponent<Renderer>();
            if (r != null)
            {
                r.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                r.material.color = color;
            }
        }

        protected override void OnGameCleanup()
        {
            _bricks.Clear();
            if (_boardRoot != null) Destroy(_boardRoot);
        }
    }
}
