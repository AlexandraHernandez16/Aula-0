using UnityEngine;
using UnityEngine.UI;
using Aula0.AI;
using Aula0.Audio;
using Aula0.Core;
using Aula0.Interaction;

namespace Aula0.UI
{
    /// <summary>
    /// Minijuego de Cortacircuitos / Sincronización de Pulso para apagar las terminales maestras anómalas de CECADEC (Nivel 5).
    ///
    /// El jugador debe detener 3 barras de pulso de voltaje dentro de su zona verde con ESPACIO, E, ENTER o clic en el botón.
    /// - Si acierta las 3 fases: se corta la energía de la terminal anómala y se apaga definitivamente.
    /// - Si falla una fase: produce un chispazo eléctrico que sacude la cámara, suena fuerte y alerta a los profesores
    ///   hostiles cercanos (<see cref="TeacherAI.NotifyLoudNoise"/>) para que vayan a investigar esa terminal.
    /// - Se puede abortar en cualquier momento con ESC si un profesor se acerca.
    /// </summary>
    public class TerminalBreakerPanel : MonoBehaviour
    {
        public static TerminalBreakerPanel Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        const int PhaseCount = 5;
        const float TrackWidth = 620f;
        const float TrackHeight = 34f;

        static readonly string[] PhaseNames =
        {
            "FASE 1 · BUS DE DATOS",
            "FASE 2 · SUBRED LOCAL",
            "FASE 3 · NÚCLEO DE RED",
            "FASE 4 · RELÉ DE POTENCIA",
            "FASE 5 · FUENTE MAESTRA"
        };

        static readonly float[] PhaseSpeeds = { 1.45f, 1.75f, 2.05f, 2.35f, 2.65f };
        static readonly float[] ZoneWidths = { 135f, 115f, 98f, 84f, 70f };

        GameObject panel;
        Image outerBorder;
        Text headerTitle;
        Text statusLabel;
        Text hintLabel;

        readonly Image[] trackBgs = new Image[PhaseCount];
        readonly RectTransform[] greenZones = new RectTransform[PhaseCount];
        readonly Image[] greenZoneImgs = new Image[PhaseCount];
        readonly RectTransform[] needles = new RectTransform[PhaseCount];
        readonly Image[] needleImgs = new Image[PhaseCount];
        readonly Text[] phaseStatusLabels = new Text[PhaseCount];

        readonly float[] zoneCenterNorm = new float[PhaseCount]; // 0.2 .. 0.8
        readonly float[] zoneHalfNorm = new float[PhaseCount];
        readonly float[] needleNorm = new float[PhaseCount];

        AnomalousTerminal activeTerminal;
        int currentPhase;
        float phaseTime;
        float sparkFlashTimer;
        float successCloseTimer;
        bool completedAll;
        bool failedClosePending;

        public bool IsOpen { get; private set; }
        public int OpenedFrame { get; private set; }

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Build(Transform canvas)
        {
            var root = UiFactory.Node("TerminalBreakerPanel", canvas);
            UiFactory.Fill(root);
            panel = root.gameObject;

            var dim = UiFactory.Box(root, "Dim", new Color(0f, 0.02f, 0.01f, 0.72f));
            UiFactory.Fill(dim.rectTransform);

            outerBorder = UiFactory.Box(root, "OuterBorder", new Color(0.16f, 0.75f, 0.36f, 0.95f));
            UiFactory.Place(outerBorder.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1020f, 780f));

            var console = UiFactory.Box(outerBorder.transform, "ConsoleBg", new Color(0.03f, 0.06f, 0.045f, 0.98f));
            UiFactory.Place(console.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1008f, 768f));

            var topBar = UiFactory.Box(console.transform, "TopBar", new Color(0.06f, 0.22f, 0.14f, 1f));
            UiFactory.Place(topBar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(996f, 64f));

