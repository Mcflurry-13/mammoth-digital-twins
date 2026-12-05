using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mammoth
{
    // Editable, live UI: text and controls remain native IMGUI, not screenshots.
    // Coordinates use the existing 720-high reference space. Figma = 1920x1080.
    public partial class MammothGameFlow
    {
        public bool useDesignedUI = true;
        [Range(.2f,.85f)] public float learningPanelOpacity = .45f;
        readonly Dictionary<string, Texture2D> designedAssets = new Dictionary<string, Texture2D>();
        string designedFeedback;
        float designedFeedbackAt;
        bool nearCampShown;
        float nearCampAt = -100f;
        MammothTerrainType lastNoticeTerrain = MammothTerrainType.Normal;
        float terrainNoticeAt = -100f;
        const float TerrainNoticeDuration = 4f;
        static float NoticeAlpha(float age, float duration) =>
            Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .35f)) *
            Mathf.SmoothStep(0, 1, Mathf.Clamp01((duration - age) / .5f));
        static Color Hex(string value) { ColorUtility.TryParseHtmlString(value, out var c); return c; }
        static readonly Color Paper = Hex("#FFFBEA"), TextInk = Hex("#58503F"), BlueInk = Hex("#426E92");
        static readonly Color[] RoleFill = { Hex("#F0D4DE"), Hex("#D5E9F2"), Hex("#E4DAF0") };
        static readonly Color[] RoleEdge = { Hex("#BC768D"), Hex("#5C98B6"), Hex("#9275B4") };
        static readonly string[] RoleAsset = { "coral", "blue", "lilac" };
        static readonly string[] RoleLabel = { "LEFT PLAYER", "CENTER PLAYER", "RIGHT PLAYER" };
        static readonly string[] RoleJob = { "Speed", "Steer", "Jump + Grab" };

        Texture2D Art(string name)
        {
            if (!designedAssets.TryGetValue(name, out var image))
            { image = Resources.Load<Texture2D>("DesignedUI/" + name); designedAssets[name] = image; }
            return image;
        }
        void Art(Rect r, string name, float angle = 0f, Color? tint = null)
        {
            var texture = Art(name); if (texture == null) return;
            var matrix = GUI.matrix; var old = GUI.color;
            if (angle != 0f) GUI.matrix = matrix * Matrix4x4.Translate(r.center) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, angle)) * Matrix4x4.Translate(-r.center);
            if (tint.HasValue) GUI.color = old * tint.Value;
            GUI.DrawTexture(r, texture, ScaleMode.ScaleToFit, true);
            GUI.color = old; GUI.matrix = matrix;
        }
        void Txt(Rect r, string value, int size = 20, Color? color = null, TextAnchor align = TextAnchor.MiddleCenter)
        {
            // The imported face is already ExtraBold; requesting a synthetic bold face
            // can make IMGUI fall back to an unrelated installed font.
            var style = new GUIStyle(labelStyle) { fontSize = size, fontStyle = FontStyle.Normal, alignment = align, wordWrap = true };
            style.normal.textColor = color ?? TextInk;
            GUI.Label(r, value, style);
        }
        void Card(Rect r, Color? fill = null, bool shadow = true)
        {
            var old = GUI.color;
            var shape = r.height < 50 ? pillStyle : panelStyle;
            if (shadow) { GUI.color = old * Hex("#514B6840"); GUI.Box(new Rect(r.x + 2, r.y + 6, r.width, r.height), GUIContent.none, shape); }
            GUI.color = old * (fill ?? Paper); GUI.Box(r, GUIContent.none, shape); GUI.color = old;
        }
        void LearningCard(Rect r)
        { var fill=Paper; fill.a=learningPanelOpacity; Card(r,fill,false); }
        bool Action(Rect r, string title, Color? fill = null, bool enabled = true)
        {
            var old = GUI.color; if (!enabled) GUI.color = new Color(1, 1, 1, .45f);
            Card(r, fill ?? Hex("#F6CB75")); Txt(r, title, 21);
            GUI.color = old;
            return enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }
        void Dim(float alpha = .22f)
        {
            var old = GUI.color; GUI.color = new Color(.35f, .33f, .45f, alpha);
            GUI.DrawTexture(new Rect(0, 0, view.x, view.y), whiteTex); GUI.color = old;
        }
        void Rotate(Rect r, float angle, Action draw)
        { var before = GUI.matrix; GUI.matrix = before * Matrix4x4.Translate(r.center) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, angle)) * Matrix4x4.Translate(-r.center); draw(); GUI.matrix = before; }
        bool PlayerVisible(int i)
        {
            if (keyboardMode) return true;
            var s = receiver != null ? receiver.State : null;
            return s != null && s.visible != null && s.visible.Length > i && s.visible[i];
        }
        void Dashed(Rect r, Color color)
        {
            var old = GUI.color; GUI.color = color;
            // Straight edge dashes leave rounded corners open rather than drawing square corners.
            for (float x = r.x + 20; x < r.xMax - 20; x += 13)
            { GUI.DrawTexture(new Rect(x, r.y, 7, 2), whiteTex); GUI.DrawTexture(new Rect(x, r.yMax - 2, 7, 2), whiteTex); }
            for (float y = r.y + 20; y < r.yMax - 20; y += 13)
            { GUI.DrawTexture(new Rect(r.x, y, 2, 7), whiteTex); GUI.DrawTexture(new Rect(r.xMax - 2, y, 2, 7), whiteTex); }
            GUI.color = old;
        }
        void PlayerCard(Rect r, int i, bool? detected = null, string description = null)
        {
            bool visible = detected ?? PlayerVisible(i);
            Card(r, visible ? RoleEdge[i] : Hex("#F7F1ED"), false);
            if (visible) Card(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), RoleFill[i], false);
            else Dashed(r, Hex("#C96D70"));
            Circle(new Rect(r.center.x - 47, r.y + 9, 94, 94), Paper);
            Art(new Rect(r.center.x - 38, r.y + 10, 76, 88), RoleAsset[i], 0, visible ? Color.white : new Color(1, 1, 1, .35f));
            Txt(new Rect(r.x + 5, r.y + 108, r.width - 10, 25), RoleLabel[i], 16);
            Txt(new Rect(r.x + 6, r.y + 135, r.width - 12, 32), description ?? RoleJob[i], 16);
            if (detected.HasValue || description == null)
                Txt(new Rect(r.x + 4, r.y + 171, r.width - 8, 28), visible ? "In view" : "Step into view", 16, visible ? TextInk : Hex("#B94E58"));
        }
        void SetDesignedFeedback(string kind) { designedFeedback = kind; designedFeedbackAt = Time.unscaledTime; }
        void HandleObstacleCleared() { if (State == MammothFlowState.Playing) SetDesignedFeedback("clear"); }
        void UpdateDesignedUI()
        {
            if (State != lastDesignedState) { if (State == MammothFlowState.Results) resultsEnteredAt = Time.unscaledTime; lastDesignedState = State; }
            if (State == MammothFlowState.Ready || State == MammothFlowState.Home || State == MammothFlowState.Tutorial)
            { lastNoticeTerrain = MammothTerrainType.Normal; terrainNoticeAt = -100f; }
            if (State == MammothFlowState.Playing && controller != null && controller.CurrentTerrain != lastNoticeTerrain)
            {
                lastNoticeTerrain = controller.CurrentTerrain;
                // Warn once on entering an actual gameplay surface. Snow scenery is not a hazard.
                terrainNoticeAt = lastNoticeTerrain == MammothTerrainType.Normal ? -100f : controller.RunTime;
            }
            if (State == MammothFlowState.Playing && controller != null && !nearCampShown && controller.Distance >= 470f)
            { nearCampShown = true; nearCampAt = Time.unscaledTime; }
        }

        bool DrawDesignedUI()
        {
            switch (State)
            {
                case MammothFlowState.Intro: DesignedIntro(); return true;
                case MammothFlowState.Setup: DesignedSetup(); return true;
                case MammothFlowState.Practice: DesignedPractice(); return true;
                case MammothFlowState.Home: DesignedHome(); return true;
                case MammothFlowState.Rules: DesignedRules(); return true;
                case MammothFlowState.PracticeSelect: DesignedPracticeSelect(); return true;
                case MammothFlowState.Ready: DesignedReady(); return true;
                case MammothFlowState.Countdown: DrawHighAcornTags(); DesignedHud(); DesignedCountdown(false); return true;
                case MammothFlowState.Playing: DrawHighAcornTags(); DesignedHud(); DesignedCountdown(true); return true;
                case MammothFlowState.Paused: DesignedHud(); DesignedPause(); return true;
                case MammothFlowState.Tutorial: DesignedTutorial(); return true;
                case MammothFlowState.Results: DesignedResults(); return true;
                case MammothFlowState.Ending: DesignedEnding(); return true;
                // Setup and practice retain the existing live calibration/gauge controls.
                // They use the shared Nunito font and cream palette, not a static camera image.
                default: return false;
            }
        }
        void DesignedHome()
        {
            Dim(); var r = new Rect(CenterX(830), 140, 830, 390); Card(r);
            Art(new Rect(r.center.x - 60, 160, 120, 120), "duo");
            Txt(new Rect(r.x, 285, r.width, 65), "The Last Bag of Acorns", 39);
            Txt(new Rect(r.x, 354, r.width, 38), "Over the mountain together.", 23);
            if (Action(new Rect(r.x + 34, 430, 245, 56), "Start adventure")) EnterIntro();
            if (Action(new Rect(r.x + 293, 430, 245, 56), "Practice", RoleFill[1])) State = MammothFlowState.PracticeSelect;
            if (Action(new Rect(r.x + 552, 430, 245, 56), "How to play", RoleFill[2])) EnterRules(false);
        }
        void DesignedRules()
        {
            Dim(); var r = new Rect(CenterX(850), 35, 850, 620); Card(r);
            Txt(new Rect(r.x, 55, r.width, 60), "How we travel together", 36);
            Txt(new Rect(r.x, 115, r.width, 35), "Three teammates. One mammoth.", 23);
            string[] jobs = { "Raise / lower hands", "Lean left / right", "Raise hands / clap" };
            for (int i = 0; i < 3; i++) PlayerCard(new Rect(r.x + 45 + i * 260, 175, 240, 205), i, true, jobs[i]);
            string[] goals = { "Collect acorns", "Jump over logs", "Avoid rocks" };
            for (int i = 0; i < 3; i++)
            {
                var chip = new Rect(r.x + 45 + i * 260, 400, 240, 44);
                Card(chip, RoleFill[i], false);
                Txt(chip, goals[i], 20);
            }
            Txt(new Rect(r.x + 45, 463, 760, 28), "Most acorns wins", 23, RoleEdge[2]);
            Txt(new Rect(r.x + 45, 496, 760, 25), "Same number of acorns? The faster team wins.", 18);

            if (Action(new Rect(r.center.x - (rulesLeadToSetup ? 240 : 110), 550, 220, 56), "Home", RoleFill[2])) EnterHome();
            if (rulesLeadToSetup && Action(new Rect(r.center.x + 20, 550, 220, 56), "Continue")) EnterSetup(false);
        }
        void DesignedPracticeSelect()
        {
            Dim(); var r = new Rect(CenterX(850), 55, 850, 570); Card(r);
            Txt(new Rect(r.x, 75, r.width, 65), "Choose a move to practice", 36);
            Txt(new Rect(r.x, 145, r.width, 40), "Practice is not scored. Try your own role.", 22);
            for (int i = 0; i < 3; i++)
            {
                PlayerCard(new Rect(r.x + 45 + i * 260, 205, 240, 205), i, true);
                if (Action(new Rect(r.x + 45 + i * 260, 430, 240, 54), RoleJob[i], RoleFill[i]))
                { if (TrackingOk) EnterPractice((MammothPracticeRole)i); else EnterSetup(true); }
            }
            if (Action(new Rect(r.center.x - 100, 535, 200, 50), "Home", RoleFill[2])) EnterHome();
        }
        void DesignedReady()
        {
            Dim(); float x = Mathf.Max(290, CenterX(800)); var r = new Rect(x, 80, 800, 455); Card(r);
            Txt(new Rect(x, 95, 800, 60), "Ready for the trail?", 33);
            Txt(new Rect(x + 25, 157, 750, 36), "Lower your hands and keep them apart.", 20);
            for (int i = 0; i < 3; i++) PlayerCard(new Rect(x + 76 + i * 218, 205, 202, 205), i);
            Txt(new Rect(x + 20, 420, 760, 36), TrackingOk ? "Everyone is in view. Let's head out!" : "Waiting for all three teammates…", 20, TrackingOk ? TextInk : Hex("#B94E58"));
            if (Action(new Rect(x + 288, 465, 224, 52), "Ready", null, TrackingOk)) EnterCountdown(false);
            if (Action(new Rect(view.x - 250, 630, 224, 52), "Home", RoleFill[2])) EnterHome();
        }
        void DesignedHud()
        {
            ApprovedHudChrome();
            if (State != MammothFlowState.Playing) return;
            if (controller != null && controller.CurrentTerrain != MammothTerrainType.Normal && controller.RunTime - terrainNoticeAt < TerrainNoticeDuration)
            {
                var old = GUI.color; GUI.color = old * new Color(1, 1, 1, NoticeAlpha(controller.RunTime - terrainNoticeAt, TerrainNoticeDuration));
                bool ice = controller.CurrentTerrain == MammothTerrainType.Ice;
                TerrainPill(ice ? "ice" : "mud", ice ? "SLIPPERY ICE" : "MUD", ice ? "Slow down to keep control" : "Slowing down", ice ? Hex("#E2F4FB") : Hex("#FAE8D5"));
                GUI.color = old;
            }
            else if (Time.unscaledTime - nearCampAt < 4f)
            {
                var old = GUI.color; GUI.color = old * new Color(1, 1, 1, NoticeAlpha(Time.unscaledTime - nearCampAt, 4f));
                TerrainPill("flag", "ALMOST THERE!", "The finish is just ahead!", Hex("#FFF2CE"));
                GUI.color = old;
            }
        }
        void TerrainPill(string icon, string heading, string message, Color fill)
        {
            var r = new Rect(CenterX(440), 170, 440, 80); Card(r, fill);
            Art(new Rect(r.x + 8, r.y + 6, 66, 66), icon);
            Txt(new Rect(r.x + 84, r.y + 9, r.width - 95, 24), heading, 16, RoleEdge[2], TextAnchor.MiddleLeft);
            var messageStyle = new GUIStyle(centerStyle) { fontSize = 21, alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Clip };
            Label(new Rect(r.x + 84, r.y + 36, r.width - 100, 32), message, messageStyle, TextInk);
        }
        void DesignedCountdown(bool go)
        {
            float t = Time.unscaledTime - (go ? goStart : countdownStart);
            if (go && t > .9f) return;
            int beat = Mathf.Clamp(Mathf.FloorToInt(t), 0, 2); float local = go ? t : t - Mathf.Floor(t);
            float pop = reducedMotion ? 1 : Track(local, new[]{0f,.2f,.35f}, new[]{.65f,1.08f,1f});
            float alpha = 1 - Mathf.Clamp01((local - (go ? .6f : .82f)) / (go ? .3f : .18f));
            var old = GUI.color; GUI.color = new Color(1, 1, 1, alpha);
            float size = 200 * pop; var r = new Rect(view.x * .5f - size / 2, 216 - size / 2, size, size);
            var shadow = Hex("#514B6840"); shadow.a *= alpha;
            var paper = Paper; paper.a *= alpha;
            Circle(new Rect(r.x + 2, r.y + 6, r.width, r.height), shadow); Circle(r, paper);
            Txt(r, go ? "Go!" : (3 - beat).ToString(), Mathf.RoundToInt((go ? 74 : 100) * pop), go ? Hex("#986526") : RoleEdge[beat]);
            GUI.color = old;
        }
        void DesignedPause()
        {
            Dim(.35f); var r = new Rect(CenterX(640), 160, 640, 380); Card(r);
            Art(new Rect(r.center.x - 45, r.y + 20, 90, 90), "duo");
            Txt(new Rect(r.x, r.y + 115, r.width, 55), trackingPause ? (TrackingOk ? "Tracking restored" : "Where is our teammate?") : "Take a breather", 34);
            Txt(new Rect(r.x + 30, r.y + 180, r.width - 60, 80), trackingPause ? "Step into view. Lower your hands and hold still.\nContinue when everyone is ready." : "Your time, position and acorns are on hold.\nContinue when everyone is ready.", 21);
            if (Action(new Rect(r.x + 50, r.y + 290, 240, 56), "Home", RoleFill[2])) EnterHome();
            if (Action(new Rect(r.x + 350, r.y + 290, 240, 56), "Continue", null, ReadyToContinue)) EnterCountdown(true);
        }
        void DesignedTutorial()
        {
            if (tutorialStep >= 4)
            {
                Dim(); var done = new Rect(CenterX(780), 140, 780, 380); Card(done);
                Art(new Rect(done.center.x - 65, 160, 130, 130), "duo");
                Txt(new Rect(done.x, 300, done.width, 65), "You're ready to roam!", 38);
                Txt(new Rect(done.x + 40, 370, done.width - 80, 90), "A little teamwork goes a long way.\nThe snowy trail is waiting for you.", 24); return;
            }
            int s = tutorialStep; int role = s == 0 ? 0 : s == 1 ? 1 : 2;
            string[] titles = { "Set the pace", "Lean into the turn", "Up and over!", "Grab an acorn" };
            string[] body = { "Lower your hands to slow down.\nRaise them to go faster.", "Tilt your shoulders left,\nthen tilt them right.", "Raise both hands together\nto jump over obstacles.", "Clap when an acorn is close\nto collect it with the trunk." };
            string[] art = { "speed", "steer", "jump", "grab" };
            var left = new Rect(55, 70, 300, 410); LearningCard(left);
            Art(new Rect(left.center.x - 50, 95, 100, 125), RoleAsset[role]);
            Txt(new Rect(left.x + 12, 230, left.width - 24, 80), s == 0 ? "One pace.\nMove together." : s == 1 ? "One turn.\nLean together." : s == 2 ? "One leap.\nRise together." : "One clap.\nCollect together.", 29);
            for (int i = 0; i < 3; i++) { var chip = new Rect(left.x + 20, 325 + i * 43, 260, 34); Card(chip, RoleFill[i], false); Txt(chip, RoleJob[i], 18, i == role ? RoleEdge[i] : TextInk); }
            var right = new Rect(Mathf.Max(420, view.x - 690), 70, 640, 520); LearningCard(right);
            Txt(new Rect(right.x + 25, 87, right.width - 50, 34), (s + 1).ToString("00") + " / 04  ·  " + RoleJob[role].ToUpperInvariant(), 23, RoleEdge[role]);
            Art(new Rect(right.x + 90, 135, 460, 225), art[s]);
            Txt(new Rect(right.x + 30, 365, right.width - 60, 52), titles[s], 34);
            Txt(new Rect(right.x + 30, 420, right.width - 60, 74), body[s], 23);
            string status = s == 0 ? (tutLowSpeed ? "Slow: done" : "Try slow") + "  /  " + (tutHighSpeed ? "Fast: done" : "Try fast") : s == 1 ? (tutLeft ? "Left: done" : "Try left") + "  /  " + (tutRight ? "Right: done" : "Try right") : s == 2 ? "Try one jump" : "Try one successful grab";
            Card(new Rect(right.x + 30, 505, right.width - 60, 48), RoleFill[2], false); Txt(new Rect(right.x + 30, 505, right.width - 60, 48), status, 22);
            if (Action(new Rect(view.x - 215, 625, 190, 50), "Skip step", RoleFill[2])) NextTutorialStep();
            if (Action(new Rect(view.x - 425, 625, 190, 50), "Skip tutorial")) { DestroyPracticeAcorn(); tutorialDoneThisSession = true; EnterReady(); }
        }
        void DesignedEnding()
        {
            // Keep the final approach unobstructed until the camera has settled.
        }
        void DesignedResults()
        {
            Dim(.25f); Txt(new Rect(0, 45, view.x, 60), "We Made It To Camp", 38, Paper);
            float x = view.x * .28f;
            DrawResultAcorn(x, Time.unscaledTime - resultsEnteredAt);
            Confetti(Time.unscaledTime - resultsEnteredAt, new Rect(35, 10, view.x - 70, 650), 30);
            var stats = new Rect(x - 195, 420, 390, 180);
            Rotate(stats, -2, () => {
                Card(stats); Txt(new Rect(stats.x, stats.y + 13, stats.width, 30), "YOUR HAUL", 17, Acorn);
                Txt(new Rect(stats.x, stats.y + 45, stats.width, 45), (controller != null ? controller.Acorns : 0) + " / " + totalAcorns + " ACORNS", 30, Hex("#A4652D"));
                Txt(new Rect(stats.x, stats.y + 95, stats.width, 45), "FINISH TIME  " + FormatTime(controller != null ? controller.RunTime : 0), 28, BlueInk);
                Txt(new Rect(stats.x, stats.y + 143, stats.width, 25), (controller != null ? controller.Collisions : 0) + " bumps · Everyone made it home", 15);
            });
            float bw = 440, bh = 190 + Mathf.Max(1, ranking.Count) * 58;
            var board = new Rect(view.x * .53f, 150, bw, bh);
            Rotate(board, 2, () => {
                Card(board); Txt(new Rect(board.x + 22, board.y + 16, bw - 44, 42), "TRAIL RECORDS", 27, RoleEdge[2], TextAnchor.MiddleLeft);
                Txt(new Rect(board.x + 22, board.y + 60, bw - 44, 26), "Most acorns first · Time breaks ties", 16, TextInk, TextAnchor.MiddleLeft);
                if (ranking.Count == 0) Txt(new Rect(board.x + 20, board.y + 95, bw - 40, 55), "No completed runs yet.", 22);
                for (int i = 0; i < ranking.Count; i++) {
                    var row = new Rect(board.x + 20, board.y + 95 + i * 58, bw - 40, 48); Card(row, i == lastRank ? Hex("#E0EDF2") : Hex("#F1EBDD"), false);
                    if (i < 3) Art(new Rect(row.x + 9, row.y + 9, 30, 28), i == 0 ? "crown" : i == 1 ? "crown-silver" : "crown-bronze");
                    Txt(new Rect(row.x + 43, row.y, 45, 48), "#" + (i + 1), 21);
                    Txt(new Rect(row.x + 91, row.y, 140, 48), (int)ranking[i].y + " acorns", 25, Acorn);
                    Txt(new Rect(row.x + 240, row.y, 145, 48), FormatTime(ranking[i].x), 21, BlueInk);
                }
                string rank = lastRank < 0 ? "Outside the Top 5" : ranking.Count == 1 ? "First finish! · Local #1" : "YOUR TEAM · #" + (lastRank + 1);
                Txt(new Rect(board.x + 20, board.yMax - 85, bw - 40, 40), rank, 24, RoleEdge[2]);
                Txt(new Rect(board.x + 20, board.yMax - 42, bw - 40, 26), ranking.Count == 1 ? "Play again to beat your haul." : "Only completed runs appear here.", 16);
            });
            if (Action(new Rect(CenterX(470), 650, 220, 50), "Home", Hex("#EEF1EF"))) EnterHome();
            if (Action(new Rect(CenterX(470) + 250, 650, 220, 50), "Play again")) EnterReady();
        }
        void DrawDesignedFeedback()
        {
            if (State != MammothFlowState.Playing && State != MammothFlowState.Tutorial && State != MammothFlowState.Practice) return;
            if (string.IsNullOrEmpty(designedFeedback)) return;
            float t = Time.unscaledTime - designedFeedbackAt;
            if (t > 1.4f) return;
            bool caught = designedFeedback == "caught", miss = designedFeedback == "miss", clear = designedFeedback == "clear";
            float x = CenterX(390);
            float angle = caught ? Mathf.Sin(t * 28) * 10 * Mathf.Clamp01(1 - t * 2) : 0;
            float bob = caught ? -Mathf.Sin(Mathf.Clamp01(t / .35f) * Mathf.PI) * 12 : 0;
            if (caught) {
                Circle(new Rect(x - 14, 26, 132, 132), Hex("#FFE28A55"));
                for (int i = 0; i < 10; i++) {
                    float a = i * Mathf.PI * .2f + t * .3f;
                    var old = GUI.color; GUI.color = RoleFill[i % 3];
                    GUI.DrawTexture(new Rect(x + 50 + Mathf.Cos(a) * (65 + t * 14), 85 + Mathf.Sin(a) * (65 + t * 14), 5, 10), whiteTex); GUI.color = old;
                }
            }
            Art(new Rect(x, 30 + bob, 110, 110), caught || miss ? "acorn" : clear ? "clear" : "hit", angle, miss ? Hex("#39363E") : Color.white);
            Txt(new Rect(x + 130, 34, 270, 60), caught ? "GOT IT!" : miss ? "MISS" : clear ? "Nice jump!" : "Oops!", 39, caught || clear ? Hex("#FFE28A") : Hex("#55515B"), TextAnchor.MiddleLeft);
            if (!miss) Txt(new Rect(x + 130, 96, 290, 35), caught ? "+1 ACORN" : clear ? "Obstacle cleared" : "Back on your feet…", 24, caught ? Hex("#FFB52E") : TextInk, TextAnchor.MiddleLeft);
        }
    }
}
