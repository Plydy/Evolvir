using UnityEngine;
using Unity.AI.Navigation;

namespace Evolvir.Editor
{
    public sealed partial class ExpeditionBuilder
    {
        private static readonly Color Green = new(0.28f, 0.95f, 0.62f);
        private static readonly Color Rust = new(0.43f, 0.34f, 0.27f);
        private static readonly Color Wall = new(0.15f, 0.19f, 0.19f);

        private void BuildZone()
        {
            switch (zone)
            {
                case ExpeditionZone.WasteBasin: WasteBasin(); break;
                case ExpeditionZone.Azyl: Azyl(); break;
                default: FieldZone(); break;
            }
        }

        private void Terrain(string id, string title, float xSize, float depth, float centerZ, Color color,
            DamageKind damageKind = DamageKind.Physical, float damage = 0, bool floor = true)
        {
            float south = centerZ - depth / 2;
            float north = centerZ + depth / 2;
            float halfWidth = xSize / 2;
            Region(id, title, 0, centerZ, xSize, depth, color, damageKind, damage);
            if (floor) Solid(title + " floor", 0, centerZ, xSize, depth, 1, "ground-" + id, color * 0.69f, -0.5f);
            Solid("South boundary", 0, south, xSize, 1, 4, "wall", Wall);
            Solid("North boundary", 0, north, xSize, 1, 4, "wall", Wall);
            Solid("West boundary", -halfWidth, centerZ, 1, depth, 4, "wall", Wall);
            Solid("East boundary", halfWidth, centerZ, 1, depth, 4, "wall", Wall);
        }

        private void WasteBasin()
        {
            var basin = new Color(0.41f, 0.30f, 0.25f);
            Terrain("basin", "Strefa Odpadów", 170, 138, 4, basin, floor: false);
            FloorSection(-65, 27.4f, basin);
            FloorSection(29.6f, 41.4f, basin);
            FloorSection(43.6f, 73, basin);

            Divide("Scrapyard west passage", -29, 57, 7, -7);
            Divide("Scrapyard east passage", -18, 62, 7, 7);
            Divide("Basin arena", -3, 170, 9, -7);
            Divide("Service exit", 14, 170, 10, -7);
            session.arenaGate = Gate("Warden gate", -7, -3, 9.2f);
            session.escapeGate = Gate("Service lock", -7, 14, 10.2f);
            Sign("BASIN WARDEN", P(-7, -4, 2.5f), new Color(0.91f, 0.63f, 0.35f), 0.55f);

            Marker("Waste basin chase route", Vector3.zero, props);
            Divide("Chase east bend", 24, 170, 8, 8);
            Divide("Chase west bend", 38, 170, 8, -8);
            Divide("Chase final bend", 51, 170, 8, 7);
            var training = new Color(1f, 0.72f, 0.29f);
            foreach (var point in new[]
            {
                P(-2, -39), P(-3, -34), P(-7, -31), P(-7, -26), P(0, -22),
                P(7, -20), P(7, -15), P(0, -10), P(-7, -6)
            })
                Beacon(point.x, point.z, "tutorial-route", training);

            foreach (var point in new[]
            {
                P(-8.5f, 17), P(-5, 20), P(0, 20), P(7, 21), P(8, 24),
                P(8, 32), P(3, 34), P(-3, 34), P(-8, 37), P(-8, 46),
                P(-4, 47), P(2, 47), P(7, 49), P(7, 53), P(3, 57)
            })
                Beacon(point.x, point.z, "route", Green);

            session.tutorialGapRecoveries = new[]
            {
                Gap(8, 27.4f, 29.6f),
                Gap(-8, 41.4f, 43.6f)
            };

            ScatterScrap(140, 77, -59, 69, 84, 14);
            Solid("West shelter", -13, 20.5f, 3.3f, 5, 2.45f, "scrap", Rust);
            Solid("East shelter", 14, 34, 4.1f, 4, 2.45f, "scrap", Rust);
            Solid("Broken cart", -3, 48.8f, 2.4f, 2.2f, 1.55f, "scrap", Rust);
            Exit(ExpeditionZone.Azyl, "Cross into Azyl", 0, 61, StoryStage.Escape);

            Enemy(ExpeditionSession.FirstEnemy, "crawler", 0, 0, -34);
            Enemy("crawler-west", "crawler", 0, -7, -24);
            Enemy("crawler-east", "crawler", 0, 7, -13);
            Enemy("crawler-scrap-west", "crawler", 0, -21, -22);
            Enemy("crawler-scrap-east", "crawler", 0, 24, -34);
            Enemy(ExpeditionSession.Miniboss, "warden", 7, -7, 7);
            Enemy(ExpeditionSession.Pursuer, "pursuer", 1, 0, -56);
            Site("basin-salvage", "Salvage cache", SiteKind.Sample, -5, -37,
                "Found two biomass and three cells.", StoryStage.Awakening, biomass: 2, cells: 3);
        }

