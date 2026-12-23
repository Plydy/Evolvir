using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Evolvir.ExpeditionText;

namespace Evolvir
{
    public sealed partial class ExpeditionSession
    {
        private sealed class Arrival
        {
            public ExpeditionSave Save;
            public ExpeditionZone? From;
            public bool HadCheckpoint;
            public bool SaveOnArrival;
        }

        private static Arrival pendingArrival;
        private bool leaving;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetArrival() => pendingArrival = null;

        private bool Load(ExpeditionSave save, bool hadCheckpoint, ExpeditionZone? from = null)
        {
            if (save.zone == zone)
            {
                Begin(save, hadCheckpoint, from);
                return true;
            }

            string destination = save.zone.ToString();
            if (leaving || !Application.CanStreamedLevelBeLoaded(destination))
            {
                Notify(Fmt($"Cannot enter {destination}"));
                return false;
            }

            pendingArrival = new Arrival { Save = save, From = from, HadCheckpoint = hadCheckpoint,
                SaveOnArrival = from.HasValue };
            leaving = true;
            try
            {
                SceneManager.LoadScene(destination);
                return true;
            }
            catch (Exception error)
            {
                pendingArrival = null;
                leaving = false;
                Debug.LogException(error);
                return false;
            }
        }

        private void Begin(ExpeditionSave save, bool hadCheckpoint, ExpeditionZone? from)
        {
            if (save.useZoneSpawn || from.HasValue)
            {
                save.position = EntryPosition(from);
                if (!from.HasValue && zone == ExpeditionZone.WasteBasin && save.stage == StoryStage.Evolved)
                    save.position = EntryPosition(ExpeditionZone.Azyl);
                if (!from.HasValue && zone == ExpeditionZone.WasteBasin && save.stage == StoryStage.Escape)
                    save.position = escapeGate.transform.position + new Vector3(0, -0.27f, -4f);
                save.facing = 0;
                save.useZoneSpawn = false;
            }
            if (from.HasValue && save.stage == StoryStage.Evolved)
                ResetCollectedFieldEncounters(save);
            Apply(save);
            checkpointForRun = hadCheckpoint;
            started = true;
            hud.Close();
            DiscoverRegion();
        }

        private void ResetCollectedFieldEncounters(ExpeditionSave save)
        {
            foreach (var enemy in enemies)
            {
                if (enemy.Definition.behavior is EnemyBehavior.Boss or EnemyBehavior.Miniboss or EnemyBehavior.Pursuer ||
                    !save.collected.Remove(enemy.EncounterId))
                    continue;
                save.defeated.Remove(enemy.EncounterId);
            }
        }

        private void ReceiveArrival()
        {
            if (pendingArrival == null || pendingArrival.Save.zone != zone)
                return;

            var arrival = pendingArrival;
            pendingArrival = null;
            Begin(arrival.Save, arrival.HadCheckpoint, arrival.From);
            if (!arrival.SaveOnArrival)
                return;

            if (InSanctuary)
                stamina.Restore(PlayerStamina.Maximum);
            Save();
            if (zone == ExpeditionZone.Azyl && arrival.From == ExpeditionZone.WasteBasin &&
                progress.State.stage == StoryStage.Azyl)
                Notify("Azyl is safe. Check the contract board.");
        }

        private Vector3 EntryPosition(ExpeditionZone? from)
        {
            if (from.HasValue)
            {
                foreach (var site in sites)
                {
                    if (site.kind != SiteKind.Exit || site.destination != from.Value)
                        continue;
                    Vector3 point = site.transform.position;
                    Vector3 inward = Vector3.ProjectOnPlane(spawn.position - point, Vector3.up).normalized;
                    return point + inward * 4.2f + Vector3.up * 1.03f;
                }
            }
            return spawn.position;
        }

        private bool Travel(FieldSite exit)
        {
            var save = progress.State;
            var previousStage = save.stage;
            Capture(save);
            save.zone = exit.destination;
            if (zone == ExpeditionZone.WasteBasin && exit.destination == ExpeditionZone.Azyl &&
                save.stage == StoryStage.Escape)
                save.stage = StoryStage.Azyl;

            if (Load(save, checkpointForRun, zone))
                return true;

            save.zone = zone;
            save.stage = previousStage;
            return false;
        }

        private void Capture(ExpeditionSave save)
        {
            save.zone = zone;
            save.position = PlayerPosition;
            save.facing = player.transform.eulerAngles.y;
            save.health = health.CurrentHealth;
            save.stamina = Stamina;
        }
    }
}