            headerTitle = UiFactory.Label(topBar.transform, "HeaderTitle", "CORTACIRCUITOS CECADEC — SINCRONIZACIÓN DE PULSO", 28, TextAnchor.MiddleCenter, new Color(0.45f, 1f, 0.62f));
            UiFactory.Fill(headerTitle.rectTransform);

            statusLabel = UiFactory.Label(console.transform, "StatusLabel",
                "PROCESO ANÓMALO ACTIVO: detén los 5 pulsos de voltaje dentro de la ZONA VERDE para cortar la energía.",
                22, TextAnchor.MiddleCenter, UiFactory.Ink, Face.Body);
            UiFactory.Place(statusLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(920f, 52f));

            // Construcción de las 5 barras de fase
            for (int i = 0; i < PhaseCount; i++)
            {
                float rowY = -158f - i * 94f;

                var rowLabel = UiFactory.Label(console.transform, "PhaseLabel_" + i, PhaseNames[i], 22, TextAnchor.MiddleLeft, new Color(0.75f, 0.88f, 0.78f));
                UiFactory.Place(rowLabel.rectTransform, new Vector2(0f, 1f), new Vector2(44f, rowY - 4f), new Vector2(310f, 34f));

                var pStatus = UiFactory.Label(console.transform, "PhaseState_" + i, "[EN ESPERA]", 22, TextAnchor.MiddleRight, UiFactory.Dim);
                UiFactory.Place(pStatus.rectTransform, new Vector2(1f, 1f), new Vector2(-44f, rowY - 4f), new Vector2(220f, 34f));
                phaseStatusLabels[i] = pStatus;

                var trackFrame = UiFactory.Box(console.transform, "TrackFrame_" + i, new Color(0.18f, 0.32f, 0.22f, 1f));
                UiFactory.Place(trackFrame.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, rowY - 38f), new Vector2(TrackWidth + 6f, TrackHeight + 6f));