        private void FloorSection(float south, float north, Color color) =>
            Solid("Basin floor section", 0, (south + north) / 2, 170, north - south, 1,
                "ground-basin", color * 0.69f, -0.5f);

        private Transform Gap(float x, float near, float far)
        {
            var ledge = Marker("Dash landing guide", P(x, (near + far) / 2), props);
            var link = ledge.gameObject.AddComponent<NavMeshLink>();
            link.startPoint = new Vector3(0, 0, near - ledge.position.z - 0.68f);
            link.endPoint = new Vector3(0, 0, far - ledge.position.z + 0.68f);
            link.width = 4.5f;

            Shape("Trench bottom", PrimitiveType.Cube, props, P(0, (near + far) / 2, -4),
                new Vector3(170, 0.4f, far - near), Material("trench", new Color(0.045f, 0.055f, 0.05f)));
            var stripe = Material("gap-edge", new Color(0.96f, 0.65f, 0.18f), 0.55f);
            Shape("Near edge", PrimitiveType.Cube, props, P(x, near - 0.17f, 0.028f),
                new Vector3(6.5f, 0.036f, 0.16f), stripe);
            Shape("Far edge", PrimitiveType.Cube, props, P(x, far + 0.17f, 0.028f),
                new Vector3(6.5f, 0.036f, 0.16f), stripe);
            Beacon(x - 2.2f, far + 0.7f, "route", Green);
            Beacon(x + 2.2f, far + 0.7f, "route", Green);
            Sign("DASH", P(x, near - 0.45f, 0.62f), new Color(0.96f, 0.74f, 0.33f), 0.26f);
            return Marker("Gap recovery", P(x, near - 1.2f, 1.03f), props);
        }

        private void Azyl()
        {
            Terrain("azyl", "Azyl", 68, 72, 0, new Color(0.27f, 0.49f, 0.43f));
            session.sanctuary = regions[0];
            Solid("Lab rear wall", 11, -2, 8, 0.8f, 3, "wall", Wall);
            Solid("Supply rear wall", -11, -2, 8, 0.8f, 3, "wall", Wall);
            Sign("AZYL", P(0, -20, 3.15f), Green, 0.8f);
            Site("keeper", "Gatekeeper", SiteKind.Informant, 0, -13,
                "Meet the guild at the central board. The laboratory is to the east.", StoryStage.Azyl);
            Site("azyl-board", "Contract board", SiteKind.Board, 0, -7, "", StoryStage.Azyl);
            Site("azyl-lab", "Azyl laboratory", SiteKind.Lab, 11, -6, "", StoryStage.Azyl);
            Site("azyl-trade", "Collector supplies", SiteKind.Trader, -11, -6, "", StoryStage.Azyl, faction: Faction.Collectors);
            Site("azyl-checkpoint", "Rest and save", SiteKind.Checkpoint, 0, 4, "", StoryStage.Azyl);

            Exit(ExpeditionZone.WasteBasin, "Strefa Odpadów", 0, -31, StoryStage.Evolved);
            Exit(ExpeditionZone.Foundry, "Twierdza Recyklingu", -28, 8, StoryStage.Evolved);
            Exit(ExpeditionZone.SporeFlats, "Spore Flats", 28, 8, StoryStage.Evolved);
            Exit(ExpeditionZone.NowaKolonia, "Nowa Kolonia", -15, 29, StoryStage.Evolved);
            Exit(ExpeditionZone.AbandonedLab, "Abandoned Laboratory", 15, 29, StoryStage.Evolved);
            Exit(ExpeditionZone.ReactorVault, "Reactor Vault", 0, 29, StoryStage.Evolved);
        }

