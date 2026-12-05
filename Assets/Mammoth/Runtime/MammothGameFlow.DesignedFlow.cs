using UnityEngine;

namespace Mammoth
{
    public partial class MammothGameFlow
    {
        [Tooltip("Keep feedback readable without decorative motion.")]
        public bool reducedMotion;
        // Used by editor integration tests so a synthetic run never overwrites local records.
        [System.NonSerialized] public bool suppressRecordPersistence;
        float resultsEnteredAt;
        MammothFlowState lastDesignedState;

        void DesignedIntro()
        {
            float t = Time.unscaledTime - introStart;
            int index = 0;
            for (int i = 0; i < IntroBeats.Length; i++) if (t >= IntroBeats[i].t) index = i;
            var beat = IntroBeats[index];
            var r = new Rect(CenterX(830), 490, 830, 150); Card(r);
            Art(new Rect(r.x + 16, r.y + 26, 95, 95), "duo");
            Txt(new Rect(r.x + 120, r.y + 18, 680, 50), beat.title, 32);
            Txt(new Rect(r.x + 120, r.y + 70, 680, 65), beat.sub, 22);
            if (Action(new Rect(view.x - 195, 30, 170, 50), "Skip", RoleFill[2])) ExitIntro();
        }

        void DesignedSetup()
        {
            Dim(.18f);
            var r = new Rect(CenterX(1080), 35, 1080, 635); Card(r);
            Txt(new Rect(r.x, 52, r.width, 55), keyboardMode ? "Ready to try the trail?" : "Let's find our team", 34);
            Txt(new Rect(r.x + 25, 110, r.width - 50, 36), keyboardMode ? "Keyboard preview · Camera input is off" : "Stand side by side. Keep your whole body in view.", 22);
            var camera = new Rect(r.x + 35, 168, 600, 338);
            Card(camera, Hex("#E9E6EA"), false);
            bool imageReady = !keyboardMode && CameraImage(out _, out _);
            if (keyboardMode)
            {
                Art(new Rect(camera.center.x - 65, 195, 130, 130), "duo");
                Txt(new Rect(camera.x + 25, 350, camera.width - 50, 110), "W / S  ·  Set the pace\nA / D  ·  Steer     Space  ·  Jump     E  ·  Grab", 23);
            }
            else if (imageReady && CameraImage(out var tex, out var uv))
            {
                var inner = Fit(new Rect(camera.x + 8, camera.y + 8, camera.width - 16, camera.height - 16), CameraAspect());
                GUI.DrawTextureWithTexCoords(inner, tex, uv); DrawSkeletons(inner, 4); DrawPlayerZones(inner, true); DrawRecognitionBadges(inner, inner.y + 25, 17);
            }
            else
            {
                Art(new Rect(camera.center.x - 52, 210, 104, 104), "duo");
                Txt(new Rect(camera.x + 25, 335, camera.width - 50, 45), "We can't see you yet", 29, Hex("#B94E58"));
                Txt(new Rect(camera.x + 35, 390, camera.width - 70, 80), browserMode ? "Start the camera on the browser page,\nthen return here." : "Check camera access, or try the browser camera.", 21);
            }
            float sx = r.x + 670, sw = 375;
            for (int i = 0; i < 3; i++)
            {
                var row = new Rect(sx, 168 + i * 74, sw, 64); bool seen = PlayerVisible(i);
                Card(row, seen ? RoleEdge[i] : Hex("#F7F1ED"), false);
                Card(new Rect(row.x + 3, row.y + 3, row.width - 6, row.height - 6), seen ? RoleFill[i] : Paper, false);
                if (!seen) Dashed(row, Hex("#C96D70"));
                Circle(new Rect(row.x + 8, row.y + 5, 54, 54), Paper);
                Art(new Rect(row.x + 13, row.y + 5, 44, 54), RoleAsset[i]);
                Txt(new Rect(row.x + 72, row.y + 4, 290, 25), RoleLabel[i], 16, TextInk, TextAnchor.MiddleLeft);
                Txt(new Rect(row.x + 72, row.y + 30, 290, 29), seen ? "In view" : "Step into view", 19, seen ? RoleEdge[i] : Hex("#B94E58"), TextAnchor.MiddleLeft);
            }
            float progress = TrackingOk ? 1 : receiver != null && receiver.State != null ? receiver.State.calibrationProgress : 0;
            Txt(new Rect(sx, 403, sw, 60), TrackingOk ? "All set. Let's go!" : "Hands down and apart.\nHold still for 3 seconds.", 21);
            Card(new Rect(sx, 474, sw, 14), Hex("#E4DCEF"), false);
            if (progress > 0) Card(new Rect(sx, 474, Mathf.Max(14, sw * progress), 14), BlueInk, false);
            if (!keyboardMode && !imageReady && Action(new Rect(sx, 510, sw, 44), "Use browser camera", RoleFill[1])) UseBrowserCamera();
            if (Action(new Rect(r.x + 35, 586, 175, 52), "Home", RoleFill[2])) EnterHome();
            if (Action(new Rect(r.x + 230, 586, 260, 52), keyboardMode ? "Use camera" : "Keyboard preview", RoleFill[1])) { UseKeyboard(!keyboardMode); if (!keyboardMode) StartCamera(); }
            if (Action(new Rect(r.xMax - 265, 586, 230, 52), "Continue", null, TrackingOk)) AfterSetup();
        }

