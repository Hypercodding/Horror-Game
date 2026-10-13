using HollowLaws.Game.Case;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools.Saltmarsh
{
    /// <summary>Wires the player, the capture, the HUD and the case (clues, board, binding, ending) into the Saltmarsh scene.</summary>
    public static class SaltmarshCase
    {
        private static AudioClip Clip(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/" + n + ".wav");
        private static Sprite Icon(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/UI/Icons/ic_{n}.png");
        private static GameObject Model(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PropMaterials.Folder}/{n}.fbx");

        public static void Wire(SimRunner runner, GameObject warden, GameObject matron, Light torch, WorldMap map, Transform root)
        {
            var cam = warden.GetComponentInChildren<Camera>();
            var hud = Object.FindAnyObjectByType<WardenHud>();
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fonts/BarlowSemiCondensed-Medium.ttf");
            var bold = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fonts/BarlowSemiCondensed-SemiBold.ttf");

            var feed = warden.AddComponent<LocalPlayerFeed>();
            feed.runner = runner;
            feed.warden = warden.GetComponent<WardenController>();
            feed.view = cam.transform;

            var objectives = new GameObject("CaseObjectives").AddComponent<CaseObjectives>();
            objectives.runner = runner;

            var caught = new GameObject("Caught").AddComponent<CaughtView>();
            caught.runner = runner;
            caught.player = feed;
            caught.input = Object.FindAnyObjectByType<WardenInput>();
            caught.shake = cam.transform;
            caught.matron = matron.transform;
            caught.playerCamera = cam;
            caught.torch = torch;
            caught.font = font;
            caught.restartAfterCapture = false;
            caught.inhale = Clip("sfx_matron_inhale"); caught.grab = Clip("sfx_capture_grab"); caught.breath = Clip("sfx_capture_breath");
            caught.quiet = Clip("sfx_capture_quiet"); caught.hiss = Clip("sfx_matron_hiss"); caught.slam = Clip("sfx_matron_slam");
            caught.tinnitus = Clip("sfx_tinnitus"); caught.swipeHit = Clip("sfx_matron_hit");
            caught.screams = new[] { Clip("sfx_capture_scream_0"), Clip("sfx_capture_scream_1"), Clip("sfx_capture_scream_2"), Clip("sfx_capture_scream_3") };

            var panels = new GameObject("HudPanels").AddComponent<HudPanels>();
            panels.hud = hud;
            panels.runner = runner;
            panels.player = warden.transform;
            panels.objectivesSource = objectives;
            panels.icMap = Icon("map"); panels.icPlayer = Icon("player"); panels.icCheck = Icon("check"); panels.icClose = Icon("close");

            var caseRoot = new GameObject("Case");
            caseRoot.transform.SetParent(root, false);
            var view = caseRoot.AddComponent<CaseView>();
            view.runner = runner; view.hud = hud; view.playerCamera = cam; view.player = warden.transform;
            view.documentModel = Model("SM_BinderOpen"); view.photoModel = Model("SM_Clipboard");
            view.physicalModel = Model("SM_MedicalBox"); view.recordingModel = PropKit.Has("SM_CassettePlayer") ? Model("SM_CassettePlayer") : Model("SM_Suitcase02"); view.itemModel = Model("SM_MedicalBox");
            view.icRead = Icon("read"); view.icTake = Icon("take");

            var paper = caseRoot.AddComponent<AudioSource>();
            paper.spatialBlend = 0f;
            paper.playOnAwake = false;
            var board = caseRoot.AddComponent<CaseBoard>();
            board.runner = runner; board.hud = hud; board.view = view;
            board.icBoard = Icon("board"); board.icClose = Icon("close"); board.icCheck = Icon("check");
            board.paperSource = paper; board.paperClip = Clip("sfx_ui_paper"); board.wrongClip = Clip("sfx_sting_spotted");

            var binding = caseRoot.AddComponent<BindingView>();
            binding.runner = runner; binding.hud = hud;
            binding.candleMat = AssetDatabase.LoadAssetAtPath<Material>(KitMaterials.MaterialFolder + "/M_Plaster.mat");
            binding.flameMat = SaltmarshBuilder.Emissive("M_CandleFlame", new Color(1f, 0.62f, 0.25f), 8f);
            var bindSrc = new GameObject("BindingSound").AddComponent<AudioSource>();
            bindSrc.transform.SetParent(caseRoot.transform, false);
            HollowLaws.Game.Audio.MatronAudio.Spatial(bindSrc, 3f, 40f);
            binding.source = bindSrc;
            binding.igniteClip = Clip("sfx_splash_sting"); binding.stepClip = Clip("sfx_matron_slam"); binding.boundClip = Clip("sfx_capture_scream_1");

            var driver = caseRoot.AddComponent<CaseTestDriver>();     // inert unless launched with -casetest
            driver.runner = runner; driver.player = feed;
            var end = caseRoot.AddComponent<CaseEnd>();
            end.runner = runner; end.font = font; end.fontBold = bold;
        }
    }
}