                var trackBg = UiFactory.Box(trackFrame.transform, "TrackBg_" + i, new Color(0.02f, 0.03f, 0.025f, 1f));
                UiFactory.Place(trackBg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TrackWidth, TrackHeight));
                trackBgs[i] = trackBg;

                var gZone = UiFactory.Box(trackBg.transform, "GreenZone_" + i, new Color(0.14f, 0.78f, 0.34f, 0.65f));
                UiFactory.Place(gZone.rectTransform, new Vector2(0f, 0.5f), new Vector2(TrackWidth * 0.5f, 0f), new Vector2(ZoneWidths[i], TrackHeight - 4f));
                gZone.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                greenZones[i] = gZone.rectTransform;
                greenZoneImgs[i] = gZone;

                var centerTick = UiFactory.Box(gZone.transform, "CenterTick", new Color(0.65f, 1f, 0.75f, 0.75f));
                UiFactory.Place(centerTick.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3f, TrackHeight - 6f));

                var needle = UiFactory.Box(trackBg.transform, "Needle_" + i, new Color(1f, 0.92f, 0.35f, 1f));
                UiFactory.Place(needle.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(12f, TrackHeight + 8f));
                needle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                needles[i] = needle.rectTransform;
                needleImgs[i] = needle;
            }

            // Botón interactivo para cortar pulso con clic o teclado
            UiFactory.MakeButton(console.transform, "⚡ CORTAR PULSO DE VOLTAJE [ESPACIO / CLIC]",
                new Vector2(0.5f, 0f), new Vector2(-115f, 52f), new Vector2(580f, 58f), AttemptPulseCut, 25);

            UiFactory.MakeButton(console.transform, "ABORTAR [ESC]",
                new Vector2(0.5f, 0f), new Vector2(325f, 52f), new Vector2(240f, 58f), Close, 23);

            hintLabel = UiFactory.Label(console.transform, "HintBottom",
                "ADVERTENCIA: fallar el corte provoca un chispazo eléctrico que alerta a los profesores cercanos.",
                19, TextAnchor.MiddleCenter, new Color(0.95f, 0.72f, 0.32f, 0.9f), Face.Body);
            UiFactory.Place(hintLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(920f, 28f));

            panel.SetActive(false);
        }

        public void Open(AnomalousTerminal terminal)
        {
            if (terminal == null || IsOpen) return;
            activeTerminal = terminal;
            currentPhase = 0;
            phaseTime = 0f;
            sparkFlashTimer = 0f;
            successCloseTimer = 0f;
            completedAll = false;
            failedClosePending = false;

            headerTitle.text = $"CORTACIRCUITOS CECADEC — {terminal.name.Replace("ObjectiveTerminal_", "").ToUpperInvariant()}";
            statusLabel.text = "PROCESO ANÓMALO ACTIVO: detén los 5 pulsos de voltaje dentro de la ZONA VERDE.";
            statusLabel.color = UiFactory.Ink;
            outerBorder.color = new Color(0.16f, 0.75f, 0.36f, 0.95f);

            for (int i = 0; i < PhaseCount; i++)
            {
                float halfW = (ZoneWidths[i] / TrackWidth) * 0.5f;
                zoneHalfNorm[i] = halfW;
                zoneCenterNorm[i] = Random.Range(0.24f + halfW, 0.76f - halfW);
                needleNorm[i] = 0.08f;

                greenZones[i].anchoredPosition = new Vector2(zoneCenterNorm[i] * TrackWidth, 0f);
                needles[i].anchoredPosition = new Vector2(needleNorm[i] * TrackWidth, 0f);
            }

            RefreshPhaseVisuals();
            panel.SetActive(true);
            IsOpen = true;
            OpenedFrame = Time.frameCount;
            GameState.PushUiLock();

            if (AudioService.Lib != null && activeTerminal != null)
                AudioService.PlaySfx(AudioService.Lib.flickerBuzz, activeTerminal.transform.position, 0.35f, 10f);
        }

        public void Close()
        {
            if (!IsOpen) return;
            panel.SetActive(false);
            IsOpen = false;
            activeTerminal = null;
            GameState.PopUiLock();
        }

        void Update()
        {
            if (!IsOpen) return;

            if (GameState.Captured || activeTerminal == null || activeTerminal.IsShutDown)
            {
                Close();
                return;
            }

            float dt = Time.unscaledDeltaTime;

            if (sparkFlashTimer > 0f)
            {
                sparkFlashTimer -= dt;
                if (sparkFlashTimer <= 0f && !completedAll)
                {
                    outerBorder.color = new Color(0.16f, 0.75f, 0.36f, 0.95f);
                    if (failedClosePending)
                    {
                        failedClosePending = false;
                        Close();
                        return;
                    }
                }
            }

            if (completedAll)
            {
                successCloseTimer -= dt;
                if (successCloseTimer <= 0f)
                {
                    var target = activeTerminal;
                    Close();
                    if (target != null) target.CompleteShutdown();
                }
                return;
            }

            // Movimiento oscilatorio de la aguja de la fase activa
            phaseTime += dt * PhaseSpeeds[currentPhase];
            needleNorm[currentPhase] = Mathf.PingPong(phaseTime, 1f);
            needles[currentPhase].anchoredPosition = new Vector2(needleNorm[currentPhase] * TrackWidth, 0f);

            // Entrada por teclado o mando (en fotogramas posteriores al de apertura)
            if (Time.frameCount > OpenedFrame && (PlayerInput.ConfirmPressed || PlayerInput.InteractPressed))
            {
                AttemptPulseCut();
            }
        }

        public void AttemptPulseCut()
        {
            if (!IsOpen || completedAll || Time.frameCount <= OpenedFrame) return;

            float pos = needleNorm[currentPhase];
            float center = zoneCenterNorm[currentPhase];
            // Margen generoso (+0.025) para que se sienta justo y preciso a la vista
            float half = zoneHalfNorm[currentPhase] + 0.025f;

            if (Mathf.Abs(pos - center) <= half)
            {
                // ¡Fase bloqueada con éxito!
                if (AudioService.Lib != null && activeTerminal != null)
                    AudioService.PlaySfx(AudioService.Lib.interact, activeTerminal.transform.position, 0.85f, 12f);

                currentPhase++;
                phaseTime = Random.Range(0f, 0.35f);

                if (currentPhase >= PhaseCount)
                {
                    completedAll = true;
                    successCloseTimer = 0.28f;
                    outerBorder.color = new Color(0.25f, 1f, 0.55f, 1f);
                    statusLabel.text = "¡ENERGÍA CORTADA CON ÉXITO! APAGANDO TERMINAL ANÓMALA...";
                    statusLabel.color = new Color(0.35f, 1f, 0.55f, 1f);
                    RefreshPhaseVisuals();
                }
                else
                {
                    statusLabel.text = $"¡FASE {currentPhase} CORTADA! Sincroniza la FASE {currentPhase + 1} en la zona verde.";
                    statusLabel.color = new Color(0.65f, 1f, 0.72f, 1f);
                    RefreshPhaseVisuals();
                }
            }
            else
            {
                // ¡Fallo! Cortocircuito con susto fuerte que hace correr al profesor hacia la terminal
                sparkFlashTimer = 0.42f;
                failedClosePending = true;
                outerBorder.color = UiFactory.Danger;
                statusLabel.text = "¡CORTOCIRCUITO! ¡EL PROFESOR VIENE CORRIENDO — ESCÓNDETE!";
                statusLabel.color = new Color(1f, 0.35f, 0.30f, 1f);
                phaseStatusLabels[currentPhase].text = "[¡CORTO!]";
                phaseStatusLabels[currentPhase].color = new Color(1f, 0.32f, 0.28f, 1f);

                GameEvents.CameraShake = Mathf.Max(GameEvents.CameraShake, 0.90f);
                GameEvents.RaiseToast("¡CORTOCIRCUITO! ¡El profesor escuchó el estallido y viene corriendo — ESCÓNDETE!");

                if (activeTerminal != null)
                {
                    Vector3 tPos = activeTerminal.transform.position;
                    if (AudioService.Lib != null)
                    {
                        AudioService.PlaySfx(AudioService.Lib.capture, tPos, 0.95f, 22f);
                        AudioService.PlaySfx(AudioService.Lib.flickerBuzz, tPos, 1.0f, 24f);
                        AudioService.PlaySfx(AudioService.Lib.doorClose, tPos, 0.85f, 26f);
                    }
                    TeacherAI.NotifyLoudNoise(tPos, 55f, rush: true);
                }
            }
        }

        void RefreshPhaseVisuals()
        {
            for (int i = 0; i < PhaseCount; i++)
            {
                if (i < currentPhase)
                {
                    phaseStatusLabels[i].text = "[CORTADO ✓]";
                    phaseStatusLabels[i].color = new Color(0.35f, 1f, 0.55f, 1f);
                    greenZoneImgs[i].color = new Color(0.2f, 0.92f, 0.45f, 0.85f);
                    needleImgs[i].color = new Color(0.45f, 1f, 0.65f, 1f);
                }
                else if (i == currentPhase && !completedAll)
                {
                    phaseStatusLabels[i].text = "[ACTIVO ⚡]";
                    phaseStatusLabels[i].color = UiFactory.Accent;
                    greenZoneImgs[i].color = new Color(0.14f, 0.78f, 0.34f, 0.72f);
                    needleImgs[i].color = new Color(1f, 0.92f, 0.35f, 1f);
                }
                else
                {
                    phaseStatusLabels[i].text = "[EN ESPERA]";
                    phaseStatusLabels[i].color = UiFactory.Dim;
                    greenZoneImgs[i].color = new Color(0.10f, 0.42f, 0.20f, 0.38f);
                    needleImgs[i].color = new Color(0.55f, 0.58f, 0.55f, 0.45f);
                }
            }
        }
    }
}