        void DesignedPractice()
        {
            int i = (int)practiceRole;
            var r = new Rect(CenterX(820), 45, 820, 465); LearningCard(r);
            Art(new Rect(r.x + 20, 65, 140, 160), RoleAsset[i]);
            Txt(new Rect(r.x + 175, 65, 610, 60), RoleJob[i] + " practice", 35, RoleEdge[i]);
            string[] instructions = { "Lower your hands to slow down.\nRaise them to go faster.", "Tilt your shoulders left, then right.\nStand straight to hold your line.", "Raise both hands to jump.\nClap near an acorn to grab it." };
            Txt(new Rect(r.x + 175, 140, 610, 90), instructions[i], 24);
            if (i == 0) DrawSpeedGauge(new Rect(r.x + 45, 275, 730, 70), false);
            else if (i == 1) DrawSteerMeter(new Rect(r.x + 45, 275, 730, 70), false);
            else {
                Art(new Rect(r.x + 155, 250, 100, 105), "acorn");
                Txt(new Rect(r.x + 285, 258, 450, 100), controller != null && controller.Airborne ? "In the air! Now clap." : "Low acorn: clap.\nHigh acorn: jump, then clap.", 26);
            }
            string[] keys = { "Keyboard: S / W", "Keyboard: A / D", "Keyboard: Space / E" };
            Txt(new Rect(r.x + 30, 367, 760, 35), keyboardMode ? keys[i] : "Practice freely. This does not affect your score.", 19);
            if (Action(new Rect(r.center.x - 125, 430, 250, 50), "Choose another move", RoleFill[2]))
            { DestroyPracticeAcorn(); if (controller) controller.ResetRun(); SetControl(false, false, false); SetCamera(MammothCameraMode.Showcase); State = MammothFlowState.PracticeSelect; }
        }

