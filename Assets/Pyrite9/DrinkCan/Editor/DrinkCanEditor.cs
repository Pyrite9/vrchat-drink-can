// Pyrite9 Drink Can — DrinkCan inspector (UI Toolkit, design 'Assay') on the Kit's KitInspector (0.2.0~, Editor/Kit — stamped
//   from the Kit project, not edited here). The Kit draws the header (glyph, PYRITE9 / Drink Can, version + update check), the
//   about block, LAST BUILD's frame, CHANGELOG and the shared controls (button groups, gauges, checks, folds, warnings); this file
//   fills in the can:
//   about + features (fold) + preview in hand (DcHoldPreview) · 01 basics (menu language, spawn hand) · 02 menu (install place —
//   Kit MenuInstall, one row: a menu asset or an MA Menu Item submenu, and the avatar's menu tree) · 03 can (size, label)
//   · 04 drink (colour, sips) · 05 sound (open / gulp / landing volume gauges) · 06 fine tuning (gauge + value: drag the gauge,
//   double-click resets) · 07 hand pose (muscle gauges, fingers in a fold; the preview's hand follows them) · 08 last build
//   (DcBuildRecord) · 09 changelog (fold — this version's line, read from the README '변경 기록 / Changelog / 更新履歴' section).
//   Fold state in EditorPrefs. Text follows the menu language. Tooltips start with the English name the README uses (Spawn Hand etc.).
//   Style: the Kit's KitInspector.uss, then DrinkCanInspector.uss next to this script (the preview bar) — without them everything
//   still works (Unity's default look). Button groups and value labels refresh in place every 300 ms (rebuilding would drop a gauge drag).
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Pyrite9.DrinkCan.Kit;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace Pyrite9.DrinkCan
{
    [CustomEditor(typeof(DrinkCan))]
    public class DrinkCanEditor : KitInspector
    {
        DrinkCan Can => (DrinkCan)target;

        // ---------------------------------------------------------------- what the Kit asks for
        protected override int Lang => (int)Can.menuLanguage;
        protected override string StyleSheetName => "DrinkCanInspector.uss";
        // a typed number past a gauge's ends stays as typed (as before the Kit — the build clamps where it matters)
        protected override bool ClampTypedDefault => false;
        // the OK state of a build warning: Drink Can's own prefix from before the Kit (Pyrite9DrinkCan.WarnOk.), so folded ones stay folded
        protected override string WarnOkPrefix => "Pyrite9DrinkCan.WarnOk.";

        // rebuild for what changes the layout (the Kit adds the language and the build record); everything else refreshes in place
        protected override string KeyExtra()
        {
            var c = Can;
            return $"{DcHoldPreview.Stale(c)}|{(c.labelTexture != null ? c.labelTexture.GetInstanceID() : 0)}"
                 + $"|{c.metalMaterial != null}{c.labelMaterial != null}{c.liquidMaterial != null}";
        }

        protected override IEnumerable<VisualElement> Sections()
        {
            yield return BasicSection();
            yield return MenuSection();
            yield return CanSection();
            yield return DrinkSection();
            yield return SoundSection();
            yield return TuningSection();
            yield return HandPoseSection();
        }

        // the preview in hand starting, stopping or finishing a build redraws the whole inspector (its bar and the hand pose warning)
        public override VisualElement CreateInspectorGUI()
        {
            var ui = base.CreateInspectorGUI();
            System.Action onChange = () => { if (root.panel != null) Build(); };
            bool subscribed = false;
            void Subscribe() { if (!subscribed) { DcHoldPreview.Changed += onChange; subscribed = true; } }
            Subscribe();
            root.RegisterCallback<AttachToPanelEvent>(_ => { if (subscribed) return; Subscribe(); onChange(); });
            root.RegisterCallback<DetachFromPanelEvent>(_ => { if (subscribed) { DcHoldPreview.Changed -= onChange; subscribed = false; } });
            return ui;
        }

        protected override string Intro() => T(lang, "Drop it into a humanoid avatar — it fits itself to that avatar's hand when you build. Your scene is not changed.",
            "ヒューマノイドのアバターに入れるだけで、ビルド時にそのアバターの手に合わせます。シーンは変わりません。",
            "휴머노이드 아바타에 넣기만 하면 빌드할 때 그 아바타의 손에 맞춰집니다. 씬은 바뀌지 않습니다.");

        protected override string OutsideAvatarNote() => T(lang, "Put the can inside an avatar (under the object with the VRC Avatar Descriptor).",
            "アバターの中（VRC Avatar Descriptor のオブジェクトの下）に入れてください。",
            "아바타 안(VRC Avatar Descriptor가 있는 오브젝트 밑)에 넣어 주세요.");

        protected override KitBuildEntry Record(string avatar) => DcBuildRecord.Get(avatar);

        // can side view (34x34): top ellipse with the tab, body sides, bottom half-ellipse
        protected override void DrawGlyph(MeshGenerationContext mgc)
        {
            var p = mgc.painter2D;
            p.strokeColor = Gold;
            p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            void Ellipse(float cx, float cy, float rx, float ry, float a0, float a1, float w)
            {
                p.lineWidth = w;
                p.BeginPath();
                const int n = 24;
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                    var v = new Vector2(cx + rx * Mathf.Cos(a), cy + ry * Mathf.Sin(a));
                    if (i == 0) p.MoveTo(v); else p.LineTo(v);
                }
                p.Stroke();
            }
            Ellipse(17f, 7f, 9f, 3f, 0f, 360f, 1.5f);      // lid rim
            Ellipse(17f, 27f, 9f, 3f, 0f, 180f, 1.5f);     // bottom (front half)
            p.lineWidth = 1.5f;
            p.BeginPath(); p.MoveTo(new Vector2(8f, 7f)); p.LineTo(new Vector2(8f, 27f)); p.Stroke();
            p.BeginPath(); p.MoveTo(new Vector2(26f, 7f)); p.LineTo(new Vector2(26f, 27f)); p.Stroke();
            p.lineWidth = 1.2f;
            p.BeginPath(); p.MoveTo(new Vector2(14f, 7f)); p.LineTo(new Vector2(20.5f, 7f)); p.Stroke();   // tab
            p.lineWidth = 0.8f;
            Ellipse(17f, 13f, 9f, 2f, 0f, 180f, 0.8f);     // label band
        }

        // ---------------------------------------------------------------- about + features
        // short inspector text (the README 'Features' section is longer). Change both together.
        protected override string[][] Features => FeatureList;
        static readonly string[][] FeatureList =
        {
            new[] { "Take out, open and drink — menu buttons on desktop; in VR open the tab with your other index finger and drink by raising the can to your mouth",
                    "取り出す・開ける・飲む — デスクトップはメニューのボタン、VR は反対の手の人差し指でプルタブを起こし、缶を口に当てて飲む",
                    "꺼내기·따기·마시기 — 데스크톱은 메뉴 버튼, VR은 반대 손 검지로 따개를 올려 따고 캔을 입에 대서 마심" },
            new[] { "The drink stays level as you tilt the can and goes down with each sip",
                    "缶を傾けても飲み物は水平のまま、一口ごとに減る",
                    "캔을 기울여도 음료는 수평, 한 모금마다 줄어듦" },
            new[] { "Beer head (foam dome when opened) or fizz, with your own foam colour",
                    "ビールの泡（開けると泡のドーム）または炭酸、泡の色も自由に",
                    "맥주 거품(딸 때 거품 돔) 또는 탄산, 거품 색도 마음대로" },
            new[] { "Swing an empty can to throw it — it rolls on the floor (or turn Take out off)",
                    "空き缶は振って投げる — 床を転がる（「取り出す」をオフでも）",
                    "빈 캔은 휘둘러 던짐 — 바닥을 구름(꺼내기를 꺼도 됨)" },
            new[] { "Switch hands from the menu while playing",
                    "プレイ中にメニューで持ち替え",
                    "실행 중 메뉴로 손 바꾸기" },
            new[] { "Your own size (four presets or any height and diameter), label image and drink colour",
                    "大きさ（プリセット 4 種または高さ・直径を自由に）・ラベル画像・飲み物の色を自由に",
                    "크기(프리셋 4종 또는 높이·지름 마음대로)·라벨 이미지·음료 색을 마음대로" },
            new[] { "Fits the avatar's hand at build time — the fingers close round the can",
                    "ビルド時にアバターの手に合わせる — 指が缶を握る",
                    "빌드 때 아바타 손에 맞춤 — 손가락이 캔을 감쌈" },
            new[] { "Aluminium that reflects the world around it (lilToon, reflection probes)",
                    "周りのワールドを映すアルミ（lilToon・リフレクションプローブ）",
                    "주변 월드를 비추는 알루미늄(lilToon·반사 프로브)" },
            new[] { "Seen by everyone — 12 synced bits",
                    "みんなに見える — 同期 12 bit",
                    "모두에게 보임 — 동기화 12 bit" },
        };

        // the Kit's about block (intro + features fold), then the preview bar — before the first divider, as before the Kit
        protected override VisualElement AboutSection()
        {
            var box = new VisualElement();
            box.Add(base.AboutSection());
            box.Add(PreviewBar());
            return box;
        }

        // ---------------------------------------------------------------- preview in hand
        VisualElement PreviewBar()
        {
            var can = Can;
            var desc = can.GetComponentInParent<VRCAvatarDescriptor>(true);
            bool on = desc != null && DcHoldPreview.IsActiveFor(desc.gameObject);
            bool stale = DcHoldPreview.Stale(can);
            var bar = new VisualElement(); bar.AddToClassList("dc-preview");
            var row = new VisualElement(); row.AddToClassList("dc-preview__row");
            string label = DcHoldPreview.Busy ? T(lang, "Building…", "作成中…", "만드는 중…")
                : on ? T(lang, "Preview in hand — on", "手に持った姿のプレビュー — オン", "손에 든 모습 미리보기 — 켜짐")
                : T(lang, "Preview in hand", "手に持った姿をプレビュー", "손에 든 모습 미리보기");
            var btn = new Button(() =>
            {
                if (on) DcHoldPreview.Stop();
                else DcHoldPreview.Start(can);
            }) { text = label };
            btn.AddToClassList("dc-preview__toggle");
            if (on) btn.AddToClassList("dc-preview__toggle--on");
            btn.SetEnabled(desc != null && !DcHoldPreview.Busy && !EditorApplication.isPlaying);
            row.Add(btn);
            if (on && stale)
            {
                var re = new Button(() => DcHoldPreview.Start(can)) { text = T(lang, "Refresh", "更新", "새로 고침") };
                re.AddToClassList("dc-button"); re.AddToClassList("dc-preview__refresh");
                row.Add(re);
            }
            bar.Add(row);
            string note = desc == null ? T(lang, "Available when the can is inside an avatar.", "アバターの中にあるときに使えます。", "아바타 안에 있을 때 쓸 수 있습니다.")
                : DcHoldPreview.LastError != null ? DcHoldPreview.LastError
                : on && stale ? T(lang, "Settings changed — refresh to see them.", "設定が変わりました。更新すると反映されます。", "설정이 바뀌었습니다. 새로 고침하면 반영됩니다.")
                : on ? T(lang, "A built copy holding the can in the spawn hand. Scene view only, never saved. The avatar is hidden in the Scene view until you turn this off.",
                         "ビルドしたコピーが出す手で缶を持った姿です。Scene ビューのみ・保存されません。オフにするまでアバターは Scene ビューで隠れます。",
                         "빌드한 사본이 꺼내는 손에 캔을 든 모습입니다. Scene 뷰에서만 보이고 저장되지 않습니다. 끌 때까지 아바타는 Scene 뷰에서 숨겨집니다.")
                : T(lang, "Builds a copy with your current settings and puts the can in its hand (takes a few seconds).",
                      "今の設定でコピーをビルドして、缶を手に持たせます（数秒かかります）。",
                      "지금 설정으로 사본을 빌드해 손에 캔을 쥐여 봅니다(몇 초 걸립니다).");
            var n = Label(note, "dc-note"); n.AddToClassList("dc-preview__note");
            if (DcHoldPreview.LastError != null) n.AddToClassList("dc-fact__value--warn");
            else if (on && stale) n.AddToClassList("dc-fact__value--gold");
            bar.Add(n);
            return bar;
        }

        // ---------------------------------------------------------------- 01 basics
        VisualElement BasicSection()
        {
            var sec = Section(Num(), T(lang, "BASICS", "基本", "기본"), null);
            var grid = new VisualElement(); grid.AddToClassList("dc-rows");
            sec.Add(grid);
            grid.Add(Row(T(lang, "Menu language", "メニュー言語", "메뉴 언어"),
                "Menu Language — " + T(lang, "Expression Menu labels, applied at build.", "Expression Menu の表示。ビルド時に反映。", "Expression Menu 표시. 빌드 때 적용."),
                Seg("menuLanguage", new[] { 0, 1, 2 }, new[] { "EN", "日本語", "한국어" })));
            grid.Add(Row(T(lang, "Spawn hand", "出す手", "꺼내는 손"),
                "Spawn Hand — " + T(lang, "The hand the can appears in when you take it out. 'Switch hand' in the menu changes it while playing.",
                    "取り出したとき最初に持つ手。メニューの「持ち替え」でプレイ中も変えられます。",
                    "캔을 꺼낼 때 처음 쥐어지는 손. 메뉴 '손 바꾸기'로 실행 중에도 바꿀 수 있습니다."),
                Seg("hand", new[] { (int)DrinkCanHand.Right, (int)DrinkCanHand.Left },
                    new[] { T(lang, "Right hand", "右手", "오른손"), T(lang, "Left hand", "左手", "왼손") })));
            sec.Add(Label(T(lang, "A hand switched from the menu goes back to this one when the avatar is reloaded.",
                "メニューで持ち替えた手は、アバターを読み込み直すとこの手に戻ります。",
                "메뉴로 바꾼 손은 다음에 아바타를 불러올 때 이 값으로 돌아갑니다."), "dc-note"));
            sec.Add(Label(T(lang, "In VR you open the tab with the other hand's index finger.",
                "VR では反対の手の人差し指でプルタブを起こします。",
                "VR에서 따기는 반대 손 검지로 따개를 건드립니다."), "dc-note"));
            var grip = new VisualElement(); grip.AddToClassList("dc-rows"); grip.style.marginTop = 8;
            grip.Add(Row(T(lang, "Hand pose", "手の形", "쥐는 손 모양"),
                "Grip Hand Pose — " + T(lang, "While holding, that hand's fingers close round the can (fitted to the avatar at build). Finger tracking and gestures of that hand pause while holding.",
                    "持っている間、その手の指が缶を握ります（ビルド時にアバターに合わせる）。持っている間はその手の指トラッキング・ジェスチャーが止まります。",
                    "들고 있는 동안 그 손가락이 캔을 감쌉니다(빌드 때 아바타에 맞춤). 들고 있는 동안 그 손의 손가락 추적·제스처는 멈춥니다."),
                Check("gripHandPose", T(lang, "Close the fingers round the can", "指で缶を握る", "손가락으로 캔을 감싸기"))));
            sec.Add(grip);
            return sec;
        }

        // ---------------------------------------------------------------- 02 menu (install place, Kit MenuInstall)
        // one 'Install to' row (a menu asset, or the MA Menu Item picked in the tree), the avatar's Expression Menu as a tree (click a
        // menu to put the 'Drink Can' submenu there) and a warning saying what the build would do. Both empty = the root (as before).
        // installTo is a ScriptableObject field (the runtime assembly has no SDK3A reference): the asset field is held to
        // Expression Menus here, so the picker and a drop only take those
        static readonly string[] MenuWhat = { "the 'Drink Can' submenu", "「ドリンク缶」サブメニュー", "'음료 캔' 하위 메뉴" };

        VisualElement MenuSection()
        {
            var sec = MenuInstallSection("installTo", "installToObject", MenuWhat, oneRow: true);
            var assetField = sec.Query<ObjectField>().ToList().FirstOrDefault(f => f.bindingPath == "installTo");
            void HoldType()
            {
                if (assetField != null && assetField.objectType != typeof(VRCExpressionsMenu)) assetField.objectType = typeof(VRCExpressionsMenu);
            }
            HoldType();
            live.Add(HoldType);   // binding sets the field's type from the property (ScriptableObject) — put it back
            sec.Add(Note(T(lang, "Empty: the root of the Expression Menu. Click a menu in the tree to put the 'Drink Can' submenu there.",
                "空ならExpression Menu のルート。ツリーのメニューをクリックすると「ドリンク缶」サブメニューをそこに入れます。",
                "비우면 Expression Menu 루트. 트리에서 메뉴를 누르면 '음료 캔' 하위 메뉴가 거기 들어갑니다.")));
            return sec;
        }

        // ---------------------------------------------------------------- 03 can
        VisualElement CanSection()
        {
            var sec = Section(Num(), T(lang, "CAN", "缶", "캔"), "mm");
            var grid = new VisualElement(); grid.AddToClassList("dc-rows");
            sec.Add(grid);
            grid.Add(Stack(Row(T(lang, "Size", "サイズ", "크기"),
                "Size Preset — " + T(lang, "Fills height and diameter. Changing them by hand switches to Custom.", "高さ・直径を埋めます。手で変えると「カスタム」に。", "높이·지름을 채웁니다. 직접 바꾸면 '직접'으로."),
                Seg("sizePreset",
                    new[] { (int)DrinkCanSizePreset.Can350, (int)DrinkCanSizePreset.Can500, (int)DrinkCanSizePreset.Slim250, (int)DrinkCanSizePreset.Coffee190, (int)DrinkCanSizePreset.Custom },
                    new[] { "350", "500", T(lang, "250 slim", "250 スリム", "250 슬림"), T(lang, "190 coffee", "190 コーヒー", "190 커피"), T(lang, "Custom", "カスタム", "직접") }, true))));
            grid.Add(GaugeRow("heightMm", T(lang, "Height", "高さ", "높이"),
                "Height — " + T(lang, "mm. Double-click: the preset's value.", "mm。ダブルクリックでプリセットの値。", "mm. 두 번 누르면 프리셋 값."),
                DrinkCanShape.MinHeightMm, DrinkCanShape.MaxHeightMm, float.NaN, () => PresetShape().heightMm, 0.5f, "0.0"));
            grid.Add(GaugeRow("diameterMm", T(lang, "Diameter", "直径", "지름"),
                "Diameter — " + T(lang, "mm. Double-click: the preset's value.", "mm。ダブルクリックでプリセットの値。", "mm. 두 번 누르면 프리셋 값."),
                DrinkCanShape.MinDiameterMm, DrinkCanShape.MaxDiameterMm, float.NaN, () => PresetShape().diameterMm, 0.5f, "0.0"));

            // label texture + open the template
            var lrow = new VisualElement(); lrow.AddToClassList("dc-field-row");
            var obj = ObjectField("labelTexture", typeof(Texture2D));
            lrow.Add(obj);
            var tb = new Button(() => { var tpl = TemplatePath(); if (tpl != null) EditorUtility.OpenWithDefaultApp(tpl); })
                { text = T(lang, "Open template", "テンプレートを開く", "템플릿 열기") };
            tb.AddToClassList("dc-button");
            tb.SetEnabled(TemplatePath() != null);
            lrow.Add(tb);
            var gb = new Button(() => { var g = LabelGuidePath(); if (g != null) EditorUtility.OpenWithDefaultApp(g); })
                { text = T(lang, "Label guide", "ラベルの作り方", "라벨 가이드") };
            gb.AddToClassList("dc-button");
            gb.SetEnabled(LabelGuidePath() != null);
            lrow.Add(gb);
            grid.Add(Row(T(lang, "Label", "ラベル", "라벨"),
                "Label Texture — " + T(lang, "Wraps around the straight body. Empty: plain aluminium. The template (for the chosen size) shows the safe area and the seam; drawn at its aspect, Stretch does not distort.",
                    "まっすぐな胴に巻きます。空ならアルミのまま。テンプレート（選んだ大きさ用）に安全範囲と継ぎ目があります。その縦横比で描けば引き伸ばしでもゆがみません。",
                    "곧은 몸통에 감깁니다. 비우면 알루미늄 그대로. 템플릿(고른 크기용)에 안전 영역과 이음매가 있고, 그 비율로 그리면 늘림에서도 찌그러지지 않습니다."), lrow));
            grid.Add(Row(T(lang, "Label fit", "ラベルの合わせ方", "라벨 맞춤"),
                "Label Fit — " + T(lang, "Stretch fills the body; Keep aspect leaves bands; Repeat tiles the image around the can.",
                    "引き伸ばし＝胴いっぱい、比率維持＝余白が出る、繰り返し＝周りに並べる。",
                    "늘림 = 몸통 가득, 비율 유지 = 여백이 생김, 반복 = 둘레에 이어 붙임."),
                Seg("labelFit", new[] { (int)DrinkCanLabelFit.Stretch, (int)DrinkCanLabelFit.KeepAspect, (int)DrinkCanLabelFit.Repeat },
                    new[] { T(lang, "Stretch", "引き伸ばし", "늘림"), T(lang, "Keep aspect", "比率維持", "비율 유지"), T(lang, "Repeat", "繰り返し", "반복") })));

            // aspect note: body (circumference : straight height) vs. the label image
            var aspect = Label("", "dc-note");
            void ShowAspect()
            {
                var c = Can;
                if (c.labelTexture == null || c.labelFit != DrinkCanLabelFit.Stretch) { aspect.style.display = DisplayStyle.None; return; }
                var d = DrinkCanMeshBuilder.GetDims(c.Shape);
                float body = 2f * Mathf.PI * d.R / Mathf.Max(1f, d.bodyY1 - d.bodyY0);
                float img = c.LabelAspect;
                float diff = Mathf.Abs(img / body - 1f);
                if (diff < 0.05f) { aspect.style.display = DisplayStyle.None; return; }
                aspect.style.display = DisplayStyle.Flex;
                string much = diff < 0.2f ? T(lang, "a little", "少し", "조금") : T(lang, "noticeably", "かなり", "꽤");
                aspect.text = T(lang, $"This body is {body:0.00}:1, the label is {img:0.00}:1 — Stretch distorts it {much}.",
                    $"この大きさの胴は {body:0.00}:1、ラベルは {img:0.00}:1 — 引き伸ばしで{much}ゆがみます。",
                    $"이 크기 몸통은 {body:0.00}:1, 라벨은 {img:0.00}:1 — 늘림은 {much} 늘어납니다.");
            }
            ShowAspect();
            live.Add(ShowAspect);
            sec.Add(aspect);
            return sec;
        }

        DrinkCanShape PresetShape()
        {
            if (DrinkCanShape.TryGetPreset(Can.sizePreset, out var p)) return p;
            DrinkCanShape.TryGetPreset(DrinkCanSizePreset.Can350, out p);
            return p;
        }

        // ---------------------------------------------------------------- 04 drink
        VisualElement DrinkSection()
        {
            var sec = Section(Num(), T(lang, "DRINK", "飲み物", "음료"), null);
            var grid = new VisualElement(); grid.AddToClassList("dc-rows");
            sec.Add(grid);
            var color = ColorField("liquidColor");
            grid.Add(Row(T(lang, "Drink colour", "飲み物の色", "액체 색"),
                "Liquid Color — " + T(lang, "Seen through the opening.", "飲み口から見える色。", "마시는 입구로 보이는 색."), color));

            grid.Add(Row(T(lang, "Sips", "飲む回数", "모금 수"),
                "Sips — " + T(lang, "Sips until the can is empty (3–10).", "空になるまでの回数（3〜10）。", "빌 때까지 모금 수(3~10)."), Stepper("sips", 3, 10)));

            grid.Add(Row(T(lang, "Foam", "泡", "거품"),
                "Foam — " + T(lang, "Beer head: a foam layer on the drink and foam welling up when opened. Fizz: droplets when opened (cola, cider). None: no foam.",
                    "ビールの泡：飲み物の上の泡の層と、開けたときにあふれる泡。炭酸：開けたときに飛ぶしぶき（コーラ・サイダー）。なし：泡なし。",
                    "맥주 거품: 액체 위 거품층 + 딸 때 넘치는 거품. 탄산: 딸 때 튀는 방울(콜라·사이다). 없음: 거품 없음."),
                Seg("foam", new[] { (int)DrinkCanFoam.None, (int)DrinkCanFoam.Bubbles, (int)DrinkCanFoam.Head },
                    new[] { T(lang, "None", "なし", "없음"), T(lang, "Fizz", "炭酸", "탄산"), T(lang, "Beer head", "ビールの泡", "맥주 거품") })));
            var foamColor = ColorField("foamColor");
            var foamRow = Row(T(lang, "Foam colour", "泡の色", "거품 색"),
                "Foam Color — " + T(lang, "The foam layer and the foam / droplets when opened.", "泡の層と、開けたときの泡・しぶきの色。", "거품층과 딸 때 거품·방울의 색."), foamColor);
            grid.Add(foamRow);
            void ShowFoam() => foamRow.style.display = Can.foam == DrinkCanFoam.None ? DisplayStyle.None : DisplayStyle.Flex;
            ShowFoam();
            live.Add(ShowFoam);
            return sec;
        }

        // ---------------------------------------------------------------- 05 sound
        VisualElement SoundSection()
        {
            var sec = Section(Num(), T(lang, "SOUND", "サウンド", "소리"), null);
            var grid = new VisualElement(); grid.AddToClassList("dc-rows");
            sec.Add(grid);
            grid.Add(GaugeRow("openVolume", T(lang, "Opening", "開ける音", "따는 소리"),
                "Open Volume — " + T(lang, "The tab and the pop when opened. Everyone nearby hears it.", "プルタブを起こして開ける音。周りの人にも聞こえます。", "따개를 올려 따는 소리. 주변 사람에게도 들립니다."),
                0f, 1f, float.NaN, () => 1f, 0.05f, "0.00"));
            grid.Add(GaugeRow("sipVolume", T(lang, "Gulp", "飲む音", "꿀꺽 소리"),
                "Sip Volume — " + T(lang, "The gulp on each sip. Only you hear it.", "一口ごとの飲む音。自分にだけ聞こえます。", "한 모금마다 나는 소리. 나에게만 들립니다."),
                0f, 1f, float.NaN, () => 0.5f, 0.05f, "0.00"));
            grid.Add(GaugeRow("dropVolume", T(lang, "Landing", "着地音", "착지 소리"),
                "Drop Volume — " + T(lang, "A tossed can hitting the floor. Everyone nearby hears it.", "投げた缶が床に落ちる音。周りの人にも聞こえます。", "던진 캔이 바닥에 떨어지는 소리. 주변 사람에게도 들립니다."),
                0f, 1f, float.NaN, () => 1f, 0.05f, "0.00"));
            sec.Add(Label(T(lang, "1 = the loudest VRChat lets an avatar play, 0 = off. Full volume up to 2 m, silent beyond 5 m. Double-click a gauge to reset it.",
                "1 = VRChat のアバターで出せる最大、0 = 鳴らさない。2 m まではそのまま、5 m より先は聞こえません。ゲージをダブルクリックで元に戻ります。",
                "1 = VRChat 아바타가 낼 수 있는 최대, 0 = 끔. 2 m까지는 그대로, 5 m 밖에서는 안 들립니다. 게이지를 더블클릭하면 기본값으로."), "dc-note"));
            return sec;
        }

        // ---------------------------------------------------------------- 06 fine tuning
        VisualElement TuningSection()
        {
            var sec = Section(Num(), T(lang, "FINE TUNING", "微調整", "미세 조정"), "m");
            var grid = new VisualElement(); grid.AddToClassList("dc-rows");
            sec.Add(grid);
            grid.Add(GaugeRow("sizeScale", T(lang, "Size scale", "大きさの倍率", "크기 배율"),
                "Size Scale — " + T(lang, "Can size relative to the hand. 1 = a real can in a real-sized hand.", "手に対する缶の大きさ。1 = 実物の手に実物の缶。", "손에 대한 캔 크기. 1 = 실제 손에 실제 캔."),
                0.5f, 2f, 1f, () => 1f, 0.01f, "0.00"));
            grid.Add(GaugeRow("gripOffset.x", T(lang, "Off the palm", "手のひらから外へ", "손바닥 바깥"),
                "Grip Offset X — " + T(lang, "+ moves the can away from the palm", "+ で手のひらから離す", "+는 손바닥에서 멀리"),
                -0.05f, 0.05f, 0f, () => 0f, 0.001f, "+0.000;-0.000;0.000"));
            grid.Add(GaugeRow("gripOffset.y", T(lang, "Toward fingertips", "指先の方へ", "손끝 쪽"),
                "Grip Offset Y — " + T(lang, "+ toward the fingertips", "+ で指先の方へ", "+는 손끝 쪽으로"),
                -0.05f, 0.05f, 0f, () => 0f, 0.001f, "+0.000;-0.000;0.000"));
            grid.Add(GaugeRow("gripOffset.z", T(lang, "Toward thumb", "親指の方へ", "엄지 쪽"),
                "Grip Offset Z — " + T(lang, "+ toward the thumb (the can's top)", "+ で親指（缶の上）の方へ", "+는 엄지(캔 위) 쪽으로"),
                -0.05f, 0.05f, 0f, () => 0f, 0.001f, "+0.000;-0.000;0.000"));
            grid.Add(GaugeRow("gripTwist", T(lang, "Twist", "回転", "돌림"),
                "Grip Twist — " + T(lang, "Turns the can around its own axis (degrees).", "缶を軸のまわりに回す（度）。", "캔을 축 둘레로 돌림(도)."),
                -180f, 180f, 0f, () => 0f, 1f, "+0;-0;0"));
            grid.Add(GaugeRow("gripTilt.x", T(lang, "Tilt to fingertips", "指先へ傾ける", "손끝 쪽 기울임"),
                "Grip Tilt X — " + T(lang, "+ leans the can's top toward the fingertips, - toward the wrist (degrees, about its middle).",
                    "+ で缶の上を指先へ、- で手首へ傾ける（度、缶の中ほどを軸に）。", "+는 캔 위쪽을 손끝 쪽, -는 손목 쪽으로 기울임(도, 캔 가운데 기준)."),
                -45f, 45f, 0f, () => 0f, 1f, "+0;-0;0"));
            grid.Add(GaugeRow("gripTilt.y", T(lang, "Tilt off the palm", "手のひらから傾ける", "손바닥 바깥 기울임"),
                "Grip Tilt Y — " + T(lang, "+ leans the can's top away from the palm, - into it (degrees, about its middle).",
                    "+ で缶の上を手のひらから離し、- で寄せる（度、缶の中ほどを軸に）。", "+는 캔 위쪽을 손바닥에서 멀리, -는 손바닥 쪽으로 기울임(도, 캔 가운데 기준)."),
                -45f, 45f, 0f, () => 0f, 1f, "+0;-0;0"));
            sec.Add(Label(T(lang, "Offsets are in hand space, so they mirror for the other hand.",
                "手の向きが基準なので、反対の手では左右対称になります。",
                "손 기준이라 반대 손에는 좌우 대칭으로 적용됩니다."), "dc-note"));
            return sec;
        }

        // ---------------------------------------------------------------- 07 hand pose
        // the holding hand as humanoid muscles (DrinkCan.pose*). The preview in hand re-poses at once; the can's seat is
        // refitted on Refresh / build. An avatar it does not fit gets no pose at build (warning under Last build)
        VisualElement HandPoseSection()
        {
            var sec = Section(Num(), T(lang, "HAND POSE", "手の形", "쥐는 손 모양"), null);
            var modeRow = new VisualElement(); modeRow.AddToClassList("dc-rows");
            modeRow.Add(Row(T(lang, "Fit", "合わせ方", "맞춤"),
                "Hand Pose Mode — " + T(lang, "Auto fits the hand and the can's seat to this avatar at build. Manual uses the sliders below.",
                    "自動はビルド時にこのアバターの手に合わせて手の形と缶の位置を決めます。手動は下のスライダーを使います。",
                    "자동은 빌드 때 이 아바타 손에 맞춰 손 모양과 캔 자리를 찾습니다. 수동은 아래 슬라이더 값을 씁니다."),
                Seg("handPoseMode", new[] { (int)DrinkCanHandPoseMode.Auto, (int)DrinkCanHandPoseMode.Manual },
                    new[] { T(lang, "Auto", "自動", "자동"), T(lang, "Manual", "手動", "수동") })));
            sec.Add(modeRow);
            var modeNote = Label("", "dc-note");
            sec.Add(modeNote);
            void ShowMode()
            {
                bool a = Can.handPoseMode == DrinkCanHandPoseMode.Auto;
                modeNote.text = a
                    ? T(lang, "Auto: each finger is curled until it lies on the can, the thumb is laid round it, the can goes where the hand closes best. Takes a few seconds per build (up to ~20 on detailed hands). If no grip is found, the Manual pose is used. Moving a slider switches to Manual, starting from what Auto found (Refresh the preview first).",
                        "自動: 指を一本ずつ缶に沿うまで曲げ、親指を缶にまわし、手が一番よく閉じる位置に缶を置きます。ビルドごとに数秒（細かい手で最大20秒ほど）。握れる形が見つからないときは手動の形を使います。スライダーを動かすと手動になり、自動の結果から始まります（先にプレビューを更新）。",
                        "자동: 손가락을 하나씩 캔에 닿을 때까지 굽히고, 엄지를 캔에 두르고, 손이 가장 잘 감기는 자리에 캔을 놓습니다. 빌드마다 몇 초(세밀한 손은 최대 20초 정도). 쥐는 모양을 못 찾으면 수동 모양을 씁니다. 슬라이더를 움직이면 수동으로 바뀌고, 자동 결과에서 시작합니다(먼저 미리보기 새로 고침).")
                    : T(lang, "Manual: −1 = fully curled, 0 = rest, +1 = bent back. When the build says the pose does not fit, adjust here with the preview on.",
                        "手動: −1 = 曲げきる、0 = 基本、+1 = 反らす。ビルドで「合わない」と出たら、プレビューを見ながらここで直してください。",
                        "수동: −1 = 다 굽힘, 0 = 기본, +1 = 젖힘. 빌드에서 '맞지 않음'이 뜨면 미리보기를 켜고 여기서 조절하세요.");
            }
            ShowMode();
            live.Add(ShowMode);

            // a rig with its own hand (DrinkCanGripFit.Profile, Lapwing): its pose is the default here, and an untouched can
            // gets it written in so the sliders show what the build uses
            var desc = Can.GetComponentInParent<VRCAvatarDescriptor>(true);
            var prof = DrinkCanGripFit.ProfileFor(desc != null ? desc.GetComponent<Animator>() : null);
            Vector4 dIndex = prof?.index ?? DrinkCan.DefaultPoseIndex, dMiddle = prof?.middle ?? DrinkCan.DefaultPoseMiddle, dRing = prof?.ring ?? DrinkCan.DefaultPoseRing,
                dLittle = prof?.little ?? DrinkCan.DefaultPoseLittle, dThumb = prof?.thumb ?? DrinkCan.DefaultPoseThumb;
            bool poseByUs = false;   // SetPose / import: not the user moving a slider
            void SetPose(string undo)
            {
                poseByUs = true;
                Undo.RecordObject(Can, undo);
                Can.poseIndex = dIndex; Can.poseMiddle = dMiddle; Can.poseRing = dRing; Can.poseLittle = dLittle; Can.poseThumb = dThumb;
                PrefabUtility.RecordPrefabInstancePropertyModifications(Can);
                EditorUtility.SetDirty(Can);
                serializedObject.Update();
            }
            if (prof != null && Can.handPoseMode == DrinkCanHandPoseMode.Manual)
            {
                if (DrinkCanGripFit.IsDefaultPose(Can)) SetPose("Apply " + prof.name + " hand pose");
                sec.Add(Label(T(lang, $"{prof.name} hand recognised — its own pose and can position are used (the default below is the {prof.name} pose).",
                    $"{prof.name} の手を認識しました — 専用の手の形と缶の位置を使います（下の初期値は {prof.name} 用）。",
                    $"{prof.name} 손을 알아봤습니다 — 전용 손 모양과 캔 자리를 씁니다(아래 기본값은 {prof.name}용)."), "dc-note"));
            }

            // with the preview on: does the pose fit this avatar? (the build turns it off when the can cannot sit against the palm)
            if (desc != null && DcHoldPreview.IsActiveFor(desc.gameObject) && Can.gripHandPose && !DcHoldPreview.HandFits)
                sec.Add(Warn(T(lang, "This pose does not fit this avatar — the build leaves the hand to the controller. Adjust it (the preview shows it), then Refresh to check.",
                    "この形はこのアバターに合いません — ビルドでは手はコントローラーのままになります。調整して（プレビューに出ます）、更新で確認してください。",
                    "이 모양은 이 아바타에 맞지 않습니다 — 빌드에서는 손이 컨트롤러 그대로입니다. 조절한 뒤(미리보기에 보임) 새로 고침으로 확인하세요."),
                    desc.gameObject.name + "/PreviewPoseNotFit"));

            var thumb = new VisualElement(); thumb.AddToClassList("dc-rows");
            sec.Add(thumb);
            string tipT = T(lang, "Humanoid muscle. Double-click: default.", "ヒューマノイドの筋肉値。ダブルクリックで初期値。", "휴머노이드 근육 값. 두 번 누르면 기본값.");
            thumb.Add(GaugeRow("poseThumb.x", T(lang, "Thumb spread", "親指の開き", "엄지 벌림"),
                "Thumb Spread — " + tipT + T(lang, " Below −1 goes past the avatar's limit.", " −1 より下はアバターの限界の外。", " −1 아래는 아바타 한계 밖."),
                -3f, 1f, 0f, () => dThumb.x, 0.01f, "0.00"));
            thumb.Add(GaugeRow("poseThumb.y", T(lang, "Thumb root", "親指 付け根", "엄지 뿌리"), "Thumb 1 — " + tipT, -1f, 1f, 0f, () => dThumb.y, 0.01f, "0.00"));
            thumb.Add(GaugeRow("poseThumb.z", T(lang, "Thumb middle", "親指 中", "엄지 가운데"), "Thumb 2 — " + tipT, -1f, 1f, 0f, () => dThumb.z, 0.01f, "0.00"));
            thumb.Add(GaugeRow("poseThumb.w", T(lang, "Thumb tip", "親指 先", "엄지 끝"), "Thumb 3 — " + tipT, -1f, 1f, 0f, () => dThumb.w, 0.01f, "0.00"));

            var fingers = new VisualElement(); fingers.AddToClassList("dc-rows");
            var names = new[] { ("poseIndex", T(lang, "Index", "人差し指", "검지"), dIndex), ("poseMiddle", T(lang, "Middle", "中指", "중지"), dMiddle),
                                ("poseRing", T(lang, "Ring", "薬指", "약지"), dRing), ("poseLittle", T(lang, "Little", "小指", "새끼"), dLittle) };
            var parts = new[] { ("x", T(lang, "root", "付け根", "뿌리")), ("y", T(lang, "middle", "中", "가운데")), ("z", T(lang, "tip", "先", "끝")), ("w", T(lang, "spread", "開き", "벌림")) };
            foreach (var (path, name, def) in names)
                foreach (var (c, part) in parts)
                {
                    float dv = c == "x" ? def.x : c == "y" ? def.y : c == "z" ? def.z : def.w;
                    fingers.Add(GaugeRow(path + "." + c, name + " " + part, name + " " + part + " — " + tipT, -1f, 1f, 0f, () => dv, 0.01f, "0.00"));
                }
            sec.Add(Fold("Pyrite9DrinkCan.FoldFingers", false, T(lang, "FINGERS", "指", "손가락"), fingers));

            var buttons = new VisualElement(); buttons.AddToClassList("dc-buttons");
            var reset = new Button(() => SetPose("Reset hand pose")) { text = T(lang, "Default pose", "初期の形に戻す", "기본 모양으로") };
            reset.AddToClassList("dc-button");
            buttons.Add(reset);
            string fileTip = T(lang, "A .json file with the hand pose and the can's offsets / twist / tilt — keep it, share it, or load it into another avatar's can.",
                "手の形と缶の位置・回転・傾きを .json ファイルに — 保存・共有したり、別のアバターの缶に読み込めます。",
                "손 모양과 캔 위치·돌림·기울임을 담은 .json 파일 — 보관·공유하거나 다른 아바타의 캔에 불러올 수 있습니다.");
            var export = new Button(ExportPose) { text = T(lang, "Export…", "書き出し…", "내보내기…"), tooltip = fileTip };
            export.AddToClassList("dc-button");
            buttons.Add(export);
            var import = new Button(ImportPose) { text = T(lang, "Import…", "読み込み…", "불러오기…"), tooltip = fileTip };
            import.AddToClassList("dc-button");
            buttons.Add(import);
            sec.Add(buttons);

            // the preview's hand follows the sliders; a slider moved in Auto switches to Manual, the other values taken from what
            // Auto built (the preview's last build) so the hand does not jump
            string last = null;
            Vector4[] lastPose = null;
            void Follow()
            {
                var c = Can;
                var cur = new[] { c.poseIndex, c.poseMiddle, c.poseRing, c.poseLittle, c.poseThumb };
                if (lastPose != null && !poseByUs && c.handPoseMode == DrinkCanHandPoseMode.Auto && !cur.SequenceEqual(lastPose))
                {
                    Undo.RecordObject(c, "Hand pose: Manual");
                    if (desc != null && DcHoldPreview.IsActiveFor(desc.gameObject) && DcHoldPreview.BuiltPose(out var auto))
                        for (int i = 0; i < 5; i++)
                            for (int k = 0; k < 4; k++)
                                if (Mathf.Approximately(cur[i][k], lastPose[i][k])) cur[i][k] = auto[i][k];
                    c.poseIndex = cur[0]; c.poseMiddle = cur[1]; c.poseRing = cur[2]; c.poseLittle = cur[3]; c.poseThumb = cur[4];
                    c.handPoseMode = DrinkCanHandPoseMode.Manual;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(c);
                    EditorUtility.SetDirty(c);
                    serializedObject.Update();
                }
                poseByUs = false;
                lastPose = cur;
                string now = $"{c.handPoseMode}{c.poseIndex}{c.poseMiddle}{c.poseRing}{c.poseLittle}{c.poseThumb}{c.gripHandPose}{c.gripOffset.ToString("F4")}{c.gripTwist:F2}{c.gripTilt.ToString("F2")}";   // F4: Vector3's own ToString rounds to 0.01 (offsets step 0.001)
                if (now == last) return;
                last = now;
                DcHoldPreview.ApplyHandPose(c);
            }
            live.Add(Follow);
            return sec;
        }

        // hand pose file: the 20 muscles + the can's offset / twist as JSON — numbers only, nothing from the avatar — so a pose
        // shaped on one avatar (Lapwing, whose thumb needs its own values) can be kept, shared and loaded into another can
        [System.Serializable]
        class PoseFile
        {
            public string format;     // PoseFormat; anything else is not ours
            public string version;    // DrinkCan version that wrote it
            public string avatar;     // where it was shaped (shown on load)
            public Vector4 index, middle, ring, little, thumb;
            public Vector3 canOffset;
            public float canTwist;
            public Vector2 canTilt;   // absent in files from before the tilt: 0
        }
        const string PoseFormat = "pyrite9.drinkcan.handpose/1";
        const string PoseDirPref = "Pyrite9DrinkCan.PoseFileDir";

        void ExportPose()
        {
            var c = Can;
            var desc = c.GetComponentInParent<VRCAvatarDescriptor>(true);
            string avatar = desc != null ? desc.gameObject.name : c.gameObject.name;
            string path = EditorUtility.SaveFilePanel(T(lang, "Export hand pose", "手の形を書き出す", "손 모양 내보내기"),
                EditorPrefs.GetString(PoseDirPref, ""), avatar + "_DrinkCanHandPose", "json");
            if (string.IsNullOrEmpty(path)) return;
            EditorPrefs.SetString(PoseDirPref, Path.GetDirectoryName(path));
            WritePoseFile(c, avatar, path);
        }

        void ImportPose()
        {
            string title = T(lang, "Import hand pose", "手の形を読み込む", "손 모양 불러오기");
            string path = EditorUtility.OpenFilePanel(title, EditorPrefs.GetString(PoseDirPref, ""), "json");
            if (string.IsNullOrEmpty(path)) return;
            EditorPrefs.SetString(PoseDirPref, Path.GetDirectoryName(path));
            if (!ReadPoseFile(Can, path))
            {
                EditorUtility.DisplayDialog(title, T(lang, "This is not a DrinkCan hand pose file.", "DrinkCan の手の形ファイルではありません。",
                    "DrinkCan 손 모양 파일이 아닙니다."), "OK");
                return;
            }
            // a loaded pose is used as it is: Manual
            Can.handPoseMode = DrinkCanHandPoseMode.Manual;
            EditorUtility.SetDirty(Can);
            serializedObject.Update();
        }

        static void WritePoseFile(DrinkCan c, string avatar, string path)
        {
            var f = new PoseFile
            {
                format = PoseFormat, version = DrinkCanConst.Version, avatar = avatar,
                index = c.poseIndex, middle = c.poseMiddle, ring = c.poseRing, little = c.poseLittle, thumb = c.poseThumb,
                canOffset = c.gripOffset, canTwist = c.gripTwist, canTilt = c.gripTilt,
            };
            File.WriteAllText(path, JsonUtility.ToJson(f, true));
        }

        // false = not a hand pose file (nothing changed)
        static bool ReadPoseFile(DrinkCan c, string path)
        {
            PoseFile f = null;
            try { f = JsonUtility.FromJson<PoseFile>(File.ReadAllText(path)); } catch (System.Exception) { }
            if (f == null || f.format != PoseFormat) return false;
            // clamped to the sliders' ranges (thumb spread goes to −3, see the slider)
            Vector4 V(Vector4 v) => new Vector4(Mathf.Clamp(v.x, -1f, 1f), Mathf.Clamp(v.y, -1f, 1f), Mathf.Clamp(v.z, -1f, 1f), Mathf.Clamp(v.w, -1f, 1f));
            Undo.RecordObject(c, "Import hand pose");
            c.poseIndex = V(f.index); c.poseMiddle = V(f.middle); c.poseRing = V(f.ring); c.poseLittle = V(f.little);
            c.poseThumb = new Vector4(Mathf.Clamp(f.thumb.x, -3f, 1f), V(f.thumb).y, V(f.thumb).z, V(f.thumb).w);
            c.gripOffset = new Vector3(Mathf.Clamp(f.canOffset.x, -0.05f, 0.05f), Mathf.Clamp(f.canOffset.y, -0.05f, 0.05f), Mathf.Clamp(f.canOffset.z, -0.05f, 0.05f));
            c.gripTwist = Mathf.Clamp(f.canTwist, -180f, 180f);
            c.gripTilt = new Vector2(Mathf.Clamp(f.canTilt.x, -45f, 45f), Mathf.Clamp(f.canTilt.y, -45f, 45f));
            PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            EditorUtility.SetDirty(c);
            Debug.Log($"[Pyrite9 Drink Can] hand pose imported from {Path.GetFileName(path)} (shaped on {f.avatar}, v{f.version})");
            return true;
        }

        // ---------------------------------------------------------------- 08 last build
        // the Kit's frame with the can's facts, its warnings in the menu language (DcWarn keys — a menu install line stays English
        // with a hint) and the material template check
        protected override VisualElement BuildSection()
        {
            var can = Can;
            var avatar = AvatarObject();
            var rec = avatar != null ? DcBuildRecord.Get(avatar.name) : null;
            var sec = Section(Num(), T(lang, "LAST BUILD", "最後のビルド", "마지막 빌드"), rec != null ? $"{rec.avatar} · {ShortTime(rec.time)}" : null);

            if (avatar == null)
                sec.Add(Label(OutsideAvatarNote(), "dc-note"));
            else if (rec == null)
                sec.Add(Label(T(lang, "No build yet — Play or Build & Test fills this in.",
                    "まだビルドの記録がありません。Play または Build & Test で表示されます。",
                    "아직 빌드 기록이 없습니다. Play 또는 Build & Test 때 채워집니다."), "dc-note"));
            else
            {
                var warnings = rec.warnings ?? new List<string>();
                var grid = Box("dc-facts");
                sec.Add(grid);
                if (rec.fitted)
                {
                    bool far = rec.canScale < 0.6f || rec.canScale > 1.8f;
                    grid.Add(Fact(T(lang, "Can scale", "缶の倍率", "캔 배율"),
                        "×" + rec.canScale.ToString("0.00") + (far ? T(lang, " — far from the reference", " — 基準から遠い", " — 기준과 멂") : ""), far ? "dc-fact__value--gold" : null));
                    bool uneven = Mathf.Abs(rec.handLengthR - rec.handLengthL) > 0.1f * Mathf.Max(rec.handLengthR, rec.handLengthL);
                    grid.Add(Fact(T(lang, "Hand length", "手の長さ", "손 길이"),
                        $"R {rec.handLengthR:0.000} · L {rec.handLengthL:0.000} m" + (uneven ? T(lang, " — hands differ", " — 左右で違う", " — 양손이 다름") : ""), uneven ? "dc-fact__value--gold" : null));
                    grid.Add(Fact(T(lang, "Spawn hand", "出す手", "꺼내는 손"),
                        rec.hand == (int)DrinkCanHand.Left ? T(lang, "Left", "左手", "왼손") : T(lang, "Right", "右手", "오른손"), null));
                    grid.Add(Fact(T(lang, "Sips", "飲む回数", "모금 수"), rec.sips.ToString(), null));
                    // where the submenu is in the built Expression Menu (0.2.0 — older records have no check)
                    if (rec.menuChecked)
                    {
                        bool found = !string.IsNullOrEmpty(rec.menuPath);
                        grid.Add(Fact(T(lang, "Menu", "メニュー", "메뉴"),
                            found ? T(lang, "Root", "ルート", "루트") + " / " + rec.menuPath.Replace("/", " / ")
                                  : T(lang, "not in the Expression Menu", "Expression Menu にありません", "Expression Menu에 없음"),
                            found ? null : "dc-fact__value--warn"));
                    }
                }
                else
                    grid.Add(Fact(T(lang, "Can", "缶", "캔"), T(lang, "not built — needs a humanoid avatar", "作られていません — ヒューマノイドが必要", "안 만들어짐 — 휴머노이드 필요"), "dc-fact__value--gold"));
                grid.Add(Fact(T(lang, "Warnings", "警告", "경고"), warnings.Count == 0 ? T(lang, "none", "なし", "없음") : warnings.Count.ToString(),
                    warnings.Count == 0 ? null : "dc-fact__value--warn"));
                if (rec.version != DrinkCanConst.Version)
                    grid.Add(Fact(T(lang, "Built with", "ビルド時の版", "빌드 버전"), "v" + rec.version + T(lang, " — rebuild", " — 再ビルドを", " — 다시 빌드 필요"), "dc-fact__value--gold"));
                // in the menu language when the record has the keys (DcWarn), else the English line. OK folds one per avatar
                bool keyed = rec.warnKeys != null && rec.warnKeys.Count == warnings.Count;
                for (int i = 0; i < Mathf.Min(6, warnings.Count); i++)
                {
                    string w = keyed ? DcWarn.Text(lang, rec.warnKeys[i]) ?? warnings[i] : warnings[i];
                    sec.Add(Warn(w, rec.avatar + "/" + (keyed ? DcWarn.OkKey(rec.warnKeys[i]) : warnings[i]), keyed ? DcWarn.Hint(lang, rec.warnKeys[i]) : null));
                }
                if (warnings.Count > 6) sec.Add(Label($"… +{warnings.Count - 6}", "dc-note"));
            }
            if (can.metalMaterial == null || can.labelMaterial == null || can.liquidMaterial == null)
                sec.Add(Warn(T(lang, "A material template is empty (Metal / Label / Liquid) — use the prefab from the package.",
                    "マテリアルのテンプレートが空です（Metal / Label / Liquid）— パッケージのプレハブを使ってください。",
                    "머티리얼 템플릿이 비어 있습니다(Metal / Label / Liquid) — 패키지의 프리팹을 쓰세요."),
                    (avatar != null ? avatar.name : "-") + "/MaterialEmpty"));
            sec.Add(BuildButtons());
            return sec;
        }

        // ---------------------------------------------------------------- paths
        string TemplatePath()
        {
            var pkg = PackageDir();
            if (pkg == null) return null;
            // one per preset at that body's exact aspect (make_label.py); a custom size gets the general 2:1 one
            string tag = Can.sizePreset == DrinkCanSizePreset.Can350 ? "_350ml" : Can.sizePreset == DrinkCanSizePreset.Can500 ? "_500ml"
                : Can.sizePreset == DrinkCanSizePreset.Slim250 ? "_250mlSlim" : Can.sizePreset == DrinkCanSizePreset.Coffee190 ? "_190gCoffee" : "";
            var p = Path.GetFullPath(Path.Combine(pkg, "Labels", "DrinkCan_LabelTemplate" + tag + ".png"));
            if (!File.Exists(p)) p = Path.GetFullPath(Path.Combine(pkg, "Labels", "DrinkCan_LabelTemplate.png"));
            return File.Exists(p) ? p : null;
        }

        // Labels/LabelGuide_<en|jp|ko>.md in the menu language (9-87)
        string LabelGuidePath()
        {
            var pkg = PackageDir();
            if (pkg == null) return null;
            string name = lang == 1 ? "LabelGuide_jp.md" : lang == 2 ? "LabelGuide_ko.md" : "LabelGuide_en.md";
            var p = Path.GetFullPath(Path.Combine(pkg, "Labels", name));
            return File.Exists(p) ? p : null;
        }

    }
}
#endif