        private void FieldZone()
        {
            Exit(ExpeditionZone.Azyl, "Return to Azyl", 0, -24, StoryStage.Evolved);
            switch (zone)
            {
                case ExpeditionZone.Foundry:
                    Terrain("foundry", "Twierdza Recyklingu", 68, 64, 3, new Color(0.55f, 0.42f, 0.28f));
                    Solid("Foundry furnace", -11, 13, 6, 5, 5, "scrap", Rust);
                    Enemy("prowler-west", "prowler", 2, -7, 0);
                    Enemy("prowler-north", "prowler", 2, 8, 14);
                    Enemy("ironback-west", "ironback", 3, -14, 20);
                    Site("foundry-drop", "Foundry receiving dock", SiteKind.Delivery, 0, 22,
                        "Bring sealed courier cargo from the Azyl trader.", StoryStage.Evolved);
                    break;
                case ExpeditionZone.SporeFlats:
                    Terrain("flats", "Spore Flats", 68, 64, 3, new Color(0.42f, 0.55f, 0.28f));
                    Region("toxic-spores", "Toxic spore pools", 0, 17, 46, 25, new Color(0.48f, 0.59f, 0.26f),
                        DamageKind.Toxic, 3);
                    Enemy("spore-east", "spore", 4, -8, 4);
                    Enemy("spore-north", "spore", 4, 10, 18);
                    Enemy("vesicle-flats", "spitter", 5, 13, 1);
                    Site("flats-sample", "Filtration tissue sample", SiteKind.Sample, 0, 23,
                        "Collected a Spore fragment.", StoryStage.Evolved, content.Genomes[3], 2, 5);
                    break;
                case ExpeditionZone.NowaKolonia:
                    Terrain("colony", "Nowa Kolonia", 60, 61, 2, new Color(0.34f, 0.49f, 0.56f));
                    Solid("Colony building", 0, 13, 18, 3, 4, "wall", Wall);
                    Site("colony-lab", "Colony laboratory", SiteKind.Lab, 7, 7, "", StoryStage.Evolved);
                    Site("colony-board", "Colony contract board", SiteKind.Board, -7, 7, "", StoryStage.Evolved);
                    Site("colony-checkpoint", "Colony checkpoint", SiteKind.Checkpoint, 0, -3, "", StoryStage.Evolved);
                    break;
                case ExpeditionZone.AbandonedLab:
                    Terrain("lab", "Abandoned Laboratory", 68, 64, 3, new Color(0.42f, 0.37f, 0.55f));
                    Solid("Laboratory exterior", 13, 15, 3, 10, 4, "wall", Wall);
                    Enemy("vesicle-lab", "spitter", 5, 2, 9);
                    Site("lab-sample", "Vesicle tissue sample", SiteKind.Sample, 2, 22,
                        "Collected a Vesicle fragment.", StoryStage.Evolved, content.Genomes[4], 1, 8);
                    break;
                case ExpeditionZone.ReactorVault:
                    Terrain("vault", "Reactor Vault", 62, 66, 4, new Color(0.56f, 0.30f, 0.34f));
                    Region("reactor-core", "Irradiated reactor core", 0, 20, 37, 23, new Color(0.62f, 0.31f, 0.33f),
                        DamageKind.Radiation, 2);
                    Enemy("maw-apex", "apex", 6, 0, 18);
                    Site("reactor-sample", "Apex tissue cache", SiteKind.Sample, 13, 24,
                        "Collected an Apex fragment.", StoryStage.Evolved, content.Genomes[5], 1, 4);
                    break;
            }
            if (zone != ExpeditionZone.NowaKolonia)
                ScatterScrap(21, 25, -17, 23, (int)zone * 29, 13);
        }

        private void Divide(string name, float z, float width, float opening, float center)
        {
            float left = center - opening * 0.5f;
            float right = center + opening * 0.5f;
            float west = -width * 0.5f;
            float east = width * 0.5f;
            Solid(name + " west wall", (west + left) * 0.5f, z, left - west, 1.5f, 3.3f, "wall", Wall);
            Solid(name + " east wall", (right + east) * 0.5f, z, east - right, 1.5f, 3.3f, "wall", Wall);
        }

        private GameObject Gate(string name, float x, float z, float width) =>
            Shape(name, PrimitiveType.Cube, props, P(x, z, 1.3f), new Vector3(width, 2.6f, 0.8f),
                Material("lock", Rust), true);

        private void Exit(ExpeditionZone destination, string name, float x, float z, StoryStage stage)
        {
            var portal = Site("exit-" + destination, name, SiteKind.Exit, x, z, "", stage);
            portal.destination = destination;
            Beacon(x - 1.25f, z, "route", Green);
            Beacon(x + 1.25f, z, "route", Green);
        }

        private void ScatterScrap(int count, float width, float south, float north, int seed, float clearCenter)
        {
            var random = new System.Random(seed);
            for (int index = 0; index < count; index++)
            {
                float x = (float)random.NextDouble() * width * 2 - width;
                float z = Mathf.Lerp(south, north, (float)random.NextDouble());
                if (Mathf.Abs(x) < clearCenter)
                    continue;
                float size = 1.1f + (float)random.NextDouble() * 3.1f;
                var rubble = Solid("Broken slab", x, z, size, size * 0.65f, 1.3f, "scrap", Rust);
                rubble.transform.rotation = Quaternion.Euler(0, random.Next(90), 0);
            }
        }
    }
}