        // Cubic-bezier(0,0,.58,1), the Figma ease-out curve.
        static float MotionEase(float x)
        {
            x = Mathf.Clamp01(x); float lo = 0, hi = 1, t = x;
            for (int i = 0; i < 12; i++) { t = (lo + hi) * .5f; float bx = 3 * (1 - t) * t * t * .58f + t * t * t; if (bx < x) lo = t; else hi = t; }
            return 3 * (1 - t) * t * t + t * t * t;
        }
        static float Track(float t, float[] times, float[] values)
        {
            for (int i = 1; i < times.Length; i++) if (t <= times[i]) return Mathf.Lerp(values[i-1], values[i], MotionEase(Mathf.InverseLerp(times[i-1], times[i], t)));
            return values[values.Length - 1];
        }
        void Confetti(float elapsed, Rect area, int count)
        {
            if (reducedMotion || elapsed > 2.5f) return;
            var before = GUI.color;
            Color[] colors = { Hex("#E8A5B9"), Hex("#83C8E2"), Hex("#C6AFE4"), Hex("#FFD56E") };
            for (int i = 0; i < count; i++) {
                float delay = (i % 5) * .045f, t = Mathf.Max(0, elapsed - delay);
                float x = area.x + ((i * 73) % 101) / 101f * area.width;
                float y = area.y + t * (65 + i % 4 * 19) + 30 * t * t;
                var c = colors[i % colors.Length]; c.a = Mathf.Clamp01((2.5f - t) / .7f); GUI.color = c;
                var rect = new Rect(x + Mathf.Sin(t * 3 + i) * 15, y, 5 + i % 3, 10);
                Rotate(rect, i * 21 + t * 120, () => GUI.DrawTexture(rect, whiteTex));
            }
            GUI.color = before;
        }
        void ClippedArt(Rect rect, string name, float fraction)
        {
            var tex = Art(name); if (!tex || fraction <= 0) return;
            fraction = Mathf.Clamp01(fraction);
            GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.y, rect.width * fraction, rect.height), tex, new Rect(0, 0, fraction, 1));
        }
        void DesignedMotionFeedback()
        {
            if (State != MammothFlowState.Playing && State != MammothFlowState.Practice && State != MammothFlowState.Tutorial) return;
            if (string.IsNullOrEmpty(designedFeedback)) return;
            float t = Time.unscaledTime - designedFeedbackAt; if (t > 1.4f) return;
            bool caught = designedFeedback == "caught", miss = designedFeedback == "miss", clear = designedFeedback == "clear";
            if(miss) { float mx=CenterX(186.67f); Art(new Rect(mx+15.33f,70,33.18f,41.8f),"miss-acorn"); Txt(new Rect(mx+86,67.67f,85,43.33f),"MISS",32,Hex("#55515B"),TextAnchor.MiddleLeft); return; }
            float x = CenterX(346.67f), angle = 0, scale = 1;
            var feedbackColor = GUI.color;
            if (caught) { GUI.color *= new Color(1,1,1,1-Mathf.Clamp01((t-1f)/.4f)); DrawCaughtAcorn(x,t); }
            if (clear) {
                Art(new Rect(x, 76, 115, 65), "log");
                ClippedArt(new Rect(x - 5, 22, 135, 85), "jump-arc", reducedMotion ? 1 : MotionEase(t / .55f));
            } else if (!caught) {
                float shake = !caught && !miss && !reducedMotion ? Track(t, new[]{0f,.06f,.14f,.24f}, new[]{0f,-4f,1.33f,0f}) : 0;
                Art(new Rect(x + shake + 55 - 55 * scale, 32 + 55 - 55 * scale, 110 * scale, 110 * scale), caught || miss ? "acorn" : "hit", angle, miss ? Hex("#39363E") : Color.white);
            }
            string title = caught ? "Got it!" : miss ? "MISS" : clear ? "Nice jump!" : "Oops!";
            var tr = new Rect(x + 144, 51.33f,210,50.67f);
            if (caught || clear) Txt(new Rect(tr.x + 1, tr.y + 3, tr.width, tr.height), title, caught ? 37 : 40, Hex("#895E36"), TextAnchor.MiddleLeft);
            Txt(tr, title, caught ? 37 : 40, caught || clear ? Hex("#FFE28A") : Hex("#55515B"), TextAnchor.MiddleLeft);
            if (!miss) Txt(new Rect(x + 144, 102,213,31), caught ? "+1 acorn" : clear ? "Obstacle cleared" : "Back on your feet…", caught ? 23 : 24, caught ? Hex("#F6AF25") : TextInk, TextAnchor.MiddleLeft);
            GUI.color = feedbackColor;
        }
    }
}
