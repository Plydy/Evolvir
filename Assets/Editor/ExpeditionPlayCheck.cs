using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Evolvir.Editor
{
    [InitializeOnLoad]
    internal static class ExpeditionPlayCheck
    {
        private const string Active = "Evolvir.PlayCheck.Active";
        private const string SavePath = "Evolvir.PlayCheck.SavePath";
        private const string Batch = "Evolvir.PlayCheck.Batch";
        private const string BatchResult = "Evolvir.PlayCheck.BatchResult";
        private static IEnumerator run;

        static ExpeditionPlayCheck() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        [MenuItem("Evolvir/Verify Expedition in Play Mode")]
        private static void Verify()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            StartCheck(false);
        }

        public static void VerifyBatch() => StartCheck(true);

        private static void StartCheck(bool batch)
        {
            ExpeditionBuilder.Generate();
            SessionState.SetBool(Batch, batch);
            EditorSceneManager.OpenScene(ExpeditionBuilder.ScenePath);
            SessionState.SetString(SavePath, Path.GetFullPath("Temp/EvolvirPlayCheck/" + Guid.NewGuid() + "/slot.json"));
            SessionState.SetBool(Active, true);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(Active, false) && change != PlayModeStateChange.EnteredEditMode)
                return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                run = Check();
                EditorApplication.update += Step;
            }
            else if (change == PlayModeStateChange.ExitingPlayMode)
            {
                EditorApplication.update -= Step;
                (run as IDisposable)?.Dispose();
                run = null;
                SessionState.EraseBool(Active);
                SessionState.EraseString(SavePath);
            }
            else if (change == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Batch, false))
            {
                int result = SessionState.GetInt(BatchResult, 1);
                SessionState.EraseBool(Batch);
                SessionState.EraseInt(BatchResult);
                EditorApplication.Exit(result);
            }
        }

        private static void Step()
        {
            try
            {
                if (run.MoveNext())
                    return;
                SessionState.SetInt(BatchResult, 0);
                Debug.Log("Evolvir check passed: languages, pursuit gaps, HP transfer, crafting, quick equip, quest tracking, reload and shared stamina.");
            }
            catch (Exception error)
            {
                SessionState.SetInt(BatchResult, 1);
                Debug.LogError("Evolvir check failed: " + error);
            }

            EditorApplication.update -= Step;
            EditorApplication.ExitPlaymode();
        }

        private static IEnumerator Check()
        {
            ExpeditionSession game = null;
            foreach (var step in Until(() =>
            {
                game = UnityEngine.Object.FindAnyObjectByType<ExpeditionSession>();
                return game != null && game.Health != null;
            }, 10, "scene initialization")) yield return step;

            string language = ExpeditionText.Language;
            try
            {
                Press(game, "Settings");
                Press(game, "English");
                Require(game.GetComponentsInChildren<Text>().Any(label => label.text == "Settings"), "English menus");
                Press(game, "Polski");
                Require(game.GetComponentsInChildren<Text>().Any(label => label.text == "Ustawienia"), "Polish menus");
                Press(game, "Close");
            }
            finally
            {
                ExpeditionText.SetLanguage(language);
            }
            Require(game.StartRun(false), "new expedition");
            Require(game.cameraRig.MainCamera.transform.localRotation.eulerAngles.x < 30, "shallower camera angle");
            Require(game.playerVisual.parent == game.player.transform &&
                game.playerVisual.localPosition.sqrMagnitude < 0.0001f, "Biomasa visual aligns with player");
            game.input.RequestDash();
            Require(!game.IsDashing && !game.Progress.HasTraversal, "dash initially locked");
            foreach (string id in new[] { ExpeditionSession.FirstEnemy, "crawler-west", "crawler-east" })
            {
                Vector3[] route = id switch
                {
                    "crawler-west" => new[] { new Vector3(-7, 1, -31), new Vector3(-7, 1, -26) },
                    "crawler-east" => new[] { new Vector3(7, 1, -22), new Vector3(7, 1, -15) },
                    _ => Array.Empty<Vector3>()
                };
                foreach (var point in route)
                    foreach (var step in Walk(game, () => point, 0.65f, 10)) yield return step;
                var crawler = game.enemies.Single(enemy => enemy.EncounterId == id);
                Require(crawler.GetComponent<NavMeshAgent>().isOnNavMesh, "crawler navigation");
                foreach (var step in Fight(game, crawler)) yield return step;
                Require(game.Interact(), "collect crawler components");
            }

            Require(game.Progress.ComponentCount(ExpeditionProgress.TutorialGenomeId) == 3 &&
                !game.Progress.OwnedGenomes.Any(), "wild loot contains components");
            var warden = game.enemies.Single(enemy => enemy.EncounterId == ExpeditionSession.Miniboss);
            var maw = game.enemies.Single(enemy => enemy.EncounterId == ExpeditionSession.Pursuer);
            Require(warden.IsAlive && !game.arenaGate.activeSelf && !maw.IsAlive, "warden encounter opens");
            foreach (var step in Walk(game, () => new Vector3(-7, 1, -8), 0.75f, 10)) yield return step;
            foreach (var step in Walk(game, () => new Vector3(-7, 1, 0), 0.75f, 10)) yield return step;
            foreach (var step in Fight(game, warden)) yield return step;
            var pool = UnityEngine.Object.FindObjectsByType<GenomeDrop>().Single(drop => drop.SourceId == ExpeditionSession.Miniboss);
            foreach (var step in Walk(game, () => pool == null ? game.PlayerPosition : pool.transform.position,
                0.65f, 5)) yield return step;
            foreach (var step in Until(() => game.Progress.HasTraversal, 2, "absorb reactive pool")) yield return step;
            Require(game.Progress.State.stage == StoryStage.Escape && maw.IsAlive &&
                !game.escapeGate.activeSelf, "absorption starts pursuit");

            float beforeDash = game.Stamina;
            game.input.SetTouchMove(Vector2.up);
            game.input.RequestDash();
            Require(game.IsDashing && game.Stamina <= beforeDash - PlayerStamina.DashCost + 0.01f,
                "dash spends stamina");
            foreach (var step in Until(() => !game.IsDashing, 3, "finish dash")) yield return step;
            game.input.SetTouchSprint(true);
            foreach (var step in Until(() => game.IsSprinting, 3, "sprint unlock")) yield return step;
            float beforeSprint = game.Stamina;
            foreach (var step in Until(() => game.Stamina < beforeSprint - 1f, 3, "sprint spends stamina")) yield return step;

            var azylExit = game.sites.Single(site => site.destination == ExpeditionZone.Azyl && site.kind == SiteKind.Exit);
            foreach (var point in new[] { new Vector3(-7, 1, 19), new Vector3(8, 1, 20), new Vector3(8, 1, 26.85f) })
                foreach (var step in Walk(game, () => point, 0.25f, 12)) yield return step;
            foreach (var step in DashGap(game, 29.6f)) yield return step;
            foreach (var point in new[] { new Vector3(8, 1, 33), new Vector3(-8, 1, 34), new Vector3(-8, 1, 40.85f) })
                foreach (var step in Walk(game, () => point, 0.25f, 12)) yield return step;
            foreach (var step in DashGap(game, 43.6f)) yield return step;
            foreach (var point in new[] { new Vector3(-8, 1, 47), new Vector3(7, 1, 48), new Vector3(7, 1, 54) })
                foreach (var step in Walk(game, () => point, 0.65f, 12)) yield return step;
            foreach (var step in Walk(game, () => azylExit.transform.position, 1.7f, 10)) yield return step;
            if (game.Health.CurrentHealth >= 90f) game.Hurt(19f, DamageKind.Physical);
            float exitHealth = game.Health.CurrentHealth;
            Require(game.Interact(), "cross into Azyl");
            foreach (var step in Until(() => FindZone(ExpeditionZone.Azyl, true, out game), 12, "load Azyl")) yield return step;
            Require(game.InSanctuary && game.Progress.State.stage == StoryStage.Azyl, "Azyl checkpoint");
            Require(Mathf.Approximately(game.Health.CurrentHealth, exitHealth), "HP persists between zones");

            var board = game.sites.Single(site => site.id == "azyl-board");
            var contract = game.Progress.Contracts.Single(item => item.id == ExpeditionProgress.IntroContractId);
            foreach (var step in Walk(game, () => board.transform.position, 1.3f, 10)) yield return step;
            Require(game.Interact(), "open guild board");
            Press(game, contract.displayName);
            Require(game.Progress.Entry(contract) == null && game.Progress.State.lesson == AzylLesson.CraftGenome &&
                game.Progress.AcceptanceBlock(contract) != null, "reading a locked contract does not accept it");
            game.Open(ExpeditionPage.None);

            var lab = game.sites.Single(site => site.id == "azyl-lab");
            foreach (var step in Walk(game, () => lab.transform.position, 1.3f, 10)) yield return step;
            Require(game.Interact(), "open laboratory");
            Press(game, "Waste Crawler Genome");
            Require(game.GetComponentsInChildren<BiomasaPreview>().Any(), "laboratory model preview");
            Press(game, "Craft genome");
            Require(game.Progress.State.lesson == AzylLesson.EquipGenome &&
                game.Progress.ComponentCount(ExpeditionProgress.TutorialGenomeId) == 0, "craft consumes components");
            Press(game, "Open inventory");
            Require(game.GetComponentsInChildren<BiomasaPreview>().Any(), "inventory model preview");
            Press(game, "crawler-crawler-hide");
            Require(game.GetComponentsInChildren<Text>().Any(label => label.text == ExpeditionText.Tr("Crawler Hide") ||
                label.text == ExpeditionText.Tr("Thicker tissue adds 22 HP and absorbs 15% physical damage.")),
                "thumbnail opens mutation details");
            Press(game, "Equip");
            var mutation = game.Progress.Installed.Single(item => item.id == "crawler-hide");
            Require(game.Health.MaxHealth == 122 && game.mutationVisuals[(int)mutation.slot].activeSelf &&
                game.Progress.Development.strength == 2, "equip updates appearance and development");
            game.Open(ExpeditionPage.None);

            foreach (var step in Walk(game, () => board.transform.position, 1.3f, 10)) yield return step;
            Require(game.Interact(), "return to guild board");
            Press(game, contract.displayName);
            Require(game.Progress.Entry(contract) == null, "opening available contract does not accept it");
            Press(game, "Accept contract");
            Require(game.Progress.Entry(contract) != null && game.Progress.State.stage == StoryStage.Evolved,
                "explicitly accept first contract");
            game.Open(ExpeditionPage.Journal);
            Press(game, contract.displayName);
            Press(game, "Stop tracking");
            Require(game.Progress.TrackedContract == null, "journal untracks");
            Press(game, "Track contract");
            Require(game.Progress.TrackedContract == contract, "journal tracks");
            game.Open(ExpeditionPage.None);

            var fieldExit = game.sites.Single(site => site.kind == SiteKind.Exit && site.destination == ExpeditionZone.Foundry);
            foreach (var step in Walk(game, () => fieldExit.transform.position, 1.5f, 16)) yield return step;
            Require(game.Interact(), "enter Foundry exit");
            foreach (var step in Until(() => FindZone(ExpeditionZone.Foundry, true, out game), 12, "load Foundry"))
                yield return step;
            Require(game.Progress.Entry(contract).count == 1 && game.Progress.TrackedContract?.id == contract.id, "track Foundry exploration after transition");
            SceneManager.LoadScene(ExpeditionZone.WasteBasin.ToString());
            foreach (var step in Until(() => FindZone(ExpeditionZone.WasteBasin, false, out game), 12, "reload title"))
                yield return step;
            Require(game.StartRun(true), "continue from a different zone");
            foreach (var step in Until(() => FindZone(ExpeditionZone.Foundry, true, out game), 12, "resume saved zone"))
                yield return step;
            Require(game.Progress.HasTraversal && game.Progress.State.installed.Contains(mutation.id) &&
                game.Progress.Entry(contract).count == 1, "persist movement, crafted mutation and contract");

            var rangedGenome = game.genomes.Single(genome => genome.mutations.Any(item => item.ability == MutationAbility.Spit));
            game.Progress.AddGenome(rangedGenome);
            Require(game.Progress.Install(rangedGenome.mutations.Single(item => item.ability == MutationAbility.Spit)),
                "equip ranged mutation");
            var stamina = game.player.GetComponent<PlayerStamina>();
            stamina.Restore(PlayerStamina.DashCost + 24f);
            int projectiles = UnityEngine.Object.FindObjectsByType<ExpeditionProjectile>().Length;
            Require(game.UseAbility(MutationAbility.Spit) && Mathf.Approximately(game.Stamina, PlayerStamina.DashCost),
                "shot spends 24 stamina");
            game.input.RequestDash();
            Require(game.IsDashing && Mathf.Approximately(game.Stamina, 0f), "dash spends the remaining shared stamina");
            Require(!game.UseAbility(MutationAbility.Spit) &&
                UnityEngine.Object.FindObjectsByType<ExpeditionProjectile>().Length == projectiles + 1,
                "low stamina prevents another shot");
        }

        private static bool FindZone(ExpeditionZone zone, bool running, out ExpeditionSession game)
        {
            game = UnityEngine.Object.FindAnyObjectByType<ExpeditionSession>();
            return game != null && game.Health != null && game.zone == zone && game.IsRunning == running;
        }

        private static void Press(ExpeditionSession game, string name)
        {
            var button = game.GetComponentsInChildren<Button>()
                .FirstOrDefault(item => item.gameObject.name == name && item.isActiveAndEnabled);
            Require(button != null, "button " + name);
            button.onClick.Invoke();
        }

        private static IEnumerable Fight(ExpeditionSession game, ExpeditionEnemy target)
        {
            for (int strike = 0; strike < 8 && target.IsAlive; strike++)
            {
                foreach (var step in Walk(game, () => target.transform.position, 1.9f, 9)) yield return step;
                game.player.transform.LookAt(new Vector3(target.HitPoint.x, game.PlayerPosition.y, target.HitPoint.z));
                game.Attack();
                if (!target.IsAlive)
                    break;
                float attackAt = Time.time + 0.58f;
                foreach (var step in Until(() => Time.time >= attackAt, 3, "attack cooldown")) yield return step;
            }
            Require(!target.IsAlive, "defeat " + target.EncounterId);
        }

        private static IEnumerable Until(Func<bool> done, float seconds, string description)
        {
            double deadline = EditorApplication.timeSinceStartup + seconds;
            while (!done() && EditorApplication.timeSinceStartup < deadline) yield return null;
            Require(done(), description);
        }

        private static IEnumerable DashGap(ExpeditionSession game, float landing)
        {
            foreach (var step in Until(() => game.Stamina >= PlayerStamina.DashCost, 3, "stamina for gap"))
                yield return step;
            game.input.SetTouchMove(Vector2.up);
            game.input.RequestDash();
            Require(game.IsDashing, "dash across pit");
            foreach (var step in Until(() => !game.IsDashing, 3, "land after dash")) yield return step;
            game.input.SetTouchMove(Vector2.zero);
            Require(game.PlayerPosition.z > landing + 0.35f && game.PlayerPosition.y > 0.5f, "reach far side of pit");
        }

        private static IEnumerable Walk(ExpeditionSession game, Func<Vector3> destination, float range,
            float seconds)
        {
            double deadline = EditorApplication.timeSinceStartup + seconds;
            try
            {
                while (ExpeditionEnemy.HorizontalDistance(destination(), game.PlayerPosition) > range &&
                    EditorApplication.timeSinceStartup < deadline)
                {
                    Vector3 delta = destination() - game.PlayerPosition;
                    game.input.SetTouchMove(new Vector2(delta.x, delta.z).normalized);
                    yield return null;
                }
            }
            finally
            {
                game.input.SetTouchMove(Vector2.zero);
                game.input.SetTouchSprint(false);
            }
            Require(ExpeditionEnemy.HorizontalDistance(destination(), game.PlayerPosition) <= range, "reach " + destination());
        }

        private static void Require(bool condition, string step)
        {
            if (!condition) throw new InvalidOperationException(step);
        }
    }
}
